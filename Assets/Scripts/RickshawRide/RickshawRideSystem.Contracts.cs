using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Contracts (levels), the contract panel and the pause menu (ContractPanel and PauseMenu prefabs).
/// </summary>
public partial class RickshawRideSystem
{
    // ---------- contracts ----------
    // Every city visit offers three different contracts. Completing one raises the driver's rank and
    // generates a harder set. Failing or leaving restores the coins held when the contract started.
    static int levelsCompletedWithoutProfile; // playing the city scene directly, with no profile

    RickshawLevels.Level level;
    RickshawLevels.Level[] contractOffers;
    int levelNumber, levelStartMoney;
    int contractCrashes, contractViolations;
    bool levelRunning, levelPanelOpen;
    bool boardOpen;          // the "today's fares" picker is on screen
    int selectedOffer = -1;  // ticket picked on the board, -1 = none yet
    float levelTimeLeft;
    TrafficLightSystem trafficLights;
    GameObject levelHud;
    TMP_Text levelHudText;
    TMP_Text shiftTimerText; // red timer under the money tin (Parts/ShiftTimer)
    ShiftGoalsView shiftGoals; // GOALS (G) button + goals card (Parts/ShiftGoals)
    bool goalsOpen;            // card unfolded; opens by itself at the start of every shift
    ContractBoardView board;     // ContractBoard prefab: the three fare tickets
    ShiftReceiptView receipt;    // ShiftReceipt prefab: the end-of-shift screen

    // which contract rule ended a shift, so the receipt can highlight that row
    enum ContractRule { None, Time, Rating, Crashes, Violations }

    int LevelsCompleted
    {
        get
        {
            ProfileManager pm = ProfileManager.Instance;
            return pm != null && pm.ActiveProfile != null ? pm.ActiveProfile.levelsCompleted : levelsCompletedWithoutProfile;
        }
    }

    void MarkLevelCompleted()
    {
        ProfileManager pm = ProfileManager.Instance;
        if (pm != null && pm.ActiveProfile != null)
        {
            pm.ActiveProfile.levelsCompleted = levelNumber;
            pm.SaveActiveProfile();
        }
        else
        {
            levelsCompletedWithoutProfile = levelNumber;
        }
    }

    void ChooseLevel()
    {
        int done = LevelsCompleted;
        levelNumber = done + 1;
        contractOffers = RickshawLevels.GenerateOffers(done);
        level = null;
    }

    // The contract picker: three fare tickets over the live city (the game keeps running behind a light dim).
    // Clicking a ticket selects it; CONTINUE starts the selected contract.
    void ShowLevelIntro()
    {
        levelPanelOpen = true;
        boardOpen = true;
        selectedOffer = -1;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (resultPanel != null) resultPanel.SetActive(false);

        board.rankText.text = "RANK " + levelNumber;
        for (int i = 0; i < board.tickets.Length && i < contractOffers.Length; i++)
            FillTicket(board.tickets[i], contractOffers[i]);
        board.Select(-1);
        board.selectedName.text = "";
        board.continueButton.interactable = false;
        SetDrivingUiVisible(false);
        board.Show();
    }

    // the driving HUD (coins, directions, minimap) is hidden while the board is up, so only the city shows behind it
    void SetDrivingUiVisible(bool visible)
    {
        if (ui.hud != null) ui.hud.gameObject.SetActive(visible);
        if (ui.guidance != null) ui.guidance.gameObject.SetActive(visible);
        if (ui.miniMap != null) ui.miniMap.gameObject.SetActive(visible);
        // the shared money tin is on an overlay canvas that would draw on top of the board / receipt
        if (sharedMoney != null) sharedMoney.SetHidden(!visible);
    }

    void FillTicket(ContractTicketView ticket, RickshawLevels.Level offer)
    {
        ticket.title.text = offer.title;
        ticket.customers.text = offer.customers.ToString();
        ticket.clock.text = FormatTime(offer.timeLimit);
        ticket.rating.text = offer.minAverageStars > 0f ? offer.minAverageStars.ToString("0.#") + "+ stars" : "any";
        ticket.rules.text = ShortRules(offer);
        ticket.pays.text = "fares \u00D7" + offer.fareMultiplier.ToString("0.00");
    }

