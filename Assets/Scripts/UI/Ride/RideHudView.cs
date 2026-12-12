using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Top-left readouts: the tin 7asala money box, fuel bar, MENU button, clock and speedometer (RideHUD prefab).</summary>
public class RideHudView : MonoBehaviour
{
    [Header("Money")]
    public HasalaView money;

    [Header("Fuel")]
    public TMP_Text fuelText;
    public Image fuelFill;

    [Header("Clock and speed")]
    public TMP_Text worldClockText;
    public GameObject speedPanel;
    public TMP_Text speedText;

    [Header("Buttons")]
    public Button menuButton;
}
