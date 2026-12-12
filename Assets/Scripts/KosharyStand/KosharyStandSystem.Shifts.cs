using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Shifts of the Koshary Chef role (the chef's version of the driver's contracts).
/// Between shifts the ShiftPicker panel shows 3 offers from KosharyLevels.GenerateOffers.
/// While a shift runs, customers come, the clock counts down and ShiftInfo shows the progress.
///  - Serve the needed number of plates in time (wrong ones count too, but pay nothing): shift complete, bonus paid, chef rank +1
///    (PlayerProfileData.kosharyLevelsCompleted).
///  - Time runs out, or more mistakes (wrong plates + customers who walked out) than allowed: shift failed, and the money goes back to
///    what it was when the shift started (like a failed driver contract).
/// The MENU button opens the pause menu (Esc quits the game). All panels are in the KosharyHUD prefab; this file only fills them in.
/// The picker and the end screen are the driver's ContractBoard / ShiftReceipt prefabs (nested in KosharyHUD,
/// chef wording set as overrides there and in the texts below), so both roles share one look.
/// </summary>
public partial class KosharyStandSystem
{
    [Header("Shifts")]
    [SerializeField] string menuSceneName = "MainMenu";
    [Tooltip("Timer turns red when this many seconds are left.")]
    [SerializeField] float hurryUpSeconds = 30f;

    static int shiftsCompletedWithoutProfile; // when the city is played with no profile

    KosharyLevels.Shift shift;        // the running shift (null between shifts)
    KosharyLevels.Shift[] shiftOffers;
    bool shiftRunning;
    bool paused;
    float shiftTimeLeft;
    int shiftServed, shiftMistakes, shiftWalkouts, shiftEarned, shiftStartMoney;
    int selectedShift = -1;   // ticket picked on the board, -1 = none yet
    MoneyHUD sharedMoney;     // the money tin (GameplayHUD), hidden while the board / receipt is up

    ContractBoardView Board { get { return hud != null ? hud.shiftBoard : null; } }
    ShiftReceiptView Receipt { get { return hud != null ? hud.shiftReceipt : null; } }
    bool BoardOpen { get { return Board != null && Board.gameObject.activeSelf; } }
    bool ReceiptOpen { get { return Receipt != null && Receipt.gameObject.activeSelf; } }

    /// <summary>True while the shift picker or the result panel is open (the stand is not usable).</summary>
    bool ShiftPanelOpen
    {
        get
        {
            return BoardOpen || ReceiptOpen;
        }
    }

    int ShiftsCompleted
    {
        get
        {
            PlayerProfileData p = ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null;
            return p != null ? p.kosharyLevelsCompleted : shiftsCompletedWithoutProfile;
        }
    }

    void MarkShiftCompleted()
    {
        PlayerProfileData p = ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null;
        if (p == null)
        {
            shiftsCompletedWithoutProfile++;
            return;
        }
        p.kosharyLevelsCompleted++;
        ProfileManager.Instance.SaveActiveProfile();
    }

    // ---------- setup ----------