    // the night shift itself is shown by the ticket's "from 19:30" tag, so it is not repeated here
    static string ShortRules(RickshawLevels.Level offer)
    {
        List<string> parts = new List<string>();
        if (offer.noCrashes) parts.Add("no crashes");
        if (offer.noViolations) parts.Add("no fines");
        if (offer.lowFuelStart) parts.Add("35% fuel");
        return parts.Count == 0 ? "relaxed" : string.Join(" \u00B7 ", parts.ToArray());
    }

    void SelectOffer(int offerIndex)
    {
        if (!boardOpen) return;
        selectedOffer = Mathf.Clamp(offerIndex, 0, contractOffers.Length - 1);
        board.Select(selectedOffer);
        board.selectedName.text = contractOffers[selectedOffer].title;
        board.continueButton.interactable = true;
    }

    void ContinueWithSelectedOffer()
    {
        if (!boardOpen || selectedOffer < 0) return;
        level = contractOffers[selectedOffer];
        StartLevel();
    }

    // Close the board: back to the city with no shift running (free drive). Esc used to call this; Esc now quits the game.
    void CloseContractBoard()
    {
        boardOpen = false;
        levelPanelOpen = false;
        board.HideAnimated();
        SetDrivingUiVisible(true);
        Time.timeScale = 1f;
        Toast("No shift running - free drive.");
    }

    void StartLevel()
    {
        levelStartMoney = MoneyManager.Instance != null ? MoneyManager.Instance.CurrentMoney : 0;
        levelTimeLeft = level.timeLimit;
        contractCrashes = 0;
        contractViolations = 0;

        if (level.nightShift && DayNightSystem.Instance != null)
            DayNightSystem.Instance.AdvanceToHour(19.5f);

        if (level.lowFuelStart)
            foreach (RideVehicle vehicle in vehicles)
                if (vehicle.fuel != null)
                    vehicle.fuel.SetFuelFraction(0.35f);

        CityTraffic cityTraffic = FindAnyObjectByType<CityTraffic>();
        if (cityTraffic != null)
            cityTraffic.SetDifficulty(level.trafficSpeedMultiplier);

        levelRunning = true;
        goalsOpen = true;
        levelPanelOpen = false;
        boardOpen = false;
        board.HideAnimated();
        SetDrivingUiVisible(true);
        Time.timeScale = 1f;
        // the controls help stays up for its full time after the shift starts, not while the board was open
        if (controlsHideAt > 0f) controlsHideAt = Time.time + controlsShowTime;
        Toast(level.nightShift ? "Night shift started — street lights are on." : level.title + " started.");
    }

    void OnTrafficFineCharged(int amount)
    {
        if (levelRunning)
            contractViolations++;
    }

    void TickLevel()
    {
        if (!levelRunning) return;
        levelTimeLeft -= Time.deltaTime;
        if (levelTimeLeft <= 0f)
            FailLevel(ContractRule.Time, "Time's up! You served " + RidesCompleted + " of " + level.customers + " customers.");
    }

    void FinishLevel()
    {
        if (level.noCrashes && contractCrashes > 0)
        {
            FailLevel(ContractRule.Crashes, "This contract required clean passenger rides, but you had " + contractCrashes +
                (contractCrashes == 1 ? " crash." : " crashes."));
            return;
        }
        if (level.noViolations && contractViolations > 0)
        {
            FailLevel(ContractRule.Violations, "This contract allowed no traffic violations (red lights or speed radars). You received " + contractViolations +
                (contractViolations == 1 ? " fine." : " fines."));
            return;
        }

        float average = AverageStars;
        if (average < level.minAverageStars)
        {
            FailLevel(ContractRule.Rating, "Your average rating was " + average.ToString("0.0") + " stars. You needed " + level.minAverageStars.ToString("0.#") + ".");
            return;
        }

        levelRunning = false;
        int bonus = Mathf.RoundToInt(average * RickshawLevels.BonusPerStar);
        if (MoneyManager.Instance != null)
            MoneyManager.Instance.AddMoney(bonus);
        MarkLevelCompleted();

        RickshawSkins.Skin skin = RickshawSkins.UnlockedBy(levelNumber);
        string note = skin != null ? "New skin in the Item Shop: " + skin.name : "Your rank is now " + (levelNumber + 1) + ".";
        ShowReceipt(true, ContractRule.None, note, bonus);
    }

