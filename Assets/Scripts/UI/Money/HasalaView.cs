using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The tin 7asala money box (MoneyHasala prefab). Holds references plus small helpers:
/// MoneyHUD writes the amount and asks for the effects
/// (PlayEarn when money comes in, ShowDeduction when money goes out).
/// </summary>
public class HasalaView : MonoBehaviour
{
    public Image tin;
    [Tooltip("The coin that sticks half out of the slot.")]
    public Image slotCoin;
    public TMP_Text amountText;
    [Tooltip("Red '-N' that floats up next to the tin on a fine.")]
    public TMP_Text deductionText;
    public Animator animator;

    [Header("Earning (coins pop in mid-screen, then fly into the slot)")]
    [Tooltip("Holder that is moved to the middle of the screen while coins are shown.")]
    public RectTransform earnPop;
    [Tooltip("Gold '+N' under the coins.")]
    public TMP_Text earnText;
    [Tooltip("Hidden Coin prefab copies inside EarnPop; only shown and moved, never created.")]
    public CoinView[] earnCoins;

    public Color amountColor = new Color32(0x1E, 0x1B, 0x18, 0xFF);
    public Color warningColor = new Color32(0xC6, 0x28, 0x28, 0xFF);

    static readonly int DropHash = Animator.StringToHash("CoinDrop");
    static readonly int RattleHash = Animator.StringToHash("Rattle");

    const float CoinGap = 108f;       // space between coins in the row
    const float PopTime = 0.32f;      // each coin grows in
    const float PopStagger = 0.06f;
    const float HoldTime = 0.55f;     // all coins on screen, so the player sees them
    const float FlyTime = 0.5f;       // each coin's flight to the slot
    const float FlyStagger = 0.08f;

    Coroutine earning;
    const float DeductionTime = 1.1f;  // red "-N" floats up and fades
    float deductionStarted = -1f;
    Vector2 deductionHome;
    bool deductionHomeSet;
    readonly System.Random rng = new System.Random();
    int target;          // the real money value
    float shown;         // the number on the label (counts up while coins land)
    bool counting;
    bool warning;

    public void SetAmount(int money, bool warn)
    {
        target = money;
        warning = warn || deductionStarted >= 0f;
        if (!counting) shown = money;
        WriteLabel();
    }

    /// <summary>Coins pop in near the middle of the screen, wait a moment, then fly into the slot.</summary>
    public void PlayEarn(int amount)
    {
        if (amount <= 0) return;
        if (!isActiveAndEnabled || earnPop == null || earnCoins == null || earnCoins.Length == 0)
        {
            PlayCoinDrop();
            return;
        }
        if (earning != null) StopEarn();
        earning = StartCoroutine(EarnRoutine(amount));
    }

    public void PlayCoinDrop()
    {
        if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger(DropHash);
    }

    public void PlayRattle()
    {
        if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger(RattleHash);
    }

    /// <summary>Money went out: the tin rattles, the label goes red and a red "-N" floats up beside it.</summary>
    public void ShowDeduction(int amount)
    {
        if (amount <= 0) return;
        PlayRattle();
        if (deductionText == null) return;
        if (!deductionHomeSet) { deductionHome = deductionText.rectTransform.anchoredPosition; deductionHomeSet = true; }
        deductionText.text = "-" + amount.ToString("N0"); // Alfa Slab One has no real minus sign
        deductionText.gameObject.SetActive(true);
        deductionStarted = Time.unscaledTime;
        warning = true;
        WriteLabel();
        UpdateDeduction();
    }

    void Update()
    {
        if (deductionStarted >= 0f) UpdateDeduction();
    }

