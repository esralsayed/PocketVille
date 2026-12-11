using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// End-of-shift receipt (Assets/Prefabs/UI/Ride/ShiftReceipt.prefab): SHIFT DONE! / SHIFT FAILED, one row per
/// contract rule with a tick or a cross (the rule that failed is highlighted red), the bonus or the restored wallet,
/// and the buttons. Holds references only; RickshawRideSystem fills it in and hooks up the buttons.
/// </summary>
public class ShiftReceiptView : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public GameObject root;
        public Image icon;        // tick or cross
        public TMP_Text label;
        public TMP_Text value;
        public Image highlight;   // red marker behind the failed rule
    }

    public Animator animator;
    public TMP_Text title;
    public TMP_Text subtitle;
    public Row[] rows = new Row[5];
    public TMP_Text moneyLabel;
    public TMP_Text moneyValue;
    public TMP_Text note;

    [Header("Stamp (PAID / VOID)")]
    public TMP_Text stampText;
    public Graphic[] stampInk;    // rings + text, recoloured together

    [Header("Look")]
    public Sprite tickSprite;
    public Sprite crossSprite;
    public Color passColor = new Color32(0x3E, 0x8E, 0x5A, 0xFF);
    public Color failColor = new Color32(0xD9, 0x53, 0x4A, 0xFF);

    [Header("Buttons")]
    public Button nextShiftButton;
    public Button retryButton;
    public Button itemShopButton;
    public Button mainMenuButton;

    public void SetRow(int index, string label, string value, bool passed, bool failedRule)
    {
        Row r = rows[index];
        r.root.SetActive(true);
        r.label.text = label;
        r.value.text = value;
        r.icon.sprite = passed ? tickSprite : crossSprite;
        r.icon.color = passed ? passColor : failColor;
        r.highlight.gameObject.SetActive(failedRule);
    }

    public void HideRowsFrom(int index)
    {
        for (int i = index; i < rows.Length; i++)
            rows[i].root.SetActive(false);
    }

    public void SetStamp(string text, Color color)
    {
        stampText.text = text;
        foreach (Graphic g in stampInk)
            if (g != null) g.color = new Color(color.r, color.g, color.b, g.color.a);
    }

    public void Show()
    {
        gameObject.SetActive(true);
        if (animator != null)
        {
            animator.Rebind();
            animator.Play(0, 0, 0f);
        }
    }
}
