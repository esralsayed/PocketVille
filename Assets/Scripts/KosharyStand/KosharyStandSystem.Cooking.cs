using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cooking part of the Koshary Chef role.
///  - Rice and macarona: press on the bowl, drag the scoop, let go over the pot.
///  - 3ads and 7omos: click the bowl.
///  - The steps must go Rice -> Macarona -> 3ads -> 7omos. A step out of order is refused with a hint.
///  - Rice cooks for riceCookSeconds and macarona for macaronaCookSeconds (a timer floats above the
///    pot); the next step waits until the cooking is done.
///  - Toppings (salsa, da2a, fried onions) go on the plate: see KosharyStandSystem.Toppings.cs.
///  - Click the clean plates: the pot's contents go onto the serving plate on the counter.
///  - Hover the pot: an 'Empty pot' button appears above it; clicking that button empties the pot
///    (to start over after a mistake). Clicking the pot itself does nothing, so it is never emptied by accident.
/// The food layers, scoop and plate are objects inside the KosharyRole prefab; this code only
/// shows and hides them.
/// </summary>
public partial class KosharyStandSystem
{
    [Header("Pot (food layers inside the pot, hidden when empty)")]
    [SerializeField] GameObject potRiceLayer;
    [SerializeField] GameObject potMacaronaLayer;
    [SerializeField] GameObject potAdasLayer;
    [SerializeField] GameObject potHummusLayer;

    [Header("Serving plate on the counter (hidden until a plate is presented)")]
    [SerializeField] GameObject servingPlate;
    [SerializeField] GameObject plateRiceLayer;
    [SerializeField] GameObject plateMacaronaLayer;
    [SerializeField] GameObject plateAdasLayer;
    [SerializeField] GameObject plateHummusLayer;

    [Header("Drag scoop (follows the mouse while dragging rice or macarona)")]
    [SerializeField] Transform dragScoop;
    [SerializeField] GameObject riceScoop;
    [SerializeField] GameObject macaronaScoop;
    [Tooltip("The scoop floats on a flat plane at this height (world Y of this object) while dragging.")]
    [SerializeField] Transform scoopHeight;

    [Header("Cooking times")]
    [SerializeField] float riceCookSeconds = 2f;
    [SerializeField] float macaronaCookSeconds = 3f;
    [Tooltip("Small world-space timer above the pot (CookTimer inside KosharyRole).")]
    [SerializeField] KosharyCookTimerView potTimer;

    [Header("Messages")]
    [SerializeField] float hintSeconds = 2f;
    [Tooltip("Seconds the Empty pot button stays after the mouse leaves the pot (time to reach it).")]
    [SerializeField] float emptyPotButtonGrace = 0.6f;
    [Tooltip("How far above the top of the pot the Empty pot button sits, in screen pixels.")]
    [SerializeField] float emptyPotButtonOffset = 12f;

    readonly KosharyDish pot = new KosharyDish();
    KosharyDish plate;                 // null when no plate is on the counter
    bool dragging;
    KosharyItem dragItem;
    float hintUntil;
    float potCookUntil, potCookTotal; // the pot is cooking while Time.time < potCookUntil
    KosharyItem potCookItem;
    float emptyPotButtonUntil;
    bool emptyPotButtonWired;

    bool PotCooking { get { return Time.time < potCookUntil; } }

    void StartCooking()
    {
        dragging = false;
        if (dragScoop != null) dragScoop.gameObject.SetActive(false);
        pot.Clear();
        potCookUntil = 0f;
        plate = null;
        RefreshPot();
        RefreshPlate();
        ShowHint("");
        StartToppings(); // KosharyStandSystem.Toppings.cs
    }

    void UpdateCooking()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        if (dragging)
        {
            MoveScoop(mouse.position.ReadValue());
            if (mouse.leftButton.wasReleasedThisFrame)
                Drop();
        }
        else if (mouse.leftButton.wasPressedThisFrame && !PointerOverUi())
        {
            if (hovered != null)
                PressOn(hovered);
            else if (hoveredCustomer != null)
                Serve();
        }

        if (hintUntil > 0f && Time.unscaledTime > hintUntil)
            ShowHint("");

