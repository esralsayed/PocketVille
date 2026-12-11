using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One classified ad in the newspaper item shop (prefab Assets/Main Menu Assets/Prefabs/Parts/SkinAd.prefab).
/// References only: ItemShopView fills these in. The ad's Button calls ItemShopView.Select(index)
/// through its OnClick list in the Inspector.
/// </summary>
public class SkinAdView : MonoBehaviour
{
    public Button button;
    public Image swatch;
    public TMP_Text nameText;
    public TMP_Text statusText;
    [Tooltip("Red \"EQUIPPED\" stamp, shown on the skin the profile is using.")]
    public GameObject equippedStamp;
    [Tooltip("Red marker loop, shown around the selected ad.")]
    public GameObject selectedMarker;
    [Tooltip("Grey wash over the ad while the skin is locked.")]
    public GameObject lockedShade;
}
