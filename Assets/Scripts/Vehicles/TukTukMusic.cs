using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Catalog shared by the Main Menu store and the in-vehicle player.</summary>
public static class TukTukMusicCatalog
{
    public const string ResourcesPath = "Audio/TukTukMusic";
    public const int TrackPrice = 75;

    public static AudioClip[] LoadClips()
    {
        AudioClip[] clips = Resources.LoadAll<AudioClip>(ResourcesPath);
        Array.Sort(clips, (a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        return clips;
    }

    public static string DisplayName(AudioClip clip)
    {
        return clip == null ? "Unknown track" : clip.name.Replace('_', ' ').Trim();
    }

    // ---- shared store rules (used by the old store AND the newspaper MusicShopView) ----
    public enum BuyResult { NoProfile, AlreadyOwned, NotEnoughCoins, Bought }

    public static bool Owns(PlayerProfileData profile, string id)
    {
        return profile != null && profile.ownedTukTukMusic != null && profile.ownedTukTukMusic.Contains(id);
    }

    /// <summary>Pays TrackPrice, adds the track to the driving queue and saves the profile.</summary>
    public static BuyResult BuyTrack(PlayerProfileData profile, string trackId)
    {
        if (profile == null) return BuyResult.NoProfile;
        if (profile.ownedTukTukMusic == null) profile.ownedTukTukMusic = new List<string>();
        if (profile.ownedTukTukMusic.Contains(trackId)) return BuyResult.AlreadyOwned;
        if (profile.money < TrackPrice) return BuyResult.NotEnoughCoins;
        profile.money -= TrackPrice;
        profile.ownedTukTukMusic.Add(trackId);
        if (string.IsNullOrEmpty(profile.selectedTukTukMusic)) profile.selectedTukTukMusic = trackId;
        if (ProfileManager.Instance != null) ProfileManager.Instance.SaveActiveProfile();
        return BuyResult.Bought;
    }

    public static AudioClip Find(AudioClip[] clips, string id)
    {
        if (clips == null || string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < clips.Length; i++)
            if (string.Equals(clips[i].name, id, StringComparison.OrdinalIgnoreCase)) return clips[i];
        return null;
    }
}

/// <summary>
/// Runtime-built Main Menu store. MP3 files become products automatically, so
/// adding music never requires editing a catalog or assigning Inspector fields.
/// </summary>
public class TukTukMusicShop : MonoBehaviour
{
    Font font;
    GameObject openButton;
    GameObject shopRoot;
    RectTransform listContent;
    Text balanceText;
    Text messageText;
    AudioClip[] clips = new AudioClip[0];

    PlayerProfileData Profile
    {
        get { return ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null; }
    }

    void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildUi();
        shopRoot.SetActive(false);
        if (NewspaperMenuView.InScene) openButton.SetActive(false); // the newspaper menu has its own MUSIC SHOP button
    }

    void BuildUi()
    {
        GameObject canvasObject = new GameObject("TukTukMusicShopCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1600;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Button opener = MakeButton(canvasObject.transform, "OpenMusicShop", "MUSIC SHOP", new Color(0.35f, 0.72f, 0.92f, 1f));
        RectTransform openRect = opener.GetComponent<RectTransform>();
        openRect.anchorMin = openRect.anchorMax = openRect.pivot = new Vector2(1f, 1f);
        openRect.anchoredPosition = new Vector2(-30f, -126f);
        openRect.sizeDelta = new Vector2(300f, 82f);
        opener.onClick.AddListener(OpenShop);
        openButton = opener.gameObject;

        RectTransform root = MakeRect(canvasObject.transform, "MusicShopRoot");
        Stretch(root);
        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0.035f, 0.055f, 0.09f, 0.98f);
        shopRoot = root.gameObject;

        Text title = MakeText(root, "TUK-TUK MUSIC SHOP", 52, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(-460f, -82f), new Vector2(900f, 90f));

        balanceText = MakeText(root, "", 34, FontStyle.Bold, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.3f, 1f));
        SetRect(balanceText.rectTransform, new Vector2(0.5f, 1f), new Vector2(530f, -82f), new Vector2(360f, 70f));

        Button close = MakeButton(root, "Close", "CLOSE", new Color(0.65f, 0.22f, 0.22f, 1f));
        SetRect(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-55f, -55f), new Vector2(190f, 68f));
        close.onClick.AddListener(CloseShop);

