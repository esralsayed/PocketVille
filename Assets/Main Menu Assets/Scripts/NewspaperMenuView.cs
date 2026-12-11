using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// The newspaper main menu (prefab Assets/Main Menu Assets/Prefabs/Screens/NewspaperMainMenu.prefab).
///
/// All of the menu is made of normal GameObjects you can edit in the Inspector. This script only
/// holds references to the texts that change (name, wallet, ranks...) and has one public method per
/// button. The buttons call these methods through their OnClick lists in the Inspector.
/// Folding / unfolding the paper is done by the Animator (triggers Fold / Unfold), not here.
/// </summary>
public class NewspaperMenuView : MonoBehaviour
{
    [Header("Newspaper")]
    [SerializeField] TMP_Text dateText;
    [SerializeField] TMP_Text chefRankText;
    [SerializeField] TMP_Text driverRankText;

    [Header("Citizen ID card")]
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text walletText;
    [SerializeField] TMP_Text jobsText;
    [SerializeField] TMP_Text nationalNumberText;

    [Header("Other screens")]
    [SerializeField] SwitchProfileView switchProfilePopup;
    [SerializeField] ItemShopView itemShopView;
    [SerializeField] MusicShopView musicShopView;
    [Tooltip("The old shop host; still runs the music shop and the 3D tuk-tuk preview.")]
    [SerializeField] RickshawSkinShop itemShop;

    [SerializeField] string gameplayScene = "PocketVille_MainCity";

    /// <summary>True when the newspaper menu is in the open scene. The older shop scripts check this
    /// so they stop adding their own floating buttons and invisible click areas.</summary>
    public static bool InScene
    {
        get { return FindFirstObjectByType<NewspaperMenuView>() != null; }
    }

    ProfileManager Profiles { get { return ProfileManager.Instance; } }
    PlayerProfileData Active { get { return Profiles != null ? Profiles.ActiveProfile : null; } }

    void Start()
    {
        if (Profiles != null)
        {
            Profiles.OnProfilesChanged += OnProfilesChanged;
            Profiles.OnActiveProfileChanged += OnActiveProfileChanged;
        }
        OnProfilesChanged();

        // coming back from the in-game pause menu with "ITEM SHOP": open the shop right away
        if (RickshawSkins.OpenShopOnLoad)
        {
            RickshawSkins.OpenShopOnLoad = false;
            OpenItemShop();
        }
    }

    void OnDestroy()
    {
        if (Profiles != null)
        {
            Profiles.OnProfilesChanged -= OnProfilesChanged;
            Profiles.OnActiveProfileChanged -= OnActiveProfileChanged;
        }
    }

    void OnProfilesChanged()
    {
        // The paper greets the last player. If nobody is picked yet, pick the most recently played profile.
        if (Active == null && Profiles != null && Profiles.Profiles.Count > 0)
        {
            PlayerProfileData latest = Profiles.Profiles[0];
            foreach (PlayerProfileData p in Profiles.Profiles)
                if (string.CompareOrdinal(p.lastPlayedAt, latest.lastPlayedAt) > 0) latest = p;
            Profiles.SelectProfile(latest.profileId); // fires OnActiveProfileChanged -> Refresh
            return;
        }
        Refresh();
    }

    void OnActiveProfileChanged(PlayerProfileData profile)
    {
        Refresh();
    }

    /// <summary>Fills every changing text from the active profile.</summary>
    public void Refresh()
    {
        PlayerProfileData p = Active;
        string role = Roles.Current;

        if (dateText != null)
            dateText.text = DateTime.Now.ToString("dddd d MMMM yyyy", CultureInfo.InvariantCulture);

        if (p == null)
        {
            SetText(nameText, "no profile");
            SetText(walletText, "0 EGP");
            SetText(jobsText, "none yet");
            SetText(nationalNumberText, "");
            SetText(chefRankText, "make a profile in Switch");
            SetText(driverRankText, "make a profile in Switch");
            return;
        }

        int chefRank = Roles.Rank(p, Roles.KosharyChef) + 1;
        int driverRank = Roles.Rank(p, Roles.Driver) + 1;
        bool chefLast = role == Roles.KosharyChef && p.currentProfession == Roles.KosharyChef;
        bool driverLast = !chefLast && p.currentProfession == Roles.Driver;

        SetText(nameText, p.profileName);
        SetText(walletText, p.money + " EGP");
        SetText(jobsText, "Driver " + driverRank + " · Chef " + chefRank);
        SetText(nationalNumberText, NationalNumber(p));
        SetText(chefRankText, "Chef rank " + chefRank + (chefLast ? " · last played" : ""));
        SetText(driverRankText, "Driver rank " + driverRank + (driverLast ? " · last played" : ""));
    }

    // ---------- Buttons (hooked up in each button's OnClick list) ----------

    /// <summary>START A SHIFT: opens the role picker (Driver or Chef). With no profile yet, opens Switch first.</summary>
    public void StartShift()
    {
        if (Active == null)
        {
            OpenSwitchProfile();
            return;
        }
        RoleSelectMenu.Open(gameplayScene); // the picker saves the role and loads the city
    }

    public void OpenSwitchProfile()
    {
        if (switchProfilePopup != null) switchProfilePopup.Open();
    }

    public void OpenItemShop()
    {
        if (itemShopView != null) itemShopView.Open();
        else if (itemShop != null) itemShop.OpenShop();
    }

    public void OpenMusicShop()
    {
        if (musicShopView != null) { musicShopView.Open(); return; }
        TukTukMusicShop music = itemShop != null ? itemShop.GetComponent<TukTukMusicShop>() : null;
        if (music != null) music.OpenShop();
    }

    // ---------- helpers ----------

    static void SetText(TMP_Text t, string value)
    {
        if (t != null) t.text = value;
    }

    /// <summary>A made-up "national number" in Arabic digits: century + creation date, then 4 digits from the profile id.</summary>
    static string NationalNumber(PlayerProfileData p)
    {
        string date = "000000";
        DateTime created;
        if (DateTime.TryParse(p.createdAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out created))
            date = created.ToString("yyMMdd", CultureInfo.InvariantCulture);

        int hash = 0;
        foreach (char c in p.profileId ?? "") hash = (hash * 31 + c) % 10000;

        return ToArabicDigits("3" + date + " " + hash.ToString("0000"));
    }

    static string ToArabicDigits(string s)
    {
        StringBuilder sb = new StringBuilder(s.Length);
        foreach (char c in s)
            sb.Append(c >= '0' && c <= '9' ? (char)('٠' + (c - '0')) : c);
        return sb.ToString();
    }
}
