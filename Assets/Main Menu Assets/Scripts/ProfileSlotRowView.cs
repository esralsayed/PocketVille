using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One profile row in the Switch Profile popup (prefab Parts/ProfileSlotRow).
/// References only: SwitchProfileView fills in the texts.
/// </summary>
public class ProfileSlotRowView : MonoBehaviour
{
    public Button selectButton;
    public TMP_Text nameText;
    public TMP_Text infoText;
    public GameObject playingTag;
    public Button deleteButton;
    public TMP_Text deleteLabel;
}
