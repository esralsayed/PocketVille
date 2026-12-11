using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Plays a hover and click sound for every UI Button, including ones created at runtime.
public class UISounds : MonoBehaviour
{
    public AudioClip clickClip;
    public AudioClip hoverClip;           // optional
    [Range(0f, 1f)] public float volume = 0.7f;

    public static UISounds Instance;
    AudioSource source;
    float nextScan;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;         // 2D: always heard, wherever the camera is
    }

    void Update()
    {
        // Every half second, hook up any new buttons (menus, shop, popups spawned later)
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 0.5f;

        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (b.GetComponent<UIButtonSound>() == null)
                b.gameObject.AddComponent<UIButtonSound>();
    }

    public void PlayClick() { if (clickClip != null) source.PlayOneShot(clickClip, volume); }
    public void PlayHover() { if (hoverClip != null) source.PlayOneShot(hoverClip, volume * 0.5f); }
}

/// Added automatically to each Button by UISounds.
public class UIButtonSound : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, ISelectHandler
{
    Button button;
    void Awake() { button = GetComponent<Button>(); }

    public void OnPointerClick(PointerEventData e)
    {
        if (button != null && button.interactable && UISounds.Instance != null) UISounds.Instance.PlayClick();
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (button != null && button.interactable && UISounds.Instance != null) UISounds.Instance.PlayHover();
    }

    public void OnSelect(BaseEventData e)
    {
        if (button != null && button.interactable && UISounds.Instance != null) UISounds.Instance.PlayHover();
    }
}