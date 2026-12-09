using UnityEngine;

/// <summary>
/// Toppings part of the Koshary Chef role. Toppings go on the plate, after it is presented.
///  - Salsa: click the tomato crate (a tomato is now in hand), click the blender (blends for
///    blendSeconds), then click the salsa bowl to pour it in. One fill is enough for
///    salsaServingsPerFill plates. Click the bowl to put salsa on the plate. Empty bowl = 'REFILL'.
///  - Da2a: click the da2a bowl to put it on the plate (always ready).
///  - Fried onions: click the onion crate, click the pan (caramelises for onionFrySeconds), then
///    click the pan again to put the onions on the plate.
/// The chef holds one thing at a time; clicking its crate again puts it back.
/// All the objects (timers, salsa in the blender / bowl, onions in the pan, plate layers) are inside
/// the KosharyRole prefab; this code only shows, hides and fills them in.
/// </summary>
public partial class KosharyStandSystem
{
    enum HandItem { None, Tomato, Onion }
    enum Station { Empty, Working, Ready }

    [Header("Toppings: times")]
    [SerializeField] float blendSeconds = 2f;
    [SerializeField] float onionFrySeconds = 3f;
    [Tooltip("How many plates one blender of salsa is enough for.")]
    [SerializeField] int salsaServingsPerFill = 2;

    [Header("Toppings: timers (CookTimer objects inside KosharyRole)")]
    [SerializeField] KosharyCookTimerView blenderTimer;
    [SerializeField] KosharyCookTimerView panTimer;

    [Header("Toppings: objects shown and hidden")]
    [Tooltip("Red liquid inside the blender jar (blending or ready).")]
    [SerializeField] GameObject blenderSalsa;
    [Tooltip("Salsa inside the salsa bowl (hidden when the bowl is empty).")]
    [SerializeField] GameObject bowlSalsa;
    [Tooltip("World-space label over the salsa bowl: 'Salsa x2' or 'REFILL'.")]
    [SerializeField] TMPro.TMP_Text salsaBowlLabel;
    [Tooltip("Onions in the pan; their colour goes from raw to golden brown while frying.")]
    [SerializeField] Renderer panOnions;
    [SerializeField] Color rawOnionColor = new Color(0.95f, 0.9f, 0.75f);
    [SerializeField] Color friedOnionColor = new Color(0.55f, 0.3f, 0.1f);

    [Header("Toppings on the serving plate")]
    [SerializeField] GameObject plateSalsaLayer;
    [SerializeField] GameObject plateDa2aLayer;
    [SerializeField] GameObject plateOnionsLayer;

    HandItem hand;
    Station blender, pan;
    float blenderUntil, panUntil;
    int salsaServings;
    MaterialPropertyBlock onionBlock;

    /// <summary>Called from StartCooking and ClearCounter: empty hands, empty blender and pan, full salsa bowl.</summary>
    void StartToppings()
    {
        hand = HandItem.None;
        blender = Station.Empty;
        pan = Station.Empty;
        salsaServings = salsaServingsPerFill;
        RefreshToppings();
    }

    void UpdateToppings()
    {
        if (blender == Station.Working && Time.time >= blenderUntil)
        {
            blender = Station.Ready;
            ShowHint("Salsa is ready: click the salsa bowl to pour it in");
        }
        if (pan == Station.Working && Time.time >= panUntil)
        {
            pan = Station.Ready;
            ShowHint("Onions are golden: click the pan to put them on the plate");
        }

        ShowTimer(blenderTimer, blender == Station.Working ? blenderUntil : 0f, blendSeconds, blender == Station.Ready);
        ShowTimer(panTimer, pan == Station.Working ? panUntil : 0f, onionFrySeconds, pan == Station.Ready);

        // onions brown while frying
        if (panOnions != null && pan != Station.Empty)
        {
            float t = pan == Station.Ready ? 1f : 1f - Mathf.Clamp01((panUntil - Time.time) / onionFrySeconds);
            if (onionBlock == null) onionBlock = new MaterialPropertyBlock();
            onionBlock.SetColor(BaseColorId, Color.Lerp(rawOnionColor, friedOnionColor, t));
            panOnions.SetPropertyBlock(onionBlock);
        }
    }

    /// <summary>Clicks on the topping parts of the stand (called from PressOn in Cooking).</summary>
    void PressOnTopping(KosharyItem item)
    {
        switch (item)
        {
            case KosharyItem.Tomatoes: PickUp(HandItem.Tomato); break;
            case KosharyItem.Onions: PickUp(HandItem.Onion); break;
            case KosharyItem.Blender: UseBlender(); break;
            case KosharyItem.SalsaBowl: UseSalsaBowl(); break;
            case KosharyItem.Da2aBowl: UseDa2aBowl(); break;
            case KosharyItem.Pan: UsePan(); break;
        }
        RefreshToppings();
    }

    void PickUp(HandItem what)
    {
        if (hand == what)
        {
            hand = HandItem.None; // clicking the same crate again puts it back
            ShowHint("Put it back");
            return;
        }
        if (hand != HandItem.None)
        {
            ShowHint("Your hands are full: click the " + HandName(hand).ToLower() + " crate to put it back");
            return;
        }
        hand = what;
        ShowHint(what == HandItem.Tomato ? "Now click the blender" : "Now click the pan");
        TutorialDid(what == HandItem.Tomato ? TutorialStep.Tomato : TutorialStep.Onion);
    }

