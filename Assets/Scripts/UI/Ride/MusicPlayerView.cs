using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tuk-tuk music box (Parts/MusicPlayer prefab, inside Directions): paper sticker with the track name and
/// PREV / PLAY / NEXT, an X that folds it into the single MUSIC button above CONTROLS.
/// References only; TukTukMusicPlayer fills it in and hooks up the buttons.
/// </summary>
public class MusicPlayerView : MonoBehaviour
{
    [Header("Open box (bottom centre)")]
    public GameObject box;
    public TMP_Text trackText;
    public Button previousButton;
    public Button playButton;
    public TMP_Text playLabel;
    public Button nextButton;
    [Tooltip("Round X in the box's corner: folds the box into the MUSIC button.")]
    public Button closeButton;

    [Header("Folded (bottom right, above CONTROLS)")]
    public Button musicButton;
}
