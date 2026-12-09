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
/// Esc opens the pause menu. All panels are in the KosharyHUD prefab; this file only fills them in.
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

    /// <summary>True while the shift picker or the result panel is open (the stand is not usable).</summary>
    bool ShiftPanelOpen
    {
        get
        {
            return hud != null &&
                ((hud.shiftPicker != null && hud.shiftPicker.activeSelf) ||
                 (hud.shiftResult != null && hud.shiftResult.activeSelf));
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
        if (hud != null)
        {
            if (hud.offerButtons != null)
                for (int i = 0; i < hud.offerButtons.Length; i++)
                {
                    int index = i; // copy for the click handler
                    if (hud.offerButtons[i] != null) hud.offerButtons[i].onClick.AddListener(() => StartShift(index));
                }
            if (hud.shiftResultNextButton != null) hud.shiftResultNextButton.onClick.AddListener(OpenShiftPicker);
            if (hud.shiftResultMenuButton != null) hud.shiftResultMenuButton.onClick.AddListener(ReturnToMenu);
            if (hud.resumeButton != null) hud.resumeButton.onClick.AddListener(() => SetPaused(false));
            if (hud.leaveShiftButton != null) hud.leaveShiftButton.onClick.AddListener(LeaveShift);
            if (hud.pauseMenuButton != null) hud.pauseMenuButton.onClick.AddListener(ReturnToMenu);
        }
        SetActive(hud != null ? hud.shiftInfo : null, false);
        SetActive(hud != null ? hud.shiftResult : null, false);
        SetActive(hud != null ? hud.pausePanel : null, false);
        SetActive(hud != null ? hud.shiftPicker : null, false);

        if (!tutorialActive)
            OpenShiftPicker();
    }

    // ---------- picker ----------

    void OpenShiftPicker()
    {
        SetActive(hud != null ? hud.shiftResult : null, false);
        SetActive(hud != null ? hud.shiftInfo : null, false);
        ShowReplayButton(true);
        ShowHint("");

        shiftOffers = KosharyLevels.GenerateOffers(ShiftsCompleted);
        if (hud == null) return;

        if (hud.pickerRankLabel != null)
            hud.pickerRankLabel.text = "Chef rank: " + KosharyLevels.RankTitle(ShiftsCompleted) +
                "   -   shifts completed: " + ShiftsCompleted;
        for (int i = 0; i < shiftOffers.Length; i++)
        {
            if (hud.offerTitles != null && i < hud.offerTitles.Length && hud.offerTitles[i] != null)
                hud.offerTitles[i].text = shiftOffers[i].title;
            if (hud.offerRules != null && i < hud.offerRules.Length && hud.offerRules[i] != null)
                hud.offerRules[i].text = shiftOffers[i].Rules();
        }
        SetActive(hud.shiftPicker, true);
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

        SetActive(hud != null ? hud.shiftPicker : null, false);
        SetActive(hud != null ? hud.shiftInfo : null, true);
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
            FailShift("Time's up! You served " + shiftServed + " of " + shift.customers + " customers.");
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
            FailShift(shift.maxMistakes == 0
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
        string body = "Served " + shiftServed + " customers" + (shiftMistakes > 0 ? " (" + MistakeSummary() + ")" : "") + " with " + Mathf.CeilToInt(shiftTimeLeft) + " s left\n" +
            "Earned " + shiftEarned + " (bonus " + shift.bonus + ")\n" +
            (newRank != oldRank ? "New rank: " + newRank + "!" : "Rank: " + newRank + "  (" + ShiftsCompleted + (ShiftsCompleted == 1 ? " shift)" : " shifts)"));
        ShowShiftResult("SHIFT COMPLETE", body, "NEXT SHIFT");
        Debug.Log("Koshary: shift complete, earned " + shiftEarned);
    }

    void FailShift(string reason)
    {
        shiftRunning = false;
        RestoreShiftStartMoney();
        SendCustomerAway();
        ClearCounter();
        ShowShiftResult("SHIFT FAILED", reason + "\nMoney from this shift is taken back.", "TRY AGAIN");
        Debug.Log("Koshary: shift failed: " + reason);
    }

    void ShowShiftResult(string title, string body, string nextLabel)
    {
        SetActive(hud != null ? hud.shiftInfo : null, false);
        ShowResult("", Color.white);
        ShowHint("");
        if (hud == null) return;
        if (hud.shiftResultTitle != null) hud.shiftResultTitle.text = title;
        if (hud.shiftResultBody != null) hud.shiftResultBody.text = body;
        if (hud.shiftResultNextButton != null)
        {
            TMPro.TMP_Text label = hud.shiftResultNextButton.GetComponentInChildren<TMPro.TMP_Text>();
            if (label != null) label.text = nextLabel;
        }
        SetActive(hud.shiftResult, true);
    }

    /// <summary>e.g. "1 wrong, 2 walked out".</summary>
    string MistakeSummary()
    {
        int wrong = shiftMistakes - shiftWalkouts;
        string text = wrong > 0 ? wrong + " wrong" : "";
        if (shiftWalkouts > 0) text += (text.Length > 0 ? ", " : "") + shiftWalkouts + " walked out";
        return text;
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

    /// <summary>Esc opens / closes the pause menu (not while the picker or result panel is up).</summary>
    void UpdatePauseKey()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
        if (paused) SetPaused(false);
        else if (!ShiftPanelOpen) SetPaused(true);
    }

    void SetPaused(bool value)
    {
        paused = value;
        Time.timeScale = value ? 0f : 1f;
        AudioListener.pause = value;
        if (hud != null)
        {
            SetActive(hud.pausePanel, value);
            if (hud.leaveShiftButton != null) hud.leaveShiftButton.gameObject.SetActive(shiftRunning);
        }
    }

    /// <summary>Pause menu: give up the running shift (counts as failed, money taken back).</summary>
    void LeaveShift()
    {
        SetPaused(false);
        if (shiftRunning)
            FailShift("You left the shift.");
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
