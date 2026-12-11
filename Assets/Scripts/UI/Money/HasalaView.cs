using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The tin 7asala money box (MoneyHasala prefab). Holds references only, plus small helpers:
/// the owning system writes the amount and asks for the two animations
/// (CoinDrop when money comes in, Rattle when a fine takes money out).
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

    public Color amountColor = new Color32(0x1E, 0x1B, 0x18, 0xFF);
    public Color warningColor = new Color32(0xC6, 0x28, 0x28, 0xFF);

    static readonly int DropHash = Animator.StringToHash("CoinDrop");
    static readonly int RattleHash = Animator.StringToHash("Rattle");

    public void SetAmount(int money, bool warning)
    {
        if (amountText == null) return;
        amountText.text = money.ToString("N0");
        amountText.color = warning ? warningColor : amountColor;
    }

    public void PlayCoinDrop()
    {
        if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger(DropHash);
    }

    public void PlayRattle()
    {
        if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger(RattleHash);
    }
}