    /// <summary>Called from Start, after the tutorial check.</summary>
    void StartShifts()
    {
        sharedMoney = FindAnyObjectByType<MoneyHUD>();
        if (Board == null || Receipt == null)
            Debug.LogError("KosharyStandSystem: KosharyHUD is missing its ContractBoard (shiftBoard) or ShiftReceipt (shiftReceipt).");
        if (Board != null)
        {
            for (int i = 0; i < Board.tickets.Length; i++)
            {
                int index = i; // copy for the click handler
                if (Board.tickets[i] != null) Board.tickets[i].button.onClick.AddListener(() => SelectShiftOffer(index));
            }
            Board.continueButton.onClick.AddListener(ContinueWithSelectedShift);
            // the chef has no shift-free mode: the board's FREE DRIVE button is the driver's
            if (Board.freeDriveButton != null) Board.freeDriveButton.gameObject.SetActive(false);
            Board.gameObject.SetActive(false);
        }
        if (Receipt != null)
        {
            Receipt.nextShiftButton.onClick.AddListener(OpenShiftPicker);
            Receipt.retryButton.onClick.AddListener(OpenShiftPicker);
            Receipt.mainMenuButton.onClick.AddListener(ReturnToMenu);
            Receipt.gameObject.SetActive(false);
        }
        if (hud != null)
        {
            if (hud.resumeButton != null) hud.resumeButton.onClick.AddListener(() => SetPaused(false));
            if (hud.leaveShiftButton != null) hud.leaveShiftButton.onClick.AddListener(LeaveShift);
            if (hud.pauseMenuButton != null) hud.pauseMenuButton.onClick.AddListener(ReturnToMenu);

            // the driver's pause menu and MENU button (shared prefabs); ITEM SHOP is relabelled LEAVE SHIFT
            if (hud.pauseMenu != null)
            {
                hud.pauseMenu.resumeButton.onClick.AddListener(() => SetPaused(false));
                hud.pauseMenu.itemShopButton.onClick.AddListener(LeaveShift);
                hud.pauseMenu.mainMenuButton.onClick.AddListener(ReturnToMenu);
                hud.pauseMenu.gameObject.SetActive(false);
            }
            if (hud.menuButton != null)
                hud.menuButton.onClick.AddListener(() => { if (!paused && !ReceiptOpen) SetPaused(true); });
            // GOALS (G) button + goals card (shared with the driver); replaces the old ShiftInfo box
            if (hud.shiftGoals != null)
            {
                hud.shiftGoals.goalsButton.onClick.AddListener(ToggleGoals);
                hud.shiftGoals.closeButton.onClick.AddListener(ToggleGoals);
                hud.shiftGoals.gameObject.SetActive(false);
            }
        }
        SetActive(hud != null ? hud.shiftInfo : null, false);
        SetActive(hud != null ? hud.shiftResult : null, false);
        SetActive(hud != null ? hud.pausePanel : null, false);
        SetActive(hud != null ? hud.shiftPicker : null, false);

        if (!tutorialActive)
            OpenShiftPicker();
    }

    // ---------- picker ----------

    // The shift board: three tickets over the live stand. Clicking a ticket selects it; CONTINUE starts that shift.
    // MENU opens the pause menu on top; Resume shows the board again. (Esc quits the game, QuitOnEsc.)
    void OpenShiftPicker()
    {
        if (Receipt != null) Receipt.gameObject.SetActive(false);
        SetActive(hud != null ? hud.shiftInfo : null, false);
        SetActive(hud != null ? hud.orderTicket : null, false);
        ShowReplayButton(true);
        ShowHint("");

        shiftOffers = KosharyLevels.GenerateOffers(ShiftsCompleted);
        if (Board == null) return;

        selectedShift = -1;
        Board.rankText.text = "RANK " + (ShiftsCompleted + 1);
        for (int i = 0; i < Board.tickets.Length && i < shiftOffers.Length; i++)
            FillTicket(Board.tickets[i], shiftOffers[i]);
        Board.Select(-1);
        Board.selectedName.text = "";
        Board.continueButton.interactable = false;
        SetMoneyHidden(true);
        Board.Show();
    }

    void FillTicket(ContractTicketView ticket, KosharyLevels.Shift offer)
    {
        ticket.title.text = offer.title;
        ticket.customers.text = offer.customers.ToString();
        ticket.clock.text = KosharyLevels.FormatTime(offer.timeLimit);
        ticket.rating.text = offer.maxMistakes == 0 ? "none" : offer.maxMistakes + " allowed"; // "mistakes" row
        ticket.rules.text = "+" + offer.bonus; // "bonus" row
        ticket.pays.text = "plates \u00D7" + offer.payMultiplier.ToString("0.00");
    }

    void SelectShiftOffer(int offerIndex)
    {
        if (!BoardOpen || shiftOffers == null) return;
        selectedShift = Mathf.Clamp(offerIndex, 0, shiftOffers.Length - 1);
        Board.Select(selectedShift);
        Board.selectedName.text = shiftOffers[selectedShift].title;
        Board.continueButton.interactable = true;
    }

    void ContinueWithSelectedShift()
    {
        if (!BoardOpen || selectedShift < 0) return;
        StartShift(selectedShift);
    }

    /// <summary>Board away (fade), money tin back. Also used when the tutorial is replayed from the board.</summary>
    void HideShiftBoard()
    {
        if (BoardOpen) Board.HideAnimated();
        SetMoneyHidden(false);
    }

    void SetMoneyHidden(bool hidden)
    {
        if (sharedMoney != null) sharedMoney.SetHidden(hidden);
    }