        ShowTimer(potTimer, potCookUntil, potCookTotal);
        UpdateEmptyPotButton();
    }

    /// <summary>Shows the Empty pot button above the pot while the mouse is on a pot with food in it.</summary>
    void UpdateEmptyPotButton()
    {
        if (hud == null || hud.emptyPotButton == null) return;
        if (!emptyPotButtonWired)
        {
            hud.emptyPotButton.onClick.AddListener(OnEmptyPotButton);
            emptyPotButtonWired = true;
        }
        if (hovered != null && hovered.item == KosharyItem.Pot && !dragging)
            emptyPotButtonUntil = Time.unscaledTime + emptyPotButtonGrace;

        bool show = !pot.IsEmpty && Time.unscaledTime < emptyPotButtonUntil;
        SetActive(hud.emptyPotButton.gameObject, show);
        if (!show || rayCamera == null) return;

        // sit just above the top of the pot on screen
        KosharyIngredient potPart = FindPart(KosharyItem.Pot);
        Collider c = potPart != null ? potPart.GetComponent<Collider>() : null;
        if (c == null) return;
        Vector3 top = new Vector3(c.bounds.center.x, c.bounds.max.y, c.bounds.center.z);
        Vector3 screen = rayCamera.WorldToScreenPoint(top);
        hud.emptyPotButton.transform.position = new Vector3(screen.x, screen.y + emptyPotButtonOffset, 0f);
    }

    void OnEmptyPotButton()
    {
        emptyPotButtonUntil = 0f;
        if (tutorialActive)
        {
            ShowHint("Follow the arrow");
            return;
        }
        EmptyPot();
    }

    void HideEmptyPotButton()
    {
        emptyPotButtonUntil = 0f;
        if (hud != null && hud.emptyPotButton != null) SetActive(hud.emptyPotButton.gameObject, false);
    }

    static bool PointerOverUi()
    {
        // clicks on HUD buttons (Skip, Tutorial) must not also click the stand behind them
        UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
        return es != null && es.IsPointerOverGameObject();
    }

    void PressOn(KosharyIngredient ingredient)
    {
        if (tutorialActive && !TutorialAllows(ingredient.item))
        {
            ShowHint("Follow the arrow");
            return;
        }
        switch (ingredient.item)
        {
            case KosharyItem.Rice:
            case KosharyItem.Macarona:
                if (ingredient.interaction == KosharyIngredient.Interaction.Drag)
                    StartDrag(ingredient.item);
                else
                    TryAdd(ingredient.item);
                break;
            case KosharyItem.Adas:
            case KosharyItem.Hummus:
                TryAdd(ingredient.item);
                break;
            case KosharyItem.Pot:
                // emptying is only done with the Empty pot button, so a stray click never loses the food
                if (!pot.IsEmpty) ShowHint("To start over, use the Empty pot button above the pot");
                break;
            case KosharyItem.CleanPlates:
                PresentPlate();
                break;
            case KosharyItem.DirtyPlates:
                ShowHint("Washing plates comes later");
                break;
            default:
                PressOnTopping(ingredient.item); // KosharyStandSystem.Toppings.cs
                break;
        }
    }

    // ---------- step rules ----------

    /// <summary>Checks the Rice -> Macarona -> 3ads -> 7omos order. Returns "" when the step is allowed.</summary>
    string WhyRefused(KosharyItem item)
    {
        if (pot.Has(item))
            return ItemName(item) + " is already in the pot";
        if (PotCooking)
            return ItemName(potCookItem) + " is still cooking (" + (potCookUntil - Time.time).ToString("0.0") + " s)";
        if (item == KosharyItem.Rice)
            return "";
        if (!pot.rice)
            return "Add rice first";
        if (item == KosharyItem.Macarona)
            return "";
        if (!pot.macarona)
            return "Add macarona first";
        if (item == KosharyItem.Adas && pot.hummus)
            return "3ads goes in before 7omos";
        return "";
    }

    void StartDrag(KosharyItem item)
    {
        string refused = WhyRefused(item);
        if (refused.Length > 0)
        {
            ShowHint(refused);
            return;
        }
        dragging = true;
        dragItem = item;
        if (dragScoop != null)
        {
            dragScoop.gameObject.SetActive(true);
            if (riceScoop != null) riceScoop.SetActive(item == KosharyItem.Rice);
            if (macaronaScoop != null) macaronaScoop.SetActive(item == KosharyItem.Macarona);
            MoveScoop(Mouse.current.position.ReadValue());
        }
    }

    void MoveScoop(Vector2 screenPos)
    {
        if (dragScoop == null || rayCamera == null)
            return;
        // the scoop slides on a flat, invisible plane just above the counter, under the mouse
        float height = scoopHeight != null ? scoopHeight.position.y : dragScoop.position.y;
        Plane plane = new Plane(Vector3.up, new Vector3(0f, height, 0f));
        Ray ray = rayCamera.ScreenPointToRay(screenPos);
        float enter;
        if (plane.Raycast(ray, out enter))
            dragScoop.position = ray.GetPoint(enter);
    }

    void Drop()
    {
        dragging = false;
        if (dragScoop != null) dragScoop.gameObject.SetActive(false);

        KosharyIngredient target = IngredientUnderMouse();
        if (target == null || target.item != KosharyItem.Pot)
        {
            ShowHint("Let go over the pot to add " + ItemName(dragItem).ToLower());
            return;
        }
        TryAdd(dragItem);
    }

    void TryAdd(KosharyItem item)
    {
        string refused = WhyRefused(item);
        if (refused.Length > 0)
        {
            ShowHint(refused);
            return;
        }
        pot.Add(item);
        if (item == KosharyItem.Rice || item == KosharyItem.Macarona)
        {
            // the bases need to cook before the next step
            potCookItem = item;
            potCookTotal = item == KosharyItem.Rice ? riceCookSeconds : macaronaCookSeconds;
            potCookUntil = Time.time + potCookTotal;
        }
        RefreshPot();
        RefreshTicket();
        Debug.Log("Koshary: added " + item + " to the pot");
        OnTutorialAdded(item);
    }

    void EmptyPot()
    {
        if (pot.IsEmpty)
        {
            ShowHint("The pot is empty. Drag rice into it");
            return;
        }
        pot.Clear();
        potCookUntil = 0f;
        RefreshPot();
        RefreshTicket();
        ShowHint("Pot emptied");
    }

    void PresentPlate()
    {
        if (plate != null)
        {
            ShowHint("A plate is already on the counter. Click the customer to serve it");
            return;
        }
        if (!pot.HasBases)
        {
            ShowHint(pot.rice ? "Add macarona first" : "Cook first: drag rice to the pot");
            return;
        }
        if (PotCooking)
        {
            ShowHint(ItemName(potCookItem) + " is still cooking (" + (potCookUntil - Time.time).ToString("0.0") + " s)");
            return;
        }
        plate = pot.Copy();
        pot.Clear();
        RefreshPot();
        RefreshPlate();
        RefreshTicket();
        OnTutorialPlated();
    }

    /// <summary>Takes the plate off the counter (when serving).</summary>
    KosharyDish TakePlate()
    {
        KosharyDish taken = plate;
        plate = null;
        RefreshPlate();
        return taken;
    }

    // ---------- visuals ----------

    void RefreshPot()
    {
        SetActive(potRiceLayer, pot.rice);
        SetActive(potMacaronaLayer, pot.macarona);
        SetActive(potAdasLayer, pot.adas);
        SetActive(potHummusLayer, pot.hummus);
    }

    void RefreshPlate()
    {
        SetActive(servingPlate, plate != null);
        if (plate == null)
        {
            RefreshPlateToppings();
            return;
        }
        SetActive(plateRiceLayer, plate.rice);
        SetActive(plateMacaronaLayer, plate.macarona);
        SetActive(plateAdasLayer, plate.adas);
        SetActive(plateHummusLayer, plate.hummus);
        RefreshPlateToppings(); // KosharyStandSystem.Toppings.cs
    }

    void ShowHint(string text)
    {
        hintUntil = text.Length > 0 ? Time.unscaledTime + hintSeconds : 0f;
        if (hud == null) return;
        if (hud.hintLabel != null) hud.hintLabel.text = text;
        if (hud.hintBox != null) hud.hintBox.SetActive(text.Length > 0);
    }

    static void SetActive(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }

    static string ItemName(KosharyItem item)
    {
        switch (item)
        {
            case KosharyItem.Adas: return "3ads";
            case KosharyItem.Hummus: return "7omos";
            case KosharyItem.SalsaBowl: return "Salsa";
            case KosharyItem.Da2aBowl: return "Da2a";
            case KosharyItem.Onions: return "Onions";
            case KosharyItem.Tomatoes: return "Tomato";
            default: return item.ToString();
        }
    }
}