    void FailLevel(ContractRule rule, string reason)
    {
        levelRunning = false;
        RestoreLevelStartMoney();
        ShowReceipt(false, rule, reason, 0);
    }

    // The end-of-shift receipt: one row per rule of this contract, the failed one highlighted.
    void ShowReceipt(bool done, ContractRule failedRule, string note, int bonus)
    {
        levelPanelOpen = true;
        Time.timeScale = 0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (resultPanel != null) resultPanel.SetActive(false);
        SetDrivingUiVisible(false); // every receipt button reloads the city or leaves it, so the HUD is not shown again

        ShiftReceiptView r = receipt;
        r.title.text = done ? "SHIFT DONE!" : "SHIFT FAILED";
        r.subtitle.text = level.title + "  \u00B7  rank " + levelNumber;

        int row = 0;
        r.SetRow(row++, "customers", RidesCompleted + " / " + level.customers, RidesCompleted >= level.customers, false);
        bool timeUp = failedRule == ContractRule.Time;
        r.SetRow(row++, "clock", timeUp ? "time's up" : FormatTime(levelTimeLeft) + " left", !timeUp, timeUp);
        if (level.minAverageStars > 0f)
            r.SetRow(row++, "rating", (RidesCompleted > 0 ? AverageStars.ToString("0.0") : "-") + "  (need " + level.minAverageStars.ToString("0.#") + ")",
                RidesCompleted > 0 && AverageStars >= level.minAverageStars, failedRule == ContractRule.Rating);
        if (level.noCrashes)
            r.SetRow(row++, "crashes", contractCrashes.ToString(), contractCrashes == 0, failedRule == ContractRule.Crashes);
        if (level.noViolations)
            r.SetRow(row++, "fines", contractViolations.ToString(), contractViolations == 0, failedRule == ContractRule.Violations);
        r.HideRowsFrom(row);

        r.moneyLabel.text = done ? "BONUS" : "WALLET BACK TO";
        r.moneyValue.text = done ? "+" + bonus : levelStartMoney.ToString();
        r.note.text = note;
        r.SetStamp(done ? "PAID" : "VOID", done ? r.passColor : r.failColor);

        r.nextShiftButton.gameObject.SetActive(done);
        r.itemShopButton.gameObject.SetActive(done);
        r.retryButton.gameObject.SetActive(!done);
        r.mainMenuButton.gameObject.SetActive(true);
        r.Show();
    }

    // Quitting mid-shift (Esc or closing the window) counts as leaving the shift: money back to the shift start.
    void OnApplicationQuit()
    {
        if (levelRunning)
        {
            levelRunning = false;
            RestoreLevelStartMoney();
            Debug.Log("Quit during a shift: wallet back to " + levelStartMoney + " (same as leaving the shift).");
        }
    }

    // also written to the profile directly: on a scene change MoneyManager may already be gone
    void RestoreLevelStartMoney()
    {
        if (MoneyManager.Instance != null)
            MoneyManager.Instance.RestoreBalance(levelStartMoney);

        ProfileManager pm = ProfileManager.Instance;
        if (pm != null && pm.ActiveProfile != null)
        {
            pm.ActiveProfile.money = levelStartMoney;
            pm.SaveActiveProfile();
        }
    }