        Text subtitle = MakeText(root, "Buy songs with coins. New purchases are added to the end of your driving queue.", 27, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.75f, 0.82f, 0.9f, 1f));
        SetRect(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(-540f, -155f), new Vector2(1160f, 52f));

        RectTransform viewport = MakeRect(root, "TrackViewport");
        SetRect(viewport, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1420f, 670f));
        Image viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(0.08f, 0.11f, 0.17f, 1f);
        viewport.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;

        listContent = MakeRect(viewport, "Tracks");
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = new Vector2(1f, 1f);
        listContent.pivot = new Vector2(0.5f, 1f);
        listContent.anchoredPosition = Vector2.zero;
        listContent.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 18, 18);
        layout.spacing = 12f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = listContent.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = listContent;
        scroll.viewport = viewport;

        messageText = MakeText(root, "", 27, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.72f, 0.35f, 1f));
        SetRect(messageText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(1400f, 60f));
    }

    public void OpenShop()
    {
        RickshawSkinShop skinShop = GetComponent<RickshawSkinShop>();
        if (skinShop != null) skinShop.CloseShop();
        shopRoot.SetActive(true);
        openButton.SetActive(false);
        messageText.text = Profile == null ? "Select a profile before buying music." : "";
        Refresh();
    }

    public void CloseShop()
    {
        shopRoot.SetActive(false);
        openButton.SetActive(!NewspaperMenuView.InScene);
    }

    void Refresh()
    {
        clips = TukTukMusicCatalog.LoadClips();
        PlayerProfileData profile = Profile;
        balanceText.text = profile == null ? "NO PROFILE" : "$ " + profile.money.ToString("N0");

        for (int i = listContent.childCount - 1; i >= 0; i--)
            Destroy(listContent.GetChild(i).gameObject);

        if (clips.Length == 0)
        {
            Text empty = MakeText(listContent,
                "No songs found. Add .mp3 files to:\nAssets/Resources/Audio/TukTukMusic/",
                32, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.75f, 0.82f, 0.9f, 1f));
            empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 170f;
            return;
        }

        for (int i = 0; i < clips.Length; i++)
            BuildTrackRow(clips[i], profile);
    }

    void BuildTrackRow(AudioClip clip, PlayerProfileData profile)
    {
        RectTransform row = MakeRect(listContent, "Track_" + clip.name);
        Image background = row.gameObject.AddComponent<Image>();
        background.color = new Color(0.13f, 0.17f, 0.24f, 1f);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 92f;
        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(24, 18, 12, 12);
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = false;

        Text name = MakeText(row, TukTukMusicCatalog.DisplayName(clip), 31, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
        name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        bool owned = Owns(profile, clip.name);
        Text status = MakeText(row, owned ? "IN QUEUE" : "$ " + TukTukMusicCatalog.TrackPrice, 25, FontStyle.Bold, TextAnchor.MiddleCenter,
            owned ? new Color(0.45f, 1f, 0.58f, 1f) : new Color(1f, 0.84f, 0.3f, 1f));
        status.gameObject.AddComponent<LayoutElement>().preferredWidth = 180f;

        Button buy = MakeButton(row, "Buy_" + clip.name, owned ? "OWNED" : "BUY", owned ? new Color(0.25f, 0.38f, 0.3f, 1f) : new Color(0.2f, 0.65f, 0.35f, 1f));
        LayoutElement buttonLayout = buy.gameObject.AddComponent<LayoutElement>();
        buttonLayout.preferredWidth = 210f;
        buttonLayout.preferredHeight = 64f;
        buy.interactable = profile != null && !owned;
        string trackId = clip.name;
        buy.onClick.AddListener(() => Buy(trackId));
    }

    bool Owns(PlayerProfileData profile, string id)
    {
        return TukTukMusicCatalog.Owns(profile, id);
    }

    void Buy(string trackId)
    {
        TukTukMusicCatalog.BuyResult result = TukTukMusicCatalog.BuyTrack(Profile, trackId);
        if (result == TukTukMusicCatalog.BuyResult.NotEnoughCoins)
        {
            messageText.text = "Not enough coins. Complete more rides to buy this song.";
            return;
        }
        if (result != TukTukMusicCatalog.BuyResult.Bought) return;

        ProfileSelectionUI slots = FindFirstObjectByType<ProfileSelectionUI>(FindObjectsInactive.Include);
        if (slots != null) slots.RefreshUI();
        messageText.text = "Added to your driving queue.";
        Refresh();
    }

    Button MakeButton(Transform parent, string objectName, string label, Color color)
    {
        RectTransform rect = MakeRect(parent, objectName);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Text text = MakeText(rect, label, 27, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        Stretch(text.rectTransform);
        return button;
    }

    Text MakeText(Transform parent, string value, int size, FontStyle style, TextAnchor alignment, Color color)
    {
        RectTransform rect = MakeRect(parent, "Label");
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    static RectTransform MakeRect(Transform parent, string objectName)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void SetRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}

/// <summary>Music player and compact dashboard shown only while the player is driving.</summary>
public class TukTukMusicPlayer : MonoBehaviour
{
    AudioSource source;
    AudioClip[] catalog = new AudioClip[0];
    readonly List<AudioClip> queue = new List<AudioClip>();
    GameObject panel;
    Text trackText;
    Text playText;
    Button previousButton;
    Button playButton;
    Button nextButton;
    bool riding;
    bool pausedByGame;
    bool expectingPlayback;
    int index;

    PlayerProfileData Profile
    {
        get { return ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null; }
    }

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = 0.65f;
        BuildUi();
        panel.SetActive(false);
    }

    public void SetRiding(bool value)
    {
        riding = value;
        RefreshQueue();
        panel.SetActive(riding);

        if (!riding)
        {
            if (source.isPlaying) source.Pause();
            expectingPlayback = false;
            return;
        }

        PlayerProfileData profile = Profile;
        if (queue.Count > 0 && (profile == null || !profile.tukTukMusicMuted))
            PlayCurrent(false);
        RefreshUi();
    }

    void Update()
    {
        if (!riding) return;

        if (Time.timeScale <= 0f)
        {
            if (source.isPlaying)
            {
                source.Pause();
                pausedByGame = true;
            }
            return;
        }
        if (pausedByGame)
        {
            pausedByGame = false;
            if (Profile == null || !Profile.tukTukMusicMuted) PlayCurrent(false);
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.jKey.wasPressedThisFrame) Previous();
            if (keyboard.kKey.wasPressedThisFrame) TogglePlayback();
            if (keyboard.lKey.wasPressedThisFrame) Next();
        }

        if (expectingPlayback && source.clip != null && !source.isPlaying)
            Next();
    }

    void RefreshQueue()
    {
        catalog = TukTukMusicCatalog.LoadClips();
        queue.Clear();
        PlayerProfileData profile = Profile;
        if (profile != null && profile.ownedTukTukMusic != null)
        {
            for (int i = 0; i < profile.ownedTukTukMusic.Count; i++)
            {
                AudioClip clip = TukTukMusicCatalog.Find(catalog, profile.ownedTukTukMusic[i]);
                if (clip != null) queue.Add(clip);
            }
        }

        index = 0;
        if (profile != null && !string.IsNullOrEmpty(profile.selectedTukTukMusic))
        {
            for (int i = 0; i < queue.Count; i++)
                if (queue[i].name == profile.selectedTukTukMusic) { index = i; break; }
        }
    }

    public void TogglePlayback()
    {
        PlayerProfileData profile = Profile;
        if (profile == null || queue.Count == 0) return;
        profile.tukTukMusicMuted = !profile.tukTukMusicMuted;
        ProfileManager.Instance.SaveActiveProfile();
        if (profile.tukTukMusicMuted)
        {
            source.Pause();
            expectingPlayback = false;
        }
        else
        {
            PlayCurrent(false);
        }
        RefreshUi();
    }

    public void Next()
    {
        if (queue.Count == 0) return;
        index = (index + 1) % queue.Count;
        SelectCurrent();
        if (Profile == null || !Profile.tukTukMusicMuted) PlayCurrent(true);
        RefreshUi();
    }

    public void Previous()
    {
        if (queue.Count == 0) return;
        index = (index - 1 + queue.Count) % queue.Count;
        SelectCurrent();
        if (Profile == null || !Profile.tukTukMusicMuted) PlayCurrent(true);
        RefreshUi();
    }

    void SelectCurrent()
    {
        PlayerProfileData profile = Profile;
        if (profile == null || queue.Count == 0) return;
        profile.selectedTukTukMusic = queue[index].name;
        ProfileManager.Instance.SaveActiveProfile();
    }

    void PlayCurrent(bool restart)
    {
        if (!riding || queue.Count == 0) return;
        AudioClip wanted = queue[Mathf.Clamp(index, 0, queue.Count - 1)];
        if (source.clip != wanted)
        {
            source.clip = wanted;
            restart = true;
        }
        if (restart) source.time = 0f;
        source.Play();
        expectingPlayback = true;
        SelectCurrent();
        RefreshUi();
    }

    void RefreshUi()
    {
        if (trackText == null) return;
        PlayerProfileData profile = Profile;
        bool hasMusic = queue.Count > 0;
        bool muted = profile != null && profile.tukTukMusicMuted;
        trackText.text = hasMusic ? "Now playing: " + TukTukMusicCatalog.DisplayName(queue[index]) : "No songs owned - visit the Music Shop";
        playText.text = muted || !source.isPlaying ? "PLAY" : "PAUSE";
        previousButton.interactable = hasMusic;
        playButton.interactable = hasMusic;
        nextButton.interactable = hasMusic;
    }

    void BuildUi()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject canvasObject = new GameObject("TukTukMusicPlayerCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1250;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        RectTransform root = new GameObject("MusicControls", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        root.SetParent(canvasObject.transform, false);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = new Vector2(0f, 28f);
        root.sizeDelta = new Vector2(900f, 112f);
        root.GetComponent<Image>().color = new Color(0.035f, 0.055f, 0.09f, 0.93f);
        panel = root.gameObject;

        trackText = CreateText(root, font, "", 27, TextAnchor.MiddleLeft);
        SetPlayerRect(trackText.rectTransform, new Vector2(0f, 0.5f), new Vector2(28f, 16f), new Vector2(490f, 50f), new Vector2(0f, 0.5f));
        Text hint = CreateText(root, font, "J: previous   K: on/off   L: next", 19, TextAnchor.MiddleLeft);
        hint.color = new Color(0.65f, 0.75f, 0.85f, 1f);
        SetPlayerRect(hint.rectTransform, new Vector2(0f, 0.5f), new Vector2(28f, -25f), new Vector2(490f, 36f), new Vector2(0f, 0.5f));

        previousButton = CreatePlayerButton(root, font, "PREV", new Vector2(530f, 0f), Previous, out Text previousText);
        playButton = CreatePlayerButton(root, font, "PLAY", new Vector2(650f, 0f), TogglePlayback, out playText);
        nextButton = CreatePlayerButton(root, font, "NEXT", new Vector2(770f, 0f), Next, out Text nextText);
    }

    static Button CreatePlayerButton(Transform parent, Font font, string label, Vector2 position, UnityEngine.Events.UnityAction action, out Text text)
    {
        RectTransform rect = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(112f, 68f);
        Image image = rect.GetComponent<Image>();
        image.color = new Color(0.2f, 0.55f, 0.78f, 1f);
        Button button = rect.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        text = CreateText(rect, font, label, 22, TextAnchor.MiddleCenter);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;
        return button;
    }

    static Text CreateText(Transform parent, Font font, string value, int size, TextAnchor alignment)
    {
        RectTransform rect = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Text text = rect.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    static void SetPlayerRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
