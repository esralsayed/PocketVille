using UnityEngine;

/// <summary>What a clickable part of the koshary stand is.</summary>
public enum KosharyItem
{
    Rice,
    Macarona,
    Adas,        // 3ads (lentils)
    Hummus,      // 7omos (chickpeas)
    Pot,
    CleanPlates,
    DirtyPlates,
    // toppings (added at the end so the numbers saved in the prefab stay the same)
    Tomatoes,    // crate: pick up a tomato for the blender
    Onions,      // crate: pick up an onion for the pan
    Blender,     // blends a tomato into salsa
    SalsaBowl,   // filled from the blender (2 plates per fill); also 'salsa' on a dish or order
    Da2aBowl,    // da2a (garlic and vinegar), always ready; also 'da2a' on a dish or order
    Pan,         // caramelises an onion; 'Onions' on a dish or order means fried onions
}

/// <summary>
/// Tag for one clickable part of the stand (a bowl, the pot, a plate pile). It needs a Collider on the
/// same object so the camera raycast can find it. KosharyStandSystem reads 'item' and 'interaction' to
/// decide what a press, drag or click does. This component has no logic of its own.
/// </summary>
public class KosharyIngredient : MonoBehaviour
{
    public enum Interaction
    {
        Click,  // press and release on it (3ads, 7omos, plates, pot)
        Drag,   // press on it, drag a scoop and let go over the pot (rice, macarona)
    }

    public KosharyItem item;
    public Interaction interaction = Interaction.Click;

    [Tooltip("Name shown to the player, e.g. on hover.")]
    public string displayName = "";

    [Tooltip("Hidden yellow copy of this part, switched on by the tutorial to point it out.")]
    public GameObject glow;

    public string DisplayName
    {
        get { return string.IsNullOrEmpty(displayName) ? item.ToString() : displayName; }
    }
}
