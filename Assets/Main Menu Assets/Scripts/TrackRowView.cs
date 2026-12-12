using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One song on the newspaper music chart (prefab Assets/Main Menu Assets/Prefabs/Parts/TrackRow.prefab).
/// References only: MusicShopView makes one copy per song and fills these in.
/// </summary>
public class TrackRowView : MonoBehaviour
{
    public TMP_Text chartNumber;
    public TMP_Text titleText;
    public TMP_Text artistText;
    public Button listenButton;
    public Image listenIcon;
    public Button buyButton;
    public TMP_Text buyLabel;
    [Tooltip("Red \"IN YOUR QUEUE\" stamp, shown once the song is bought.")]
    public GameObject inQueueStamp;
}
