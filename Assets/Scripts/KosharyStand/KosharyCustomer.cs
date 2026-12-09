using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Sits on the KosharyCustomer prefab (Assets/Prefabs/Koshary/KosharyCustomer.prefab).
/// The prefab has a click collider and a small mood bubble (a world-space canvas built in the
/// editor). KosharyStandSystem spawns it, and Setup() puts a Hodaart character model inside
/// 'modelHolder'. This script only walks the customer around (into the line, forward in the line,
/// away) and shows their mood and patience bar; the stand
/// system decides what the order is and whether it was served right.
/// </summary>
public class KosharyCustomer : MonoBehaviour
{
    [Tooltip("Empty child the character model is placed in.")]
    [SerializeField] Transform modelHolder;
    [Tooltip("The bubble above the head (hidden until the customer reacts).")]
    [SerializeField] GameObject moodBubble;
    [SerializeField] TMP_Text moodLabel;
    [Tooltip("Small world-space bar beside the head that shows how much patience is left (hidden in the tutorial).")]
    [SerializeField] GameObject patienceBar;
    [Tooltip("The coloured part of the patience bar; its width follows the patience left.")]
    [SerializeField] UnityEngine.UI.Image patienceFill;
    [SerializeField] float walkSpeed = 1.2f;

    // Walking.anim covers about 1.47 m/s at animator speed 1 (same value as StreetCrowd).
    const float ClipMetersPerSecond = 1.47f;
    static readonly int WalkingHash = Animator.StringToHash("Walking");
    static readonly int HappyWalkHash = Animator.StringToHash("Happy Walk");
    static readonly int GreetingHash = Animator.StringToHash("Greeting");

    Animator animator;
    Camera faceCamera;
    Coroutine walking;   // the walk in progress (stopped when the customer is sent somewhere else)
    bool hurried;        // 'Hurry up!' already shown
    float hideMoodAt;    // the 'Hurry up!' bubble hides itself at this time (0 = stays)
    Transform head;      // the model's head bone; the patience bar floats just above it

    /// <summary>True once the customer is standing at their spot in line (the front spot = can be served).</summary>
    public bool Arrived { get; private set; }

    public void Setup(GameObject modelPrefab)
    {
        if (moodBubble != null)
            moodBubble.SetActive(false);
        if (patienceBar != null)
            patienceBar.SetActive(false);
        if (modelPrefab == null)
            return;

        Transform holder = modelHolder != null ? modelHolder : transform;
        GameObject model = Instantiate(modelPrefab, holder, false);
        model.name = "Model";

        // the model's own colliders would block the click collider on this prefab
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
            c.enabled = false;

        animator = model.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.speed = Mathf.Clamp(walkSpeed / ClipMetersPerSecond, 0.6f, 1.4f);
            if (animator.isHuman)
                head = animator.GetBoneTransform(HumanBodyBones.Head);
        }
    }

    /// <summary>Walks to the counter spot, turns to face the stand, and says hello.</summary>
    public void WalkToCounter(Transform spot)
    {
        WalkToSpot(spot, true);
    }

    /// <summary>
    /// Walks to a spot in the line (also used to step forward when someone in front leaves).
    /// 'greet' waves hello on arrival; the stand system uses it for the front spot.
    /// </summary>
    public void WalkToSpot(Transform spot, bool greet)
    {
        if (walking != null)
            StopCoroutine(walking);
        Arrived = false;
        walking = StartCoroutine(WalkToSpotRoutine(spot, greet));
    }

    IEnumerator WalkToSpotRoutine(Transform spot, bool greet)
    {
        yield return WalkTo(spot.position, WalkingHash);
        transform.rotation = spot.rotation;
        if (greet && animator != null)
            animator.SetTrigger(GreetingHash);
        Arrived = true;
        walking = null;
    }

    /// <summary>
    /// Shows the patience left (1 = full, 0 = gone): green, then yellow, then red.
    /// Below a quarter the customer says 'Hurry up!' once.
    /// </summary>
    public void SetPatience(float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        if (patienceBar != null && !patienceBar.activeSelf)
            patienceBar.SetActive(true);
        if (patienceFill != null)
        {
            patienceFill.rectTransform.anchorMax = new Vector2(fraction, 1f);
            patienceFill.color = fraction > 0.5f ? new Color(0.25f, 0.8f, 0.3f)
                : fraction > 0.25f ? new Color(1f, 0.8f, 0.15f)
                : new Color(0.9f, 0.2f, 0.15f);
        }
        if (fraction <= 0.25f && !hurried)
        {
            hurried = true;
            ShowMood("Hurry up!", new Color(0.85f, 0.35f, 0.05f));
            hideMoodAt = Time.time + 2f; // short, so it does not cover the people behind
        }
    }

    /// <summary>Shows the mood bubble, then walks to 'exit' and removes itself.</summary>
    public void Leave(Vector3 exit, bool happy, string mood, Color moodColor)
    {
        Arrived = false;
        hideMoodAt = 0f;
        if (walking != null)
        {
            StopCoroutine(walking);
            walking = null;
            if (animator != null) animator.SetBool(WalkingHash, false);
        }
        if (patienceBar != null)
            patienceBar.SetActive(false);
        if (moodBubble != null && string.IsNullOrEmpty(mood))
            moodBubble.SetActive(false); // no stale 'Hurry up!' while walking away
        ShowMood(mood, moodColor);
        StartCoroutine(LeaveRoutine(exit, happy));
    }

    IEnumerator LeaveRoutine(Vector3 exit, bool happy)
    {
        yield return new WaitForSeconds(1.2f); // let the player read the bubble first
        yield return WalkTo(exit, happy ? HappyWalkHash : WalkingHash);
        Destroy(gameObject);
    }

    IEnumerator WalkTo(Vector3 target, int walkParam)
    {
        if (animator != null)
            animator.SetBool(walkParam, true);

        while (true)
        {
            Vector3 flat = target - transform.position;
            flat.y = 0f;
            float distance = flat.magnitude;
            if (distance < 0.05f)
                break;

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat),
                1f - Mathf.Exp(-8f * Time.deltaTime));
            float step = Mathf.Min(walkSpeed * Time.deltaTime, distance);
            Vector3 position = transform.position + flat / distance * step;
            position.y = Mathf.MoveTowards(position.y, target.y, walkSpeed * Time.deltaTime);
            transform.position = position;
            yield return null;
        }

        transform.position = target;
        if (animator != null)
            animator.SetBool(walkParam, false);
    }

    void ShowMood(string text, Color color)
    {
        if (moodBubble == null || string.IsNullOrEmpty(text))
            return;
        moodBubble.SetActive(true);
        if (moodLabel != null)
        {
            moodLabel.text = text;
            moodLabel.color = color;
        }
    }

    void LateUpdate()
    {
        // keep the bubble and the patience bar turned toward the player's camera so they are readable
        if (faceCamera == null)
            faceCamera = Camera.main;
        if (faceCamera == null)
            return;
        if (hideMoodAt > 0f && Time.time > hideMoodAt)
        {
            hideMoodAt = 0f;
            if (moodBubble != null) moodBubble.SetActive(false);
        }
        if (moodBubble != null && moodBubble.activeSelf)
            moodBubble.transform.rotation = faceCamera.transform.rotation;
        if (patienceBar != null && patienceBar.activeSelf)
        {
            // centred just above the head, whichever way the customer is facing
            patienceBar.transform.position = head != null
                ? head.position + Vector3.up * 0.3f
                : transform.position + Vector3.up * 1.8f;
            patienceBar.transform.rotation = faceCamera.transform.rotation;
        }
    }
}
