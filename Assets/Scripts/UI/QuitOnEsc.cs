using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Esc closes the whole game, on every screen (esra's rule). Pausing is only through the MENU button.
/// Made once at start-up and kept across scene loads, so no scene or prefab has to carry it.
/// A running shift is handled by the role systems in OnApplicationQuit (money goes back to the shift start,
/// the same as LEAVE SHIFT), which also runs when the window is closed.
/// In the editor Esc stops Play mode instead.
/// </summary>
public class QuitOnEsc : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (FindAnyObjectByType<QuitOnEsc>() != null) return;
        GameObject go = new GameObject("QuitOnEsc");
        DontDestroyOnLoad(go);
        go.AddComponent<QuitOnEsc>();
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            Quit();
    }

    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
