using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One fare ticket on the ContractBoard (Assets/Prefabs/UI/Ride/Parts/ContractTicket.prefab).
/// Holds references only; RickshawRideSystem fills in the texts. The coloured band, type name, tag and
/// Arabic nickname are set per ticket in the ContractBoard prefab (they never change).
/// The only behaviour here is the small select tween: the picked ticket straightens and grows, the others shrink.
/// </summary>
public class ContractTicketView : MonoBehaviour
{
    public Button button;
    public TMP_Text title;
    public TMP_Text customers;
    public TMP_Text clock;
    public TMP_Text rating;
    public TMP_Text rules;
    public TMP_Text pays;
    [Tooltip("Red round MY JOB stamp, shown on the selected ticket.")]
    public GameObject myJobStamp;

    const float SelectedScale = 1.14f;
    const float OtherScale = 0.94f;

    float restTilt;            // the tilt this ticket has in the prefab layout
    float targetScale = 1f;
    float targetTilt;

    void Awake()
    {
        restTilt = Mathf.DeltaAngle(0f, transform.localEulerAngles.z);
        targetTilt = restTilt;
        if (myJobStamp != null) myJobStamp.SetActive(false);
    }

    /// <summary>No ticket picked yet: every ticket goes back to its normal size and tilt.</summary>
    public void ResetLook()
    {
        targetScale = 1f;
        targetTilt = restTilt;
        if (myJobStamp != null) myJobStamp.SetActive(false);
    }

    /// <summary>A ticket was picked: this one grows and straightens if it is the picked one, else it shrinks.</summary>
    public void SetSelected(bool selected)
    {
        targetScale = selected ? SelectedScale : OtherScale;
        targetTilt = selected ? 0f : restTilt;
        if (myJobStamp != null) myJobStamp.SetActive(selected);
        if (selected) transform.SetAsLastSibling(); // drawn on top of the other two
    }

    // unscaled time: the board can be shown while the game is paused
    void Update()
    {
        float t = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
        float scale = Mathf.Lerp(transform.localScale.x, targetScale, t);
        transform.localScale = new Vector3(scale, scale, 1f);
        float tilt = Mathf.LerpAngle(transform.localEulerAngles.z, targetTilt, t);
        transform.localEulerAngles = new Vector3(0f, 0f, tilt);
    }
}
