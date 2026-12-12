using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// On-screen guidance text and the link between this system and the RideCanvas prefab.
/// </summary>
public partial class RickshawRideSystem
{
    // name of the heading font asset, used in <font="..."> tags (registered in BindUi)
    const string HeadingFont = "AlfaSlabOne SDF";

    void Toast(string message)
    {
        toast = message;
        toastUntil = Time.time + 4f;
    }

    RideNavigator navigator;

    // Guidance along the ROAD route (from RideNavigator), e.g. "Go left in 20 m" or "Go forward  -  80 m".
    // Close to the target (or before the road map is ready) only the distance is shown.
    string RouteGuidance(string routeKey, Vector3 from, Vector3 forward, Vector3 to)
    {
        string direction;
        float meters;
        if (navigator != null && navigator.GetRouteDirections(routeKey, from, forward, to, out direction, out meters))
        {
            int m = Mathf.RoundToInt(meters);
            if (direction == "Go left" || direction == "Go right")
                return m < 3 ? direction + " now" : direction + " in " + m + " m";
            return direction + "  -  " + m + " m";
        }
        int dist = Mathf.RoundToInt(FlatDistance(from, to));
        return dist <= 15 ? "Almost there  -  " + dist + " m" : dist + " m away";
    }

    // ---------- on-screen UI (uGUI, built at runtime under this object) ----------

    // ---------- on-screen UI (RideCanvas prefab in the scene, see Assets/Prefabs/UI/Ride) ----------

    [Header("On-screen UI")]
    [Tooltip("The RideCanvas in the scene. Its panels are prefabs in Assets/Prefabs/UI/Ride.")]
    [SerializeField] RideCanvasView ui;

