
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The one money display for every role (city scene, GameplayHUD). With a HasalaView set it drives the tin
/// 7asala: the amount on its label, coins popping in when money goes up, a rattle and a red "-N" when it goes
/// down. Without one it falls back to the old plain text box.
/// </summary>
public class MoneyHUD : MonoBehaviour
{
    [Tooltip("The tin 7asala (MoneyHasala prefab). Leave empty for the old text box.")]
    [SerializeField] private HasalaView hasala;
    [SerializeField] private TMP_Text moneyText;

    [Header("Deduction feedback")]
    [SerializeField] private float flashSeconds = 3f;
    [SerializeField] private float flashInterval = 0.25f;
    [SerializeField] private Color deductionTextColor = new Color(1f, 0.15f, 0.12f, 1f);
    [SerializeField] private Color deductionBoxTint = new Color(1f, 0.3f, 0.3f, 1f);

    Image box;
    Color normalTextColor = Color.white;
    Color normalBoxColor = Color.white;
    bool capturedColors;
    float flashEnds;
    int lastMoney = -1;       // to tell money coming in from money going out
    CanvasGroup group;

    private void Awake()
    {
        box = GetComponent<Image>();
    }

    bool subscribed;

    private void OnEnable()
    {
        TrySubscribe();
    }

    // Playing the city scene directly can enable this before MoneyManager exists, so keep trying in Update.
    void TrySubscribe()
    {
        if (subscribed || MoneyManager.Instance == null)
            return;

        MoneyManager.Instance.OnMoneyChanged += UpdateMoney;
        subscribed = true;
        lastMoney = MoneyManager.Instance.CurrentMoney; // no effect for the amount we start with
        UpdateMoney(lastMoney);
    }

    private void OnDisable()
    {
        if (subscribed && MoneyManager.Instance != null)
        {
            MoneyManager.Instance.OnMoneyChanged -= UpdateMoney;
        }
        subscribed = false;
        StopFlash();
    }

    private void Update()
    {
        if (!subscribed)
            TrySubscribe();

        if (flashEnds <= 0f)
            return;

        float now = Time.unscaledTime;
        if (now >= flashEnds)
        {
            StopFlash();
            return;
        }

        // Blink the box red and normal, with the number held red the whole time.
        int step = Mathf.FloorToInt((flashEnds - now) / Mathf.Max(0.05f, flashInterval));
        bool on = step % 2 == 0;
        if (box != null)
            box.color = on ? deductionBoxTint : normalBoxColor;
        if (moneyText != null)
            moneyText.color = deductionTextColor;
    }

    /// <summary>Hides the display without switching it off (e.g. while a full-screen driver panel is open).</summary>
    public void SetHidden(bool hidden)
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = hidden ? 0f : 1f;
    }

    /// <summary>Flashes the money box red for a few seconds after coins are taken.
    /// The tin needs no call: it reacts to the money change itself.</summary>
    public void ShowDeduction(int amount)
    {
        if (amount <= 0 || hasala != null)
            return;

        CaptureColors();
        flashEnds = Time.unscaledTime + Mathf.Max(0.5f, flashSeconds);
        if (moneyText != null)
            moneyText.color = deductionTextColor;
        if (box != null)
            box.color = deductionBoxTint;
        Refresh();
    }

    void CaptureColors()
    {
        if (capturedColors)
            return;
        if (box == null)
            box = GetComponent<Image>();
        if (box != null)
            normalBoxColor = box.color;
        if (moneyText != null)
            normalTextColor = moneyText.color;
        capturedColors = true;
    }

    void StopFlash()
    {
        flashEnds = 0f;
        if (!capturedColors)
            return;
        if (box != null)
            box.color = normalBoxColor;
        if (moneyText != null)
            moneyText.color = normalTextColor;
    }

    private void UpdateMoney(int amount)
    {
        if (hasala != null)
        {
            int diff = lastMoney >= 0 ? amount - lastMoney : 0;
            lastMoney = amount;
            // PlayEarn first: it starts the label counting up from the old amount, SetAmount then gives the new total
            if (diff > 0) hasala.PlayEarn(diff);
            hasala.SetAmount(amount, false);
            if (diff < 0) hasala.ShowDeduction(-diff);
            return;
        }
        Refresh();
    }

    void Refresh()
    {
        if (hasala != null || moneyText == null || MoneyManager.Instance == null)
            return;

        moneyText.text = "$" + MoneyManager.Instance.CurrentMoney.ToString("N0");
    }
}