    void ReloadCity()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameObject.scene.name);
    }

    void RefreshLevelHud()
    {
        // only the time left, under the money tin, while a shift runs and no board / receipt / pause is up
        if (shiftTimerText != null)
        {
            bool show = level != null && levelRunning && !levelPanelOpen && !paused;
            if (shiftTimerText.gameObject.activeSelf != show) shiftTimerText.gameObject.SetActive(show);
            if (show) shiftTimerText.text = FormatTime(levelTimeLeft);
        }
        RefreshGoals();
        if (level == null || levelHudText == null) return;

        float time = levelRunning ? levelTimeLeft : level.timeLimit;
        string timeColor = levelRunning && time <= 30f ? "#FF5555" : "#FFD54A";
        // title + timer in the heading font (Alfa Slab), the rest in Patrick Hand; the text does not wrap
        string text = "<font=\"" + HeadingFont + "\"><size=24>" + level.title.ToUpperInvariant() + "  -  RANK " + levelNumber + "</size>\n" +
            "<size=50><color=" + timeColor + ">" + FormatTime(time) + "</color></size></font>\n" +
            "Customers " + RidesCompleted + " / " + level.customers;
        if (level.minAverageStars > 0f)
            text += "\n<size=24>Rating " + (RidesCompleted > 0 ? AverageStars.ToString("0.0") : "-") + "  (need " + level.minAverageStars.ToString("0.#") + ")</size>";
        levelHudText.text = text;
    }

    // G, the GOALS button or the card's X: fold / unfold the goals card
    void ToggleGoals()
    {
        goalsOpen = !goalsOpen;
        RefreshGoals();
    }

    // The goals card lists only this contract's pass rules, live: tick = met, grey cross = not yet, red cross = broken.
    void RefreshGoals()
    {
        if (shiftGoals == null) return;
        bool show = level != null && levelRunning && !levelPanelOpen && !paused;
        shiftGoals.SetVisible(show, show && goalsOpen);
        if (!show || !goalsOpen) return;

        shiftGoals.subtitle.text = level.title + "  \u00B7  rank " + levelNumber;
        int row = 0;
        shiftGoals.SetRow(row++, "customers", RidesCompleted + " of " + level.customers,
            RidesCompleted >= level.customers ? ShiftGoalsView.State.Passed : ShiftGoalsView.State.Pending);
        shiftGoals.SetRow(row++, "clock", FormatTime(levelTimeLeft) + " left", ShiftGoalsView.State.Passed);
        if (level.minAverageStars > 0f)
            shiftGoals.SetRow(row++, "stars", (RidesCompleted > 0 ? AverageStars.ToString("0.0") : "-") + " (need " + level.minAverageStars.ToString("0.#") + ")",
                RidesCompleted == 0 ? ShiftGoalsView.State.Pending
                : AverageStars >= level.minAverageStars ? ShiftGoalsView.State.Passed : ShiftGoalsView.State.Broken);
        if (level.noCrashes)
            shiftGoals.SetRow(row++, "no crashes", contractCrashes == 0 ? "none yet" : contractCrashes + (contractCrashes == 1 ? " crash" : " crashes"),
                contractCrashes == 0 ? ShiftGoalsView.State.Passed : ShiftGoalsView.State.Broken);
        if (level.noViolations)
            shiftGoals.SetRow(row++, "no fines", contractViolations == 0 ? "none yet" : contractViolations + (contractViolations == 1 ? " fine" : " fines"),
                contractViolations == 0 ? ShiftGoalsView.State.Passed : ShiftGoalsView.State.Broken);
        shiftGoals.HideRowsFrom(row);
    }

    [Header("Pause menu")]
    [SerializeField] string menuSceneName = "MainMenu";

    bool paused;
    GameObject pausePanel;

    // The MENU button pauses the game and offers: Resume / Item Shop / Main Menu (Esc quits the game, QuitOnEsc).
    // Coins are already saved to the profile on every change, so nothing is lost when leaving.
    void SetPaused(bool value)
    {
        paused = value;
        if (pausePanel != null) pausePanel.SetActive(value);
        // the overlay money tin would stay bright on top of the pause dim
        if (sharedMoney != null) sharedMoney.SetHidden(value || levelPanelOpen);
        Time.timeScale = value ? 0f : 1f;
        AudioListener.pause = value;
        if (value)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    void ReturnToMenu(bool openShop)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        RickshawSkins.OpenShopOnLoad = openShop;
        SceneManager.LoadScene(menuSceneName);
    }

    void OnDestroy()
    {
        if (trafficLights != null)
            trafficLights.FineCharged -= OnTrafficFineCharged;
        SpeedRadar.AnyFineCharged -= OnTrafficFineCharged;

        // leaving in the middle of a level counts as restarting it
        if (levelRunning) RestoreLevelStartMoney();

        // never leave the game frozen if this scene is unloaded while paused
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (mapTexture != null) mapTexture.Release();
    }
}