    // Connects the RideCanvas prefab to this system: grabs its texts/images and hooks up its buttons.
    bool BindUi()
    {
        if (ui == null) ui = GetComponentInChildren<RideCanvasView>(true);
        if (ui == null)
        {
            Debug.LogError("RickshawRideSystem: no RideCanvas assigned (Assets/Prefabs/UI/Ride/RideCanvas.prefab). Disabling.");
            return false;
        }
        ui.gameObject.SetActive(true);
        ui.canvas.worldCamera = rideCamera; // drawn by our own camera so it can't be hidden

        // directions, fuel warning, toasts, controls help
        RideGuidanceView g = ui.guidance;
        // lets texts in Patrick Hand switch to the heading font with a <font="AlfaSlabOne SDF"> tag
        if (g.headingFont != null)
            MaterialReferenceManager.AddFontAsset(g.headingFont);
        guidanceText = g.guidanceText;
        actionPrompt = g.actionPrompt;
        if (actionPrompt != null) actionPrompt.Hide();
        fuelWarnBox = g.fuelWarningBox;
        fuelWarnImage = g.fuelWarningImage;
        fuelWarnText = g.fuelWarningText;
        toastBox = g.toastBox;
        toastText = g.toastText;
        controlsPanel = g.controlsPanel;
        g.controlsButton.onClick.AddListener(ToggleControls);
        fuelWarnBox.SetActive(false);
        toastBox.SetActive(false);

        // shown once when the game starts; Time.time stands still behind the level intro, so the wait begins at START
        controlsPanel.SetActive(!controlsSeen);
        if (!controlsSeen) controlsHideAt = Time.time + controlsShowTime;
        controlsSeen = true;

        // coins, fuel, clock, speed, MENU button
        RideHudView h = ui.hud;
        // money: RideHUD's own tin stays switched off; the shared tin in GameplayHUD (MoneyHUD) shows it
        sharedMoney = FindAnyObjectByType<MoneyHUD>();
        fuelText = h.fuelText;
        fuelFillImage = h.fuelFill;
        fuelFill = h.fuelFill.rectTransform;
        speedPanel = h.speedPanel;
        speedText = h.speedText;
        speedPanel.SetActive(false); // shown only while driving
        worldClockText = h.worldClockText;
        h.menuButton.onClick.AddListener(() => SetPaused(true));

        BindMiniMap(ui.miniMap);

        // ride result
        RideResultView r = ui.rideResult;
        resultPanel = r.gameObject;
        resultTitle = r.title;
        resultStars = r.stars;
        resultMoney = r.money;
        resultNotes = r.notes;
        resultPanel.SetActive(false);

        // pause menu
        PauseMenuView p = ui.pauseMenu;
        pausePanel = p.gameObject;
        p.resumeButton.onClick.AddListener(() => SetPaused(false));
        p.itemShopButton.onClick.AddListener(() => ReturnToMenu(true));
        p.mainMenuButton.onClick.AddListener(() => ReturnToMenu(false));
        p.hint.text = level != null
            ? "Leaving now restarts this level."
            : "Your coins and skins are saved automatically.";
        pausePanel.SetActive(false);

        // contract HUD, contract picker (ContractBoard) and end-of-shift receipt (ShiftReceipt)
        ContractPanelView c = ui.contracts;
        levelHud = c.levelHud;
        levelHudText = c.levelHudText;
        levelHud.SetActive(false); // old top-right card, replaced by the shift timer under the money tin
        shiftTimerText = c.shiftTimer;
        if (shiftTimerText != null) shiftTimerText.gameObject.SetActive(false);
        shiftGoals = c.goals;
        if (shiftGoals != null)
        {
            shiftGoals.goalsButton.onClick.AddListener(ToggleGoals);
            shiftGoals.closeButton.onClick.AddListener(ToggleGoals);
            shiftGoals.gameObject.SetActive(false);
        }
        if (c.panel != null) c.panel.SetActive(false); // old full-screen panel, replaced by the board + receipt
        if (c.board == null || c.receipt == null)
        {
            Debug.LogError("RickshawRideSystem: ContractPanel is missing its ContractBoard or ShiftReceipt. Disabling.");
            return false;
        }

        board = c.board;
        for (int i = 0; i < board.tickets.Length; i++)
        {
            int offerIndex = i;
            board.tickets[i].button.onClick.AddListener(() => SelectOffer(offerIndex));
        }
        board.continueButton.onClick.AddListener(ContinueWithSelectedOffer);
        if (board.freeDriveButton != null) board.freeDriveButton.onClick.AddListener(CloseContractBoard);
        board.gameObject.SetActive(false);

        receipt = c.receipt;
        receipt.nextShiftButton.onClick.AddListener(ReloadCity);
        receipt.retryButton.onClick.AddListener(ReloadCity);
        receipt.itemShopButton.onClick.AddListener(() => ReturnToMenu(true));
        receipt.mainMenuButton.onClick.AddListener(() => ReturnToMenu(false));
        receipt.gameObject.SetActive(false);
        return true;
    }

    /// <summary>Shows the one action that works right now, using the same checks as ToggleRide / HandleP.
    /// GET OUT is left out on purpose: Enter always works while driving and the prompt would never go away.</summary>
    void RefreshActionPrompt()
    {
        if (actionPrompt == null) return;
        if (paused || levelPanelOpen)
        {
            actionPrompt.Hide();
            return;
        }

        if (current == null)
        {
            float d;
            RideVehicle v = NearestVehicle(driver.transform.position, out d);
            if (v != null && d <= boardRange)
                actionPrompt.Show(ActionPromptView.Kind.Enter, "GET IN", v.displayName.ToLower() + " nearby");
            else
                actionPrompt.Hide();
            return;
        }

        // in range but still moving: show the prompt anyway, with a "stop first" line (P is refused while fast)
        Vector3 vpos = current.Transform.position;
        bool slow = VehicleSpeed(current) <= maxActionSpeed;
        if (!hasPassenger && customer != null && FlatDistance(vpos, customer.transform.position) <= pickupRange)
            actionPrompt.Show(ActionPromptView.Kind.P, "PICK UP", slow ? "customer waiting" : "stop first");
        else if (hasPassenger && FlatDistance(vpos, destination) <= dropRange)
            actionPrompt.Show(ActionPromptView.Kind.P, "DROP OFF", slow ? "drop-off here" : "stop first");
        else
            actionPrompt.Hide();
    }

