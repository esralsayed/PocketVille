using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel shown after each drop-off: title, 5 stars, fare / tip and notes (RideResult prefab).</summary>
public class RideResultView : MonoBehaviour
{
    public TMP_Text title;
    public Image[] stars = new Image[5];
    public TMP_Text money;
    public TMP_Text notes;
}
