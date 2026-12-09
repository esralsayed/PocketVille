using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sits on a small world-space CookTimer canvas inside KosharyRole (above the pot, the blender and
/// the pan). Like the other View scripts it only holds references; KosharyStandSystem shows it,
/// sets the bar width and the seconds, and turns it to face the camera.
/// </summary>
public class KosharyCookTimerView : MonoBehaviour
{
    [Tooltip("The coloured part of the bar; its width follows the time left.")]
    public Image fill;
    [Tooltip("Seconds left, e.g. '1.4 s', or 'Ready!'.")]
    public TMP_Text label;
}
