using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Today's fares" contract picker (Assets/Prefabs/UI/Ride/ContractBoard.prefab), laid over the live city.
/// Holds references only; RickshawRideSystem fills the tickets and hooks up the buttons.
/// Show() plays the pop-in clip (ContractBoard.controller), HideAnimated() fades the board away.
/// </summary>
public class ContractBoardView : MonoBehaviour
{
    public CanvasGroup group;
    public Animator animator;
    public TMP_Text rankText;
    [Tooltip("Standard, Precision, Night: the same order as RickshawLevels.GenerateOffers.")]
    public ContractTicketView[] tickets = new ContractTicketView[3];
    public Button continueButton;
    [Tooltip("Driver only: close the board and drive around with no shift. The chef hides it.")]
    public Button freeDriveButton;
    [Tooltip("Name of the picked contract, next to CONTINUE.")]
    public TMP_Text selectedName;

    const float FadeSeconds = 0.35f;

    public void Show()
    {
        StopAllCoroutines();
        gameObject.SetActive(true);
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
        if (animator != null)
        {
            animator.Rebind();
            animator.Play(0, 0, 0f);
        }
    }

    /// <summary>index = picked ticket, or -1 for none.</summary>
    public void Select(int index)
    {
        for (int i = 0; i < tickets.Length; i++)
        {
            if (tickets[i] == null) continue;
            if (index < 0) tickets[i].ResetLook();
            else tickets[i].SetSelected(i == index);
        }
    }

    /// <summary>Fades the tickets and the dim away, then switches the board off.</summary>
    public void HideAnimated()
    {
        if (!gameObject.activeInHierarchy) return;
        group.interactable = false;
        group.blocksRaycasts = false;
        StopAllCoroutines();
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        float start = group.alpha;
        for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(start, 0f, t / FadeSeconds);
            yield return null;
        }
        group.alpha = 0f;
        gameObject.SetActive(false);
    }
}
