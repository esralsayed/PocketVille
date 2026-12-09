using UnityEngine;

/// <summary>
/// Practice round of the Koshary Chef role. It runs the first time a profile plays Chef
/// (PlayerProfileData.kosharyTutorialDone), and again when the player presses the Tutorial button.
/// A tutorial customer orders everything (extras and toppings) so every step is shown once. The part to use next glows
/// (its hidden "Glow" child, see KosharyIngredient.glow) and a 3D arrow bobs above it.
/// No penalty: no money is paid or taken, there is no timer, and a wrong click only shows a hint.
/// </summary>
public partial class KosharyStandSystem
{
    enum TutorialStep
    {
        Rice, Macarona, Adas, Hummus, Plate,
        Tomato, Blender, PourSalsa, AddSalsa, Da2a, Onion, Pan, AddOnions,
        Serve, Camera, Done
    }
    const int TutorialStepCount = (int)TutorialStep.Done; // Done is not counted

    [Header("Tutorial")]
    [Tooltip("The 3D arrow inside KosharyRole that points at the next thing to use.")]
    [SerializeField] Transform tutorialArrow;
    [Tooltip("How high above the target the arrow floats.")]
    [SerializeField] float arrowHeight = 0.12f;
    [Tooltip("Seconds the 'You're ready!' message stays before real customers start.")]
    [SerializeField] float tutorialEndSeconds = 3f;

    static bool tutorialDoneWithoutProfile; // when the city is played with no profile
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    bool tutorialActive;
    TutorialStep tutorialStep;
    float tutorialEndAt;
    KosharyIngredient[] standParts;
    MaterialPropertyBlock glowBlock;
    Vector3 cameraAtStepStart;

    void StartTutorialIfNeeded()
    {
        standParts = GetComponentsInChildren<KosharyIngredient>(true);
        HideTutorialPointers();

        if (hud != null)
        {
            if (hud.skipTutorialButton != null) hud.skipTutorialButton.onClick.AddListener(SkipTutorial);
            if (hud.replayTutorialButton != null) hud.replayTutorialButton.onClick.AddListener(ReplayTutorial);
            if (hud.tutorialPanel != null) hud.tutorialPanel.SetActive(false);
        }

        if (TutorialDone)
            ShowReplayButton(true);
        else
            BeginTutorial();
    }

    bool TutorialDone
    {
        get
        {
            PlayerProfileData p = ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null;
            return p != null ? p.kosharyTutorialDone : tutorialDoneWithoutProfile;
        }
    }

    void MarkTutorialDone()
    {
        PlayerProfileData p = ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null;
        if (p == null)
        {
            tutorialDoneWithoutProfile = true;
            return;
        }
        if (!p.kosharyTutorialDone)
        {
            p.kosharyTutorialDone = true;
            ProfileManager.Instance.SaveActiveProfile();
        }
    }

    /// <summary>Tutorial button on the HUD.</summary>
    public void ReplayTutorial()
    {
        BeginTutorial();
    }

    /// <summary>Skip button on the tutorial panel.</summary>
    public void SkipTutorial()
    {
        if (!tutorialActive) return;
        SendCustomerAway();
        ClearCounter();
        EndTutorial();
        ShowHint("Tutorial skipped. Press Tutorial to see it again");
    }

    void BeginTutorial()
    {
        SendCustomerAway();
        ClearCounter();
        ShowResult("", Color.white);

        tutorialActive = true;
        tutorialStep = TutorialStep.Rice;
        SetActive(hud != null ? hud.shiftPicker : null, false); // replayed from the shift picker
        ShowReplayButton(false);
        if (hud != null && hud.tutorialPanel != null) hud.tutorialPanel.SetActive(true);

        EmptySalsaBowlForTutorial();
        SpawnCustomer(KosharyOrder.Everything());
        ShowTutorialStep();
    }

    void EndTutorial()
    {
        tutorialActive = false;
        MarkTutorialDone();
        HideTutorialPointers();
        if (hud != null && hud.tutorialPanel != null) hud.tutorialPanel.SetActive(false);
        ShowReplayButton(true);
        nextCustomerAt = Time.time + 2f;
        OpenShiftPicker(); // KosharyStandSystem.Shifts.cs: pick the first shift
    }

    /// <summary>Empties the pot and takes any plate off the counter.</summary>
    void ClearCounter()
    {
        dragging = false;
        if (dragScoop != null) dragScoop.gameObject.SetActive(false);
        pot.Clear();
        potCookUntil = 0f;
        plate = null;
        RefreshPot();
        RefreshPlate();
        StartToppings(); // empty hands, blender and pan; full salsa bowl
    }

    /// <summary>The tutorial starts with an empty salsa bowl so the player learns to refill it.</summary>
    void EmptySalsaBowlForTutorial()
    {
        salsaServings = 0;
        RefreshToppings();
    }

