using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Root system of the Koshary Chef role. It lives on the KosharyRole prefab, which is placed in the city
/// scene (Assets/Prefabs/Koshary/KosharyRole.prefab).
///
/// When the active profile's role is not Koshary Chef, it switches itself off and the stand is just
/// scenery. When it is, it:
///  - moves the scene's Main Camera behind the counter (and pauses its Cinemachine brain),
///  - hides the vendor model (the player is the chef) and the driver-only fuel HUD,
///  - finds what is under the mouse (KosharyIngredient on the bowls, pot and plates).
///
/// Cooking lives in KosharyStandSystem.Cooking.cs and the customer in KosharyStandSystem.Customer.cs.
/// Shifts (timer, offers, chef rank, pause menu) live in KosharyStandSystem.Shifts.cs.
/// </summary>
public partial class KosharyStandSystem : MonoBehaviour
{
    [Header("Stand parts (set in the prefab)")]
    [Tooltip("Where the chef's eyes are. The counter camera sits here.")]
    [SerializeField] Transform counterCameraSpot;
    [Tooltip("The vendor model that comes with the stand. Hidden while the player is the chef.")]
    [SerializeField] GameObject vendorModel;
    [Tooltip("Spots in front of the counter where customers wait, front of the queue first.")]
    [SerializeField] Transform[] queueSpots;
    [Tooltip("The KosharyHUD prefab inside KosharyRole (hidden until the chef role starts).")]
    [SerializeField] KosharyHudView hud;

    [Header("Scene objects hidden in this role (by name)")]
    [SerializeField] string[] hideWhileChef = { "Fuel HUD" };

    Camera rayCamera;
    KosharyIngredient hovered;
    KosharyCustomer hoveredCustomer;

    void Start()
    {
        if (!Roles.IsActive(Roles.KosharyChef))
        {
            enabled = false; // another role is being played: the stand is scenery
            return;
        }

        if (vendorModel != null)
            vendorModel.SetActive(false);

        foreach (string objName in hideWhileChef)
        {
            GameObject go = GameObject.Find(objName);
            if (go != null) go.SetActive(false);
        }

        CreateCamera();
        if (hud != null)
        {
            hud.gameObject.SetActive(true);
            SetHoverText("");
        }
        else
            Debug.LogWarning("KosharyStandSystem: no KosharyHUD assigned, hover names will not show.");

        StartCooking();
        StartCustomers();
        StartTutorialIfNeeded();
        StartShifts();          // KosharyStandSystem.Shifts.cs (opens the shift picker unless the tutorial runs)
    }

    void Update()
    {
        UpdatePauseKey();       // KosharyStandSystem.Shifts.cs (G = goals card; Esc quits the game, QuitOnEsc)
        RefreshDayClock();      // KosharyStandSystem.Shifts.cs (shared DayNightSystem time)
        if (paused || ShiftPanelOpen)
        {
            // a menu is open: the stand cannot be used
            SetHoverText("");
            HideEmptyPotButton();
            return;
        }

        UpdateCameraControls(); // KosharyStandSystem.Camera.cs
        UpdateHover();
        UpdateTutorial();       // KosharyStandSystem.Tutorial.cs (before cooking, so it sees this frame's state)
        UpdateCooking();        // KosharyStandSystem.Cooking.cs
        UpdateToppings();       // KosharyStandSystem.Toppings.cs (blender, pan)
        UpdateCustomers();      // KosharyStandSystem.Customer.cs
        UpdateShift();          // KosharyStandSystem.Shifts.cs (timer)
    }


    /// <summary>
    /// Finds what is under the mouse: a stand part (KosharyIngredient) or a customer, whichever
    /// is closest to the camera. Both out values are null when the mouse is over nothing useful.
    /// </summary>
    void FindUnderMouse(out KosharyIngredient ingredient, out KosharyCustomer person)
    {
        ingredient = null;
        person = null;
        Mouse mouse = Mouse.current;
        if (mouse == null || rayCamera == null)
            return;

        Ray ray = rayCamera.ScreenPointToRay(mouse.position.ReadValue());
        RaycastHit[] hits = Physics.RaycastAll(ray, 20f, ~0, QueryTriggerInteraction.Collide);
        float bestDist = float.MaxValue;
        foreach (RaycastHit h in hits)
        {
            if (h.distance >= bestDist)
                continue;
            KosharyIngredient ing = h.collider.GetComponentInParent<KosharyIngredient>();
            KosharyCustomer cust = ing == null ? h.collider.GetComponentInParent<KosharyCustomer>() : null;
            if (ing == null && cust == null)
                continue;
            ingredient = ing;
            person = cust;
            bestDist = h.distance;
        }
    }

    /// <summary>The stand part under the mouse (or null).</summary>
    KosharyIngredient IngredientUnderMouse()
    {
        KosharyIngredient ingredient;
        KosharyCustomer person;
        FindUnderMouse(out ingredient, out person);
        return ingredient;
    }

    void UpdateHover()
    {
        FindUnderMouse(out hovered, out hoveredCustomer);
        if (dragging)
            SetHoverText(hovered != null && hovered.item == KosharyItem.Pot ? "Let go to add it to the pot" : "Drag it to the pot");
        else if (hovered != null)
            SetHoverText(hovered.DisplayName);
        else if (hoveredCustomer != null)
            SetHoverText(hoveredCustomer.Arrived ? "Customer (click to serve the plate)" : "Customer");
        else
            SetHoverText("");
    }

    void SetHoverText(string text)
    {
        if (hud != null && hud.hoverLabel != null)
        {
            hud.hoverLabel.text = text;
            hud.hoverLabel.transform.parent.gameObject.SetActive(text.Length > 0); // hide the label box when empty
        }
    }
}