    void UseBlender()
    {
        if (hand == HandItem.Tomato)
        {
            if (blender != Station.Empty)
            {
                ShowHint(blender == Station.Working ? "The blender is busy" : "Pour the salsa into the salsa bowl first");
                return;
            }
            hand = HandItem.None;
            blender = Station.Working;
            blenderUntil = Time.time + blendSeconds;
            TutorialDid(TutorialStep.Blender);
            return;
        }
        if (blender == Station.Working)
            ShowHint("Blending... (" + (blenderUntil - Time.time).ToString("0.0") + " s)");
        else if (blender == Station.Ready)
            ShowHint("Click the salsa bowl to pour the salsa in");
        else
            ShowHint(hand == HandItem.Onion ? "Onions go in the pan, not the blender" : "Bring a tomato from the crate first");
    }

    void UseSalsaBowl()
    {
        // pour the blender into the bowl when there is room
        if (blender == Station.Ready && salsaServings < salsaServingsPerFill)
        {
            blender = Station.Empty;
            salsaServings = salsaServingsPerFill;
            ShowHint("Salsa bowl filled (enough for " + salsaServingsPerFill + " plates)");
            TutorialDid(TutorialStep.PourSalsa);
            return;
        }
        if (plate == null)
        {
            ShowHint("Put the koshary on a plate first: click the clean plates");
            return;
        }
        if (plate.salsa)
        {
            ShowHint("This plate already has salsa");
            return;
        }
        if (salsaServings <= 0)
        {
            ShowHint(blender == Station.Working ? "Wait for the blender, then pour the salsa in" : "The salsa bowl is empty: blend a tomato to refill it");
            return;
        }
        salsaServings--;
        AddTopping(KosharyItem.SalsaBowl);
    }

    void UseDa2aBowl()
    {
        if (plate == null)
        {
            ShowHint("Put the koshary on a plate first: click the clean plates");
            return;
        }
        if (plate.da2a)
        {
            ShowHint("This plate already has da2a");
            return;
        }
        AddTopping(KosharyItem.Da2aBowl);
    }

    void UsePan()
    {
        if (hand == HandItem.Onion)
        {
            if (pan != Station.Empty)
            {
                ShowHint(pan == Station.Working ? "The pan is busy" : "Put the fried onions on a plate first");
                return;
            }
            hand = HandItem.None;
            pan = Station.Working;
            panUntil = Time.time + onionFrySeconds;
            TutorialDid(TutorialStep.Pan);
            return;
        }
        if (pan == Station.Working)
        {
            ShowHint("The onions are still frying (" + (panUntil - Time.time).ToString("0.0") + " s)");
            return;
        }
        if (pan == Station.Empty)
        {
            ShowHint(hand == HandItem.Tomato ? "Tomatoes go in the blender, not the pan" : "Bring an onion from the crate first");
            return;
        }
        // fried onions are ready
        if (plate == null)
        {
            ShowHint("Put the koshary on a plate first: click the clean plates");
            return;
        }
        if (plate.onions)
        {
            ShowHint("This plate already has onions");
            return;
        }
        pan = Station.Empty;
        AddTopping(KosharyItem.Onions);
    }

    void AddTopping(KosharyItem topping)
    {
        plate.Add(topping);
        RefreshPlate();
        RefreshTicket();
        Debug.Log("Koshary: added " + ItemName(topping) + " to the plate");
        TutorialDid(topping == KosharyItem.SalsaBowl ? TutorialStep.AddSalsa : topping == KosharyItem.Da2aBowl ? TutorialStep.Da2a : TutorialStep.AddOnions);
    }

    // ---------- visuals ----------

    void RefreshToppings()
    {
        SetActive(blenderSalsa, blender != Station.Empty);
        SetActive(bowlSalsa, salsaServings > 0);
        if (salsaBowlLabel != null)
        {
            salsaBowlLabel.text = salsaServings > 0 ? "Salsa x" + salsaServings : "REFILL";
            salsaBowlLabel.color = salsaServings > 0 ? new Color(0.15f, 0.15f, 0.15f) : new Color(0.85f, 0.1f, 0.1f);
        }
        if (panOnions != null) SetActive(panOnions.gameObject, pan != Station.Empty);

        if (hud != null)
        {
            SetActive(hud.inHandTag, hand != HandItem.None);
            if (hud.inHandLabel != null) hud.inHandLabel.text = "In hand: " + HandName(hand);
        }
    }

    void RefreshPlateToppings()
    {
        SetActive(plateSalsaLayer, plate != null && plate.salsa);
        SetActive(plateDa2aLayer, plate != null && plate.da2a);
        SetActive(plateOnionsLayer, plate != null && plate.onions);
    }

    /// <summary>Shows a cook timer while 'until' is in the future, 'Ready!' when ready, hides it otherwise.</summary>
    void ShowTimer(KosharyCookTimerView timer, float until, float total, bool ready = false)
    {
        if (timer == null) return;
        float left = until - Time.time;
        bool on = left > 0f || ready;
        SetActive(timer.gameObject, on);
        if (!on) return;
        if (timer.fill != null)
        {
            float fraction = ready ? 1f : 1f - Mathf.Clamp01(left / Mathf.Max(0.01f, total));
            timer.fill.rectTransform.anchorMax = new Vector2(fraction, 1f);
            timer.fill.color = ready ? new Color(0.25f, 0.8f, 0.3f) : new Color(1f, 0.7f, 0.15f);
        }
        if (timer.label != null) timer.label.text = ready ? "Ready!" : left.ToString("0.0") + " s";
        if (rayCamera != null) timer.transform.rotation = rayCamera.transform.rotation; // face the chef
    }

    static string HandName(HandItem item)
    {
        return item == HandItem.Tomato ? "Tomato" : item == HandItem.Onion ? "Onion" : "";
    }
}
