using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Directions box (top), low-fuel warning, toast messages and the controls help (Directions prefab).</summary>
public class RideGuidanceView : MonoBehaviour
{
    [Header("Fonts")]
    [Tooltip("Heading font (Alfa Slab One). Registered at start so code can write <font=\"AlfaSlabOne SDF\"> inside Patrick Hand texts.")]
    public TMP_FontAsset headingFont;

    [Header("Directions (top centre)")]
    public TMP_Text guidanceText;

    [Header("Action prompt (bottom centre): P PICK UP / DROP OFF, Enter GET IN")]
    public ActionPromptView actionPrompt;

    [Header("Low fuel warning")]
    public GameObject fuelWarningBox;
    public Image fuelWarningImage;
    public TMP_Text fuelWarningText;

    [Header("Toast message (bottom centre)")]
    public GameObject toastBox;
    public TMP_Text toastText;

    [Header("Controls help (bottom right)")]
    public GameObject controlsPanel;
    public Button controlsButton;
}
