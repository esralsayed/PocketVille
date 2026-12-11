using UnityEngine;
using UnityEngine.UI;

/// <summary>Top-left readouts: the tin 7asala money box, fuel bar, MENU button, clock and speedometer (RideHUD prefab).</summary>
public class RideHudView : MonoBehaviour
{
    [Header("Money")]
    public HasalaView money;

    [Header("Fuel")]
    public Text fuelText;
    public Image fuelFill;

    [Header("Clock and speed")]
    public Text worldClockText;
    public GameObject speedPanel;
    public Text speedText;

    [Header("Buttons")]
    public Button menuButton;
}