    void StartShift(int offerIndex)
    {
        if (shiftOffers == null || shiftOffers.Length == 0) return;
        shift = shiftOffers[Mathf.Clamp(offerIndex, 0, shiftOffers.Length - 1)];
        shiftRunning = true;
        shiftTimeLeft = shift.timeLimit;
        shiftServed = 0;
        shiftMistakes = 0;
        shiftWalkouts = 0;
        shiftEarned = 0;
        shiftStartMoney = MoneyManager.Instance != null ? MoneyManager.Instance.CurrentMoney : 0;

        HideShiftBoard();
        goalsOpen = true; // the goals card opens by itself at the start of every shift
        SetActive(hud != null ? hud.shiftInfo : null, hud != null && hud.shiftGoals == null);
        ShowReplayButton(false); // the tutorial can only be replayed between shifts
        ClearCounter();
        nextCustomerAt = Time.time + 1f;
        RefreshShiftInfo();
        ShowHint(shift.title + ": serve " + shift.customers + " customers!");
        Debug.Log("Koshary: shift started: " + shift.title + " (" + shift.customers + " customers, " + shift.timeLimit + " s)");
    }

    // ---------- while the shift runs ----------

    void UpdateShift()
    {
        if (!shiftRunning) return;
        shiftTimeLeft -= Time.deltaTime;
        if (shiftTimeLeft <= 0f)
        {
            shiftTimeLeft = 0f;
            FailShift(ShiftRule.Time, "Time's up! You served " + shiftServed + " of " + shift.customers + " customers.");
            return;
        }
        RefreshShiftInfo();
    }

    /// <summary>Price of an order in this shift (base price + extras, times the shift's pay), tip not included.</summary>
    int PlatePrice(KosharyOrder forOrder)
    {
        int price = forOrder != null ? forOrder.Price(basePrice, extraPrice) : 0;
        return shift != null ? Mathf.RoundToInt(price * shift.payMultiplier) : price;
    }

    /// <summary>Called by Serve() for every real (non-tutorial) plate, right or wrong.</summary>
    void OnShiftPlate(bool right, int paid)
    {
        if (!shiftRunning) return;
        shiftServed++; // every plate counts as served; a wrong one also counts as a mistake and pays nothing
        if (right)
            shiftEarned += paid;
        else
            shiftMistakes++;
        RefreshShiftInfo();
    }

    /// <summary>A customer ran out of patience: not served, no pay, but a mistake.</summary>
    void OnShiftWalkout()
    {
        if (!shiftRunning) return;
        shiftMistakes++;
        shiftWalkouts++;
        RefreshShiftInfo();
    }

    /// <summary>Called after a customer leaves (served or walked out).</summary>
    void CheckShiftEnd()
    {
        if (!shiftRunning) return;
        if (shiftMistakes > shift.maxMistakes)
            FailShift(ShiftRule.Mistakes, shift.maxMistakes == 0
                ? "A mistake! This shift allows no wrong orders and no customers walking out."
                : "Too many mistakes (" + MistakeSummary() + ").");
        else if (shiftServed >= shift.customers)
            FinishShift();
    }

    void RefreshShiftInfo()
    {
        if (hud == null || shift == null) return;
        if (hud.shiftTitleLabel != null) hud.shiftTitleLabel.text = shift.title;
        if (hud.shiftTimerLabel != null)
        {
            hud.shiftTimerLabel.text = KosharyLevels.FormatTime(shiftTimeLeft);
            hud.shiftTimerLabel.color = shiftTimeLeft <= hurryUpSeconds ? new Color(0.85f, 0.1f, 0.1f) : new Color(0.15f, 0.15f, 0.15f);
        }
        if (hud.shiftProgressLabel != null)
            hud.shiftProgressLabel.text = "Served " + shiftServed + " / " + shift.customers +
                "\nMistakes " + shiftMistakes + " / " + shift.maxMistakes;
        if (hud.shiftRankLabel != null)
            hud.shiftRankLabel.text = KosharyLevels.RankTitle(ShiftsCompleted);
    }

    // ---------- end of a shift ----------

    enum ShiftRule { None, Time, Mistakes } // which rule ended a shift, so the receipt can mark that row

