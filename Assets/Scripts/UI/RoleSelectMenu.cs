using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// "Choose your role" panel in the Main Menu (prefab Assets/Prefabs/UI/Menu/RolePicker.prefab, placed
/// inside MainMenuCanvas and hidden). RickshawSkinShop.PlaySelectedProfile calls RoleSelectMenu.Open.
///
/// The UI itself is made of normal GameObjects you can edit in the Inspector; this script only holds
/// references to them, fills in the texts and handles the buttons. Picking a role saves it in the
/// active profile (Roles.SetCurrent) and loads the city. Esc or BACK closes the panel.
/// </summary>
public class RoleSelectMenu : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] TMP_Text subtitleText;
    [Tooltip("Optional: gets only the profile name in capitals (newspaper hiring stamp).")]
    [SerializeField] TMP_Text profileNameText;
    [SerializeField] TMP_Text driverRankText;
    [SerializeField] TMP_Text chefRankText;

    [Header("Last-played highlight (gold outline behind each card)")]
    [SerializeField] GameObject driverHighlight;
    [SerializeField] GameObject chefHighlight;

    [Header("Buttons")]
    [SerializeField] Button driverPlayButton;
    [SerializeField] Button chefPlayButton;
    [SerializeField] Button backButton;

    [SerializeField] Color lastPlayedColor = new Color(1f, 0.78f, 0.2f, 1f);
    [SerializeField] Color rankColor = new Color(1f, 1f, 1f, 0.7f);

    string gameplayScene = "PocketVille_MainCity";
    bool wired;

    /// <summary>Shows the role picker. If it is missing from the scene, loads the city as before.</summary>
    public static void Open(string gameplaySceneName)
    {
        RoleSelectMenu menu = FindFirstObjectByType<RoleSelectMenu>(FindObjectsInactive.Include);
        if (menu == null)
        {
            Debug.LogWarning("RoleSelectMenu: no RolePicker in this scene, starting the city directly.");
            SceneManager.LoadScene(gameplaySceneName);
            return;
        }
        menu.Show(gameplaySceneName);
    }

    public void Show(string gameplaySceneName)
    {
        gameplayScene = gameplaySceneName;
        WireButtons();
        Refresh();
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    void WireButtons()
    {
        if (wired) return;
        wired = true;
        if (driverPlayButton != null) driverPlayButton.onClick.AddListener(() => Pick(Roles.Driver));
        if (chefPlayButton != null) chefPlayButton.onClick.AddListener(() => Pick(Roles.KosharyChef));
        if (backButton != null) backButton.onClick.AddListener(Close);
    }

    void Refresh()
    {
        PlayerProfileData profile = ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null;
        string current = Roles.Current;

        if (profileNameText != null)
            profileNameText.text = profile != null ? profile.profileName.ToUpperInvariant() : "";

        if (subtitleText != null)
            subtitleText.text = profile != null
                ? "Playing as " + profile.profileName + "  -  coins are shared by all roles"
                : "No profile selected";

        SetCard(driverRankText, driverHighlight, profile, Roles.Driver, current == Roles.Driver);
        SetCard(chefRankText, chefHighlight, profile, Roles.KosharyChef, current == Roles.KosharyChef);
    }

    void SetCard(TMP_Text rankText, GameObject highlight, PlayerProfileData profile, string role, bool lastPlayed)
    {
        if (highlight != null) highlight.SetActive(lastPlayed);
        if (rankText == null) return;

        string text = profile != null ? "Rank " + (Roles.Rank(profile, role) + 1) : "";
        if (lastPlayed) text += (text.Length > 0 ? "   |   " : "") + "Last played";
        rankText.text = text;
        rankText.color = lastPlayed ? lastPlayedColor : rankColor;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    void Pick(string role)
    {
        Roles.SetCurrent(role);
        SceneManager.LoadScene(gameplayScene);
    }
}
