using TMPro;
using UnityEngine;

/// <summary>
/// Bottom-centre action prompt (Parts/ActionPrompt prefab): a street-sign diamond with "P" or the Enter arrow,
/// and a cream sticker with the action ("PICK UP") and an optional small line under it.
/// References only + a short pop when the prompt appears or changes; RickshawRideSystem decides what to show.
/// </summary>
public class ActionPromptView : MonoBehaviour
{
    public enum Kind { P, Enter }

    [Tooltip("The part that pops (sign + sticker). Its scale is animated.")]
    public RectTransform body;
    [Tooltip("The red P letter on the diamond.")]
    public GameObject pLetter;
    [Tooltip("The red return arrow on the diamond (Enter key).")]
    public GameObject enterIcon;
    public TMP_Text titleText;
    public TMP_Text subText;

    const float PopTime = 0.2f;
    float popStart = -1f;
    Kind shownKind;
    string shownTitle;

    /// <summary>Shows the prompt; pops only when it appears or the action changes (safe to call every frame).</summary>
    public void Show(Kind kind, string title, string sub)
    {
        bool changed = !gameObject.activeSelf || kind != shownKind || title != shownTitle;
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        pLetter.SetActive(kind == Kind.P);
        enterIcon.SetActive(kind == Kind.Enter);
        if (titleText.text != title) titleText.text = title;
        bool hasSub = !string.IsNullOrEmpty(sub);
        if (subText.gameObject.activeSelf != hasSub) subText.gameObject.SetActive(hasSub);
        if (hasSub && subText.text != sub) subText.text = sub;

        shownKind = kind;
        shownTitle = title;
        if (changed) popStart = Time.unscaledTime;
    }

    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    void Update()
    {
        if (popStart < 0f) return;
        // 0.8 -> 1.05 -> 1 in about 0.2 s, on unscaled time
        float t = (Time.unscaledTime - popStart) / PopTime;
        float s;
        if (t >= 1f) { s = 1f; popStart = -1f; }
        else if (t < 0.6f) s = Mathf.Lerp(0.8f, 1.05f, Mathf.SmoothStep(0f, 1f, t / 0.6f));
        else s = Mathf.Lerp(1.05f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f));
        body.localScale = new Vector3(s, s, 1f);
    }

    void OnDisable()
    {
        popStart = -1f;
        if (body != null) body.localScale = Vector3.one;
    }
}