    void UpdateDeduction()
    {
        float k = (Time.unscaledTime - deductionStarted) / DeductionTime;
        if (k >= 1f) { EndDeduction(); return; }
        k = Mathf.Clamp01(k);
        float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.65f, 1f, k));
        deductionText.rectTransform.anchoredPosition = deductionHome + new Vector2(0f, 30f * k);
        Color c = deductionText.color; c.a = fade; deductionText.color = c;
    }

    void EndDeduction()
    {
        deductionStarted = -1f;
        warning = false;
        WriteLabel();
        if (deductionText == null) return;
        deductionText.gameObject.SetActive(false);
        if (deductionHomeSet) deductionText.rectTransform.anchoredPosition = deductionHome;
    }

    void OnDisable()
    {
        // the HUD can be hidden mid-effect (contract board, receipt): never leave coins hanging
        if (earning != null) StopEarn();
        else HideEarn();
        if (deductionStarted >= 0f) EndDeduction();
    }

    void StopEarn()
    {
        if (earning != null) StopCoroutine(earning);
        earning = null;
        HideEarn();
    }

    void HideEarn()
    {
        counting = false;
        shown = target;
        WriteLabel();
        if (earnPop != null) earnPop.gameObject.SetActive(false);
    }

    void WriteLabel()
    {
        if (amountText == null) return;
        amountText.text = Mathf.RoundToInt(shown).ToString("N0");
        amountText.color = warning ? warningColor : amountColor;
    }

    IEnumerator EarnRoutine(int amount)
    {
        int n = Mathf.Min(earnCoins.Length, amount < 40 ? 3 : (amount < 120 ? 4 : 5));
        float from = shown;   // the number on the label now (the system may update target just after this call)
        counting = true;
        shown = from;
        WriteLabel();

        // put the holder a little above the middle of the screen (the HUD canvas)
        earnPop.gameObject.SetActive(true);
        RectTransform canvasRt = earnPop.GetComponentInParent<Canvas>().rootCanvas.transform as RectTransform;
        earnPop.position = canvasRt.TransformPoint(canvasRt.rect.center + new Vector2(0f, canvasRt.rect.height * 0.12f));
        earnPop.localScale = Vector3.one;

        // a mix of different coins: shuffle the 5 types (own random generator, separate from UnityEngine.Random)
        int[] types = { 0, 1, 2, 3, 4 };
        for (int i = types.Length - 1; i > 0; i--) { int j = rng.Next(i + 1); int tmp = types[i]; types[i] = types[j]; types[j] = tmp; }

        Vector3[] rest = new Vector3[n];
        for (int i = 0; i < earnCoins.Length; i++)
        {
            bool used = i < n;
            earnCoins[i].gameObject.SetActive(used);
            if (!used) continue;
            earnCoins[i].SetType((CoinView.CoinType)types[i % types.Length]);
            RectTransform c = (RectTransform)earnCoins[i].transform;
            c.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * CoinGap, 0f);
            c.localScale = Vector3.zero;
            c.localRotation = Quaternion.identity;
            rest[i] = c.position;
        }
        earnText.text = "+" + amount.ToString("N0");
        earnText.alpha = 1f;
        earnText.rectTransform.localScale = Vector3.zero;

        // 1. pop in: each coin rises a little and grows with an overshoot
        float t = 0f, popEnd = PopTime + PopStagger * (n - 1);
        while (t < popEnd)
        {
            t += Time.unscaledDeltaTime;
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.Clamp01((t - i * PopStagger) / PopTime);
                RectTransform c = (RectTransform)earnCoins[i].transform;
                c.localScale = Vector3.one * BackOut(k);
                c.position = rest[i] + earnPop.TransformVector(new Vector3(0f, -40f * (1f - k), 0f));
            }
            earnText.rectTransform.localScale = Vector3.one * BackOut(Mathf.Clamp01(t / PopTime));
            yield return null;
        }

        // 2. hold so the player can see what they earned
        float hold = 0f;
        while (hold < HoldTime) { hold += Time.unscaledDeltaTime; yield return null; }

        // 3. fly out to the slot one after another; each landing bounces the tin and counts the label up
        Vector3 slot = slotCoin != null ? slotCoin.rectTransform.position : transform.position;
        float slotScale = slotCoin != null ? slotCoin.rectTransform.rect.width / ((RectTransform)earnCoins[0].transform).rect.width : 0.5f;
        bool[] landed = new bool[n];
        int landedCount = 0;
        t = 0f;
        float flyEnd = FlyTime + FlyStagger * (n - 1);
        while (landedCount < n)
        {
            t += Time.unscaledDeltaTime;
            for (int i = 0; i < n; i++)
            {
                if (landed[i]) continue;
                float k = Mathf.Clamp01((t - i * FlyStagger) / FlyTime);
                float e = k * k * (3f - 2f * k);
                RectTransform c = (RectTransform)earnCoins[i].transform;
                // curve: up and over, then down into the slot
                Vector3 mid = Vector3.Lerp(rest[i], slot, 0.5f) + earnPop.TransformVector(new Vector3(0f, 120f, 0f));
                Vector3 a = Vector3.Lerp(rest[i], mid, e), b = Vector3.Lerp(mid, slot, e);
                c.position = Vector3.Lerp(a, b, e);
                c.localScale = Vector3.one * Mathf.Lerp(1f, slotScale, e);
                c.localRotation = Quaternion.Euler(0f, 0f, -200f * e);
                if (k >= 1f)
                {
                    landed[i] = true;
                    landedCount++;
                    c.gameObject.SetActive(false);
                    PlayCoinDrop();
                    shown = Mathf.Lerp(from, target, landedCount / (float)n);
                    WriteLabel();
                }
            }
            earnText.alpha = 1f - Mathf.Clamp01(t / (flyEnd * 0.6f));
            yield return null;
        }

        earning = null;
        HideEarn();
    }

    static float BackOut(float k)
    {
        const float s = 1.9f;
        k -= 1f;
        return k * k * ((s + 1f) * k + s) + 1f;
    }
}