    void ShowReplayButton(bool on)
    {
        if (hud != null && hud.replayTutorialButton != null)
            hud.replayTutorialButton.gameObject.SetActive(on);
    }

    // ---------- step rules (called from Cooking / Customer) ----------

    bool TutorialAllows(KosharyItem item)
    {
        switch (tutorialStep)
        {
            case TutorialStep.Rice: return item == KosharyItem.Rice;
            case TutorialStep.Macarona: return item == KosharyItem.Macarona;
            case TutorialStep.Adas: return item == KosharyItem.Adas;
            case TutorialStep.Hummus: return item == KosharyItem.Hummus;
            case TutorialStep.Plate: return item == KosharyItem.CleanPlates;
            case TutorialStep.Tomato: return item == KosharyItem.Tomatoes;
            case TutorialStep.Blender: return item == KosharyItem.Blender;
            case TutorialStep.PourSalsa: return item == KosharyItem.SalsaBowl || item == KosharyItem.Blender;
            case TutorialStep.AddSalsa: return item == KosharyItem.SalsaBowl;
            case TutorialStep.Da2a: return item == KosharyItem.Da2aBowl;
            case TutorialStep.Onion: return item == KosharyItem.Onions;
            case TutorialStep.Pan:
            case TutorialStep.AddOnions: return item == KosharyItem.Pan;
            default: return false;
        }
    }

    void OnTutorialAdded(KosharyItem item)
    {
        if (!tutorialActive) return;
        if ((tutorialStep == TutorialStep.Rice && item == KosharyItem.Rice) ||
            (tutorialStep == TutorialStep.Macarona && item == KosharyItem.Macarona) ||
            (tutorialStep == TutorialStep.Adas && item == KosharyItem.Adas) ||
            (tutorialStep == TutorialStep.Hummus && item == KosharyItem.Hummus))
            NextTutorialStep();
    }

    /// <summary>Called by the toppings code when the player finishes the action of a tutorial step.</summary>
    void TutorialDid(TutorialStep step)
    {
        if (tutorialActive && tutorialStep == step) NextTutorialStep();
    }

    void OnTutorialPlated()
    {
        if (tutorialActive && tutorialStep == TutorialStep.Plate) NextTutorialStep();
    }

    void OnTutorialServed()
    {
        if (tutorialActive && tutorialStep == TutorialStep.Serve) NextTutorialStep();
    }

    void NextTutorialStep()
    {
        tutorialStep++;
        if (tutorialStep == TutorialStep.Camera)
            cameraAtStepStart = new Vector3(turn, tilt, zoomFov);
        if (tutorialStep == TutorialStep.Done)
            tutorialEndAt = Time.unscaledTime + tutorialEndSeconds;
        ShowTutorialStep();
    }

    void ShowTutorialStep()
    {
        if (hud == null) return;
        string text;
        switch (tutorialStep)
        {
            case TutorialStep.Rice: text = "Press on the RICE bowl and drag it into the pot"; break;
            case TutorialStep.Macarona: text = "The rice cooks for 2 seconds (see the timer). Then drag the MACARONA into the pot"; break;
            case TutorialStep.Adas: text = "When the macarona is cooked, click the 3ADS bowl (this customer wants it)"; break;
            case TutorialStep.Hummus: text = "And 7omos too: click the 7OMOS bowl"; break;
            case TutorialStep.Plate: text = "Click the clean plates to put the koshary on a plate"; break;
            case TutorialStep.Tomato: text = "Salsa! The salsa bowl says REFILL. Click the TOMATO crate to grab a tomato"; break;
            case TutorialStep.Blender: text = "Click the BLENDER to blend the tomato"; break;
            case TutorialStep.PourSalsa: text = "Wait for the blender timer, then click the SALSA bowl to pour it in"; break;
            case TutorialStep.AddSalsa: text = "Click the SALSA bowl again to put salsa on the plate (one fill = 2 plates)"; break;
            case TutorialStep.Da2a: text = "Da2a is always ready: click the DA2A bowl"; break;
            case TutorialStep.Onion: text = "Fried onions: click the ONION crate to grab an onion"; break;
            case TutorialStep.Pan: text = "Click the PAN to fry the onion"; break;
            case TutorialStep.AddOnions: text = "Wait until the onions are golden (timer), then click the PAN to put them on the plate"; break;
            case TutorialStep.Serve: text = "Click the customer to give them the plate"; break;
            case TutorialStep.Camera: text = "Look around: hold the RIGHT mouse button and drag, or use the arrow keys. Scroll to zoom, R to reset"; break;
            default: text = "You're ready! Real customers are coming. Check each order ticket"; break;
        }
        if (hud.tutorialText != null) hud.tutorialText.text = text;
        if (hud.tutorialStepLabel != null)
            hud.tutorialStepLabel.text = tutorialStep == TutorialStep.Done
                ? "Practice complete"
                : "Practice (no money, no shift clock)  -  step " + ((int)tutorialStep + 1) + " of " + TutorialStepCount;
    }