    void FinishShift()
    {
        shiftRunning = false;
        string oldRank = KosharyLevels.RankTitle(ShiftsCompleted);
        if (MoneyManager.Instance != null)
            MoneyManager.Instance.AddMoney(shift.bonus);
        shiftEarned += shift.bonus;
        MarkShiftCompleted();
        string newRank = KosharyLevels.RankTitle(ShiftsCompleted);

        SendCustomerAway();
        ClearCounter();
        string note = "Earned " + shiftEarned + "  \u00B7  " +
            (newRank != oldRank ? "New rank: " + newRank + "!" : "Rank: " + newRank);
        ShowReceipt(true, ShiftRule.None, note);
        Debug.Log("Koshary: shift complete, earned " + shiftEarned);
    }

    void FailShift(ShiftRule rule, string reason)
    {
        shiftRunning = false;
        RestoreShiftStartMoney();
        SendCustomerAway();
        ClearCounter();
        ShowReceipt(false, rule, reason);
        Debug.Log("Koshary: shift failed: " + reason);
    }

    // The end-of-shift receipt (shared with the driver): served / clock / mistakes rows, the failed one marked red.
    void ShowReceipt(bool done, ShiftRule failedRule, string note)
    {
        SetActive(hud != null ? hud.shiftInfo : null, false);
        SetActive(hud != null ? hud.orderTicket : null, false);
        ShowResult("", Color.white);
        ShowHint("");
        ShiftReceiptView r = Receipt;
        if (r == null) return;

        r.title.text = done ? "SHIFT DONE!" : "SHIFT FAILED";
        r.subtitle.text = shift.title + "  \u00B7  " + KosharyLevels.RankTitle(ShiftsCompleted);
        bool timeUp = failedRule == ShiftRule.Time;
        r.SetRow(0, "served", shiftServed + " / " + shift.customers, shiftServed >= shift.customers, false);
        r.SetRow(1, "clock", timeUp ? "time's up" : KosharyLevels.FormatTime(shiftTimeLeft) + " left", !timeUp, timeUp);
        r.SetRow(2, "mistakes", shiftMistakes + " / " + shift.maxMistakes + (shiftMistakes > 0 ? "  (" + MistakeSummary() + ")" : ""),
            shiftMistakes <= shift.maxMistakes, failedRule == ShiftRule.Mistakes);
        r.HideRowsFrom(3);

        r.moneyLabel.text = done ? "BONUS" : "WALLET BACK TO";
        r.moneyValue.text = done ? "+" + shift.bonus : shiftStartMoney.ToString();
        r.note.text = note;
        r.SetStamp(done ? "PAID" : "VOID", done ? r.passColor : r.failColor);

        r.nextShiftButton.gameObject.SetActive(done);
        r.retryButton.gameObject.SetActive(!done);
        r.itemShopButton.gameObject.SetActive(false); // the item shop only sells tuk-tuk skins
        r.mainMenuButton.gameObject.SetActive(true);
        SetMoneyHidden(true);
        r.Show();
    }

    /// <summary>e.g. "1 wrong, 2 walked out".</summary>
    string MistakeSummary()
    {
        int wrong = shiftMistakes - shiftWalkouts;
        string text = wrong > 0 ? wrong + " wrong" : "";
        if (shiftWalkouts > 0) text += (text.Length > 0 ? ", " : "") + shiftWalkouts + " walked out";
        return text;
    }

    // Quitting mid-shift (Esc or closing the window) counts as leaving the shift: money back to the shift start.
    void OnApplicationQuit()
    {
        if (shiftRunning)
        {
            shiftRunning = false;
            RestoreShiftStartMoney();
            Debug.Log("Koshary: quit during a shift: wallet back to " + shiftStartMoney + " (same as leaving the shift).");
        }
    }

    // also written to the profile directly: on a scene change MoneyManager may already be gone
    void RestoreShiftStartMoney()
    {
        if (MoneyManager.Instance != null)
            MoneyManager.Instance.RestoreBalance(shiftStartMoney);
        PlayerProfileData p = ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null;
        if (p != null)
        {
            p.money = shiftStartMoney;
            ProfileManager.Instance.SaveActiveProfile();
        }
    }

    // ---------- pause menu ----------

    /// <summary>G folds / unfolds the goals card. Esc no longer pauses: it quits the game (QuitOnEsc).</summary>
    bool goalsOpen;

