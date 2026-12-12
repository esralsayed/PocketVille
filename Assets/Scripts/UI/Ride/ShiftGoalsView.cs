using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shift goals (Assets/Prefabs/UI/Ride/Parts/ShiftGoals.prefab), shared by the driver and the chef:
/// a GOALS (G) paper button next to MENU and a small paper card listing this shift's pass rules,
/// each with a tick or a cross. The X on the card (or G / the GOALS button) folds the card away.
/// Holds references only; RickshawRideSystem / KosharyStandSystem fill it in and hook up the buttons.
/// </summary>
public class ShiftGoalsView : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public GameObject root;
        public Image icon;     // tick or cross
        public TMP_Text label;
        public TMP_Text value;
    }

    [Header("Folded: the GOALS (G) button next to MENU")]
    public Button goalsButton;

    [Header("Open: the paper card")]
    public GameObject card;
    public TMP_Text subtitle;   // shift name + rank
    public Row[] rows = new Row[5];
    [Tooltip("Round X in the card's corner: folds the card away.")]
    public Button closeButton;

    [Header("Look")]
    public Sprite tickSprite;
    public Sprite crossSprite;
    public Color passColor = new Color32(0x3E, 0x8E, 0x5A, 0xFF);    // rule met
    public Color pendingColor = new Color32(0x1E, 0x1B, 0x18, 0x66); // not met yet, still possible
    public Color failColor = new Color32(0xD9, 0x41, 0x2B, 0xFF);    // rule broken

    public enum State { Pending, Passed, Broken }

    public void SetRow(int index, string label, string value, State state)
    {
        Row r = rows[index];
        if (!r.root.activeSelf) r.root.SetActive(true);
        r.label.text = label;
        r.value.text = value;
        r.icon.sprite = state == State.Passed ? tickSprite : crossSprite;
        r.icon.color = state == State.Passed ? passColor : state == State.Broken ? failColor : pendingColor;
        r.value.color = state == State.Broken ? failColor : r.label.color;
    }

    public void HideRowsFrom(int index)
    {
        for (int i = index; i < rows.Length; i++)
            if (rows[i].root.activeSelf) rows[i].root.SetActive(false);
    }

    /// <summary>shown = a shift is running and nothing covers the HUD; open = the card is unfolded (GOALS button hidden).</summary>
    public void SetVisible(bool shown, bool open)
    {
        if (gameObject.activeSelf != shown) gameObject.SetActive(shown);
        if (card.activeSelf != open) card.SetActive(open);
        // the open card sits in the button's spot, so the button only shows while the card is folded
        if (goalsButton.gameObject.activeSelf == open) goalsButton.gameObject.SetActive(!open);
    }
}
