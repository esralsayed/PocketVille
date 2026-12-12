using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The newspaper "TUK-TUK HIT LIST" music shop (prefab Assets/Main Menu Assets/Prefabs/Screens/MusicShop.prefab).
///
/// The page is made of normal GameObjects. Songs are found automatically (every clip in
/// Resources/Audio/TukTukMusic), so this script makes one copy of the TrackRow prefab per song;
/// edit the TrackRow prefab to change how a row looks. Prices and buying are shared with the old
/// store through TukTukMusicCatalog. TMP can't join Arabic letters, so type an English title and
/// artist per song in "Track Names"; without one, the English part of the file name is used.
/// </summary>
public class MusicShopView : MonoBehaviour
{
    [System.Serializable]
    public class TrackName
    {
        public AudioClip clip;
        public string title;
        public string artist;
    }

    [Header("Songs")]
    [SerializeField] TrackName[] trackNames;
    [SerializeField] TrackRowView rowPrefab;
    [SerializeField] RectTransform listContent;
    [SerializeField] GameObject emptyNote;
    [Tooltip("Optional box kept under the last song (\"more hits on the way\").")]
    [SerializeField] GameObject footerNote;

    [Header("Texts")]
    [SerializeField] TMP_Text walletText;
    [SerializeField] TMP_Text messageText;

    [Header("10-second preview")]
    [SerializeField] AudioSource previewSource;
    [SerializeField] float previewSeconds = 10f;
    [SerializeField] Sprite playIcon;
    [SerializeField] Sprite stopIcon;

    readonly List<TrackRowView> rows = new List<TrackRowView>();
    AudioClip[] clips = new AudioClip[0];
    AudioClip previewing;
    float previewEnds;

    PlayerProfileData Profile
    {
        get { return ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null; }
    }

    // ---------- Buttons ----------

    /// <summary>MUSIC SHOP.</summary>
    public void Open()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        SetMessage(Profile == null ? "Make a profile in Switch first." : "");
        BuildRows();
        Refresh();
    }

    /// <summary>BACK.</summary>
    public void Close()
    {
        StopPreview();
        gameObject.SetActive(false);
    }

    // ---------- rows ----------

    void BuildRows()
    {
        foreach (TrackRowView r in rows) if (r != null) Destroy(r.gameObject);
        rows.Clear();

        clips = TukTukMusicCatalog.LoadClips();
        if (emptyNote != null) emptyNote.SetActive(clips.Length == 0);
        if (rowPrefab == null || listContent == null) return;

        for (int i = 0; i < clips.Length; i++)
        {
            AudioClip clip = clips[i];
            TrackRowView row = Instantiate(rowPrefab, listContent);
            row.name = "Track_" + (i + 1);
            string title, artist;
            NameOf(clip, i, out title, out artist);
            if (row.chartNumber != null) row.chartNumber.text = "#" + (i + 1);
            if (row.titleText != null) row.titleText.text = title;
            if (row.artistText != null) row.artistText.text = artist;
            if (row.listenButton != null) row.listenButton.onClick.AddListener(() => TogglePreview(clip));
            if (row.buyButton != null) row.buyButton.onClick.AddListener(() => Buy(clip));
            rows.Add(row);
        }

        if (footerNote != null)
        {
            footerNote.SetActive(clips.Length > 0);
            footerNote.transform.SetAsLastSibling();
        }
    }

    void Refresh()
    {
        PlayerProfileData p = Profile;
        if (walletText != null) walletText.text = p == null ? "0 EGP" : p.money.ToString("N0") + " EGP";

        for (int i = 0; i < rows.Count && i < clips.Length; i++)
        {
            TrackRowView row = rows[i];
            bool owned = TukTukMusicCatalog.Owns(p, clips[i].name);
            if (row.inQueueStamp != null) row.inQueueStamp.SetActive(owned);
            if (row.buyButton != null)
            {
                row.buyButton.gameObject.SetActive(!owned);
                row.buyButton.interactable = p != null;
            }
            if (row.buyLabel != null) row.buyLabel.text = "BUY  " + TukTukMusicCatalog.TrackPrice + " EGP";
            if (row.listenIcon != null) row.listenIcon.sprite = clips[i] == previewing ? stopIcon : playIcon;
        }
    }

    void Buy(AudioClip clip)
    {
        TukTukMusicCatalog.BuyResult result = TukTukMusicCatalog.BuyTrack(Profile, clip.name);
        if (result == TukTukMusicCatalog.BuyResult.NotEnoughCoins)
            SetMessage("Not enough coins. You need " + TukTukMusicCatalog.TrackPrice + " EGP, earn more on a shift!");
        else if (result == TukTukMusicCatalog.BuyResult.Bought)
            SetMessage("Added to your driving queue. Turn it up!");
        Refresh();

        NewspaperMenuView menu = FindFirstObjectByType<NewspaperMenuView>();
        if (menu != null) menu.Refresh(); // the wallet on the ID card
    }

    // ---------- preview ----------

    void TogglePreview(AudioClip clip)
    {
        if (previewing == clip) { StopPreview(); return; }
        if (previewSource == null || clip == null) return;
        previewing = clip;
        previewSource.clip = clip;
        previewSource.time = Mathf.Min(30f, clip.length * 0.3f);
        previewSource.Play();
        previewEnds = Time.unscaledTime + previewSeconds;
        Refresh();
    }

    void StopPreview()
    {
        if (previewSource != null) previewSource.Stop();
        previewing = null;
        Refresh();
    }

    void Update()
    {
        if (previewing != null && Time.unscaledTime >= previewEnds) StopPreview();
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    // ---------- helpers ----------

    void NameOf(AudioClip clip, int index, out string title, out string artist)
    {
        if (trackNames != null)
            foreach (TrackName n in trackNames)
                if (n != null && n.clip == clip && !string.IsNullOrEmpty(n.title))
                {
                    title = n.title;
                    artist = n.artist ?? "";
                    return;
                }

        // fallback: the English part of the file name ("Wegz - El Hazz (Official Audio) ..." -> "El Hazz", "Wegz")
        StringBuilder sb = new StringBuilder();
        foreach (char c in TukTukMusicCatalog.DisplayName(clip))
            if (c < 0x0590) sb.Append(c);
        string latin = sb.ToString();
        int paren = latin.IndexOf('(');
        if (paren > 0) latin = latin.Substring(0, paren);
        latin = latin.Trim(' ', '-');
        int dash = latin.IndexOf(" - ");
        if (dash > 0) { artist = latin.Substring(0, dash).Trim(); title = latin.Substring(dash + 3).Trim(); }
        else { artist = ""; title = latin; }
        if (string.IsNullOrEmpty(title)) title = "Track " + (index + 1);
    }

    void SetMessage(string message)
    {
        if (messageText != null) messageText.text = message;
    }
}