    // G, the GOALS button or the card's X: fold / unfold the goals card
    void ToggleGoals()
    {
        goalsOpen = !goalsOpen;
    }

    // Goals card: plates served, clock and mistakes, live. Tick = met, grey cross = not yet, red cross = broken.
    void RefreshGoals(bool show)
    {
        ShiftGoalsView g = hud.shiftGoals;
        if (g == null) return;
        g.SetVisible(show, show && goalsOpen);
        if (!show || !goalsOpen || shift == null) return;

        g.subtitle.text = shift.title + "  \u00B7  " + KosharyLevels.RankTitle(ShiftsCompleted);
        g.SetRow(0, "plates served", shiftServed + " of " + shift.customers,
            shiftServed >= shift.customers ? ShiftGoalsView.State.Passed : ShiftGoalsView.State.Pending);
        g.SetRow(1, "clock", KosharyLevels.FormatTime(shiftTimeLeft) + " left", ShiftGoalsView.State.Passed);
        string allowed = shift.maxMistakes == 0 ? (shiftMistakes == 0 ? "none allowed" : shiftMistakes + " (none allowed)")
            : shiftMistakes + " of " + shift.maxMistakes + " allowed";
        g.SetRow(2, "mistakes", allowed, shiftMistakes <= shift.maxMistakes ? ShiftGoalsView.State.Passed : ShiftGoalsView.State.Broken);
        g.HideRowsFrom(3);
    }

    void UpdatePauseKey()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.gKey.wasPressedThisFrame && shiftRunning && !paused && !ReceiptOpen)
            ToggleGoals();
    }

    void SetPaused(bool value)
    {
        paused = value;
        Time.timeScale = value ? 0f : 1f;
        AudioListener.pause = value;
        if (hud != null)
        {
            SetActive(hud.pausePanel, value && hud.pauseMenu == null); // old panel only if the new one is missing
            if (hud.leaveShiftButton != null) hud.leaveShiftButton.gameObject.SetActive(shiftRunning);
            if (hud.pauseMenu != null)
            {
                SetActive(hud.pauseMenu.gameObject, value);
                hud.pauseMenu.itemShopButton.gameObject.SetActive(shiftRunning); // LEAVE SHIFT
                if (hud.pauseMenu.hint != null)
                    hud.pauseMenu.hint.text = shiftRunning
                        ? "Leaving now fails the shift and gives back the money you had at the start."
                        : "";
            }
        }
    }

    /// <summary>Top-left day clock, the same box as the driver's, read from the shared DayNightSystem.</summary>
    void RefreshDayClock()
    {
        if (hud == null || hud.dayClockText == null) return;
        // hidden over the shift board / receipt, like the driver's HUD
        bool show = !BoardOpen && !ReceiptOpen;
        if (hud.menuButton != null && hud.menuButton.gameObject.activeSelf != show)
        {
            hud.menuButton.gameObject.SetActive(show);
            hud.dayClockText.transform.parent.gameObject.SetActive(show);
        }
        // red shift timer under the money tin (same Parts/ShiftTimer prefab as the driver)
        if (hud.shiftTimerText != null)
        {
            bool timer = show && shiftRunning && !paused;
            if (hud.shiftTimerText.gameObject.activeSelf != timer) hud.shiftTimerText.gameObject.SetActive(timer);
            if (timer) hud.shiftTimerText.text = KosharyLevels.FormatTime(shiftTimeLeft);
        }
        RefreshGoals(show && shiftRunning && !paused);
        string time = DayNightSystem.Instance != null ? DayNightSystem.Instance.FormattedTime : "DAY 1";
        if (hud.dayClockText.text != time) hud.dayClockText.text = time;
    }

    /// <summary>Pause menu: give up the running shift (counts as failed, money taken back).</summary>
    void LeaveShift()
    {
        SetPaused(false);
        if (shiftRunning)
            FailShift(ShiftRule.None, "You left the shift.");
    }

    void ReturnToMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(menuSceneName); // OnDestroy takes back the money of a running shift
    }

    void OnDestroy()
    {
        // leaving in the middle of a shift counts as failing it
        if (shiftRunning) RestoreShiftStartMoney();
        // never leave the game frozen if the scene is unloaded while paused
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