    // ---------- every frame ----------

    void UpdateTutorial()
    {
        if (!tutorialActive) return;

        if (tutorialStep == TutorialStep.Camera)
        {
            Vector3 now = new Vector3(turn, tilt, zoomFov);
            if (Vector3.Distance(now, cameraAtStepStart) > 6f)
                NextTutorialStep();
        }
        else if (tutorialStep == TutorialStep.Done && Time.unscaledTime > tutorialEndAt)
        {
            EndTutorial();
            return;
        }

        UpdateTutorialPointers();
    }

    /// <summary>Glows the part to use next and floats the arrow above it.</summary>
    void UpdateTutorialPointers()
    {
        KosharyIngredient targetPart = null;
        Vector3? arrowAt = null;

        switch (tutorialStep)
        {
            case TutorialStep.Rice:
            case TutorialStep.Macarona:
                // while the scoop is being dragged, point at the pot instead of the bowl
                targetPart = FindPart(dragging ? KosharyItem.Pot : (tutorialStep == TutorialStep.Rice ? KosharyItem.Rice : KosharyItem.Macarona));
                break;
            case TutorialStep.Adas: targetPart = FindPart(KosharyItem.Adas); break;
            case TutorialStep.Hummus: targetPart = FindPart(KosharyItem.Hummus); break;
            case TutorialStep.Plate: targetPart = FindPart(KosharyItem.CleanPlates); break;
            case TutorialStep.Tomato: targetPart = FindPart(KosharyItem.Tomatoes); break;
            case TutorialStep.Blender: targetPart = FindPart(KosharyItem.Blender); break;
            case TutorialStep.PourSalsa:
            case TutorialStep.AddSalsa: targetPart = FindPart(KosharyItem.SalsaBowl); break;
            case TutorialStep.Da2a: targetPart = FindPart(KosharyItem.Da2aBowl); break;
            case TutorialStep.Onion: targetPart = FindPart(KosharyItem.Onions); break;
            case TutorialStep.Pan:
            case TutorialStep.AddOnions: targetPart = FindPart(KosharyItem.Pan); break;
            case TutorialStep.Serve:
                if (customer != null && customer.Arrived)
                {
                    // beside the head, pointing down at the shoulder (above the head is off screen)
                    Vector3 side = rayCamera != null ? rayCamera.transform.right : Vector3.right;
                    arrowAt = customer.transform.position + Vector3.up * 1.6f + side * 0.45f;
                }
                break;
        }

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
        foreach (KosharyIngredient part in standParts)
            SetGlow(part, part == targetPart, pulse);

        if (targetPart != null)
        {
            Collider c = targetPart.GetComponent<Collider>();
            Bounds b = c != null ? c.bounds : new Bounds(targetPart.transform.position, Vector3.zero);
            arrowAt = new Vector3(b.center.x, b.max.y, b.center.z);
        }

        if (tutorialArrow == null) return;
        tutorialArrow.gameObject.SetActive(arrowAt.HasValue);
        if (arrowAt.HasValue)
        {
            float bob = 0.04f * Mathf.Sin(Time.unscaledTime * 4f);
            tutorialArrow.position = arrowAt.Value + Vector3.up * (arrowHeight + bob);
            tutorialArrow.rotation = Quaternion.Euler(0f, Time.unscaledTime * 90f, 0f);
            // the customer is further away than the bowls, so the arrow is drawn bigger there
            tutorialArrow.localScale = Vector3.one * (targetPart == null ? 2f : 1.3f);
        }
    }

    KosharyIngredient FindPart(KosharyItem item)
    {
        foreach (KosharyIngredient part in standParts)
            if (part.item == item) return part;
        return null;
    }

    void SetGlow(KosharyIngredient part, bool on, float pulse)
    {
        if (part == null || part.glow == null) return;
        if (part.glow.activeSelf != on) part.glow.SetActive(on);
        if (!on) return;

        // pulse the brightness without touching the shared material asset
        if (glowBlock == null) glowBlock = new MaterialPropertyBlock();
        Color c = new Color(1f, 0.8f, 0.2f, 1f) * Mathf.Lerp(0.25f, 0.8f, pulse);
        glowBlock.SetColor(BaseColorId, c);
        foreach (Renderer r in part.glow.GetComponentsInChildren<Renderer>())
            r.SetPropertyBlock(glowBlock);
    }

    void HideTutorialPointers()
    {
        if (standParts != null)
            foreach (KosharyIngredient part in standParts)
                SetGlow(part, false, 0f);
        if (tutorialArrow != null) tutorialArrow.gameObject.SetActive(false);
    }
}