    void ToggleControls()
    {
        controlsHideAt = -1f;
        controlsPanel.SetActive(!controlsPanel.activeSelf);
    }

    // bottom-centre prompt (P PICK UP / DROP OFF, Enter GET IN); replaces the old hint line under the directions
    ActionPromptView actionPrompt;

    void RefreshUi()
    {
        if (guidanceText == null || driver == null) return;

        Vector3 from, target, forward;
        string place;
        string routeKey = RideNavigator.RideRouteKey;
        if (current == null)
        {
            routeKey = "walk-to-vehicle";
            float d;
            RideVehicle nearest = NearestVehicle(driver.transform.position, out d);
            from = driver.transform.position;
            target = nearest.Transform.position;
            forward = Quaternion.Euler(0f, camYaw, 0f) * Vector3.forward;
            place = "the " + nearest.displayName.ToLower();
        }
        else if (!hasPassenger)
        {
            from = current.Transform.position;
            forward = FlatForward(current.Transform);
            if (customer != null)
            {
                target = customer.transform.position;
                place = "customer at " + customerLabel;
            }
            else
            {
                target = from;
                place = "next customer";
            }
        }
        else
        {
            from = current.Transform.position;
            target = destination;
            forward = FlatForward(current.Transform);
            // the ride clock used to be on the hint line, which is now the bottom action prompt
            place = "drop-off at " + destinationLabel + "   |   " + RideTimeText();
        }

        string line = (customer == null && current != null && !hasPassenger)
            ? "Waiting..."
            : RouteGuidance(routeKey, from, forward, target);

        guidanceText.text =
            "<font=\"" + HeadingFont + "\"><size=52><color=#FFD54A>" + line + "</color></size></font>\n" +
            "<size=34>" + place + "</size>";
        RefreshActionPrompt();

        // low-fuel warning (red, flashing) + directions to the nearest gas station
        bool lowFuel = IsLowOnFuel();
        if (fuelWarnBox.activeSelf != lowFuel)
            fuelWarnBox.SetActive(lowFuel);
        if (lowFuel)
        {
            string head = current.fuel.IsEmpty ? "OUT OF FUEL" : "LOW FUEL";
            string message;
            if (stalls.Count == 0)
            {
                message = head + "  -  find a gas station";
            }
            else
            {
                Vector3 vpos = current.Transform.position;
                FuelStall stall = stalls[NearestStall(vpos)];
                float sd = FlatDistance(vpos, stall.position);
                message = sd <= stallRadius
                    ? head + "  -  stay inside the green ring to refuel (" + refuelCost + " coins)"
                    : head + "  -  " + RouteGuidance("gas-station", vpos, FlatForward(current.Transform), stall.position) + " to " + stall.label;
            }
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 6f);
            fuelWarnText.text = "<font=\"" + HeadingFont + "\">" + head + "</font>" + message.Substring(head.Length);
            fuelWarnText.color = new Color(1f, 0.22f, 0.22f, pulse);
            fuelWarnImage.color = new Color(0.12f, 0f, 0f, 0.8f);
        }
        UpdateStallMarker(lowFuel);
        UpdateRideResultUi();
        RefreshMiniMap();
        RefreshHud();
        RefreshLevelHud();

        if (controlsHideAt >= 0f && Time.time >= controlsHideAt)
        {
            controlsHideAt = -1f;
            controlsPanel.SetActive(false);
        }

        bool showToast = Time.time < toastUntil;
        if (toastBox.activeSelf != showToast)
            toastBox.SetActive(showToast);
        if (showToast)
            toastText.text = toast;
    }
}
