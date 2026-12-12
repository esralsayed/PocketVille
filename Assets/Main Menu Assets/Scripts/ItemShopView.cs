using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The newspaper "MARKETPLACE" item shop (prefab Assets/Main Menu Assets/Prefabs/Screens/ItemShop.prefab).
///
/// Every part of the shop is a normal GameObject you can edit in the Inspector. This script holds
/// references to the parts that change, and the buttons call its public methods through their OnClick
/// lists. The rules (price, owned, locked, buy, equip) are shared with the old shop in RickshawSkins,
/// so purchases and the equipped skin are the same everywhere.
/// The 3D tuk-tuk is the old shop's preview camera + model in the scene (RickshawSkinShop/SkinShopPreview);
/// the Photo RawImage shows its RenderTexture. Opening plays the Animator's pop clip (ItemShopPop).
/// </summary>
public class ItemShopView : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] TMP_Text walletText;
    [SerializeField] TMP_Text captionText;
    [SerializeField] TMP_Text messageText;

    [Header("Ads, in the same order as RickshawSkins.All")]
    [SerializeField] SkinAdView[] ads;

    [Header("Action button (BUY / EQUIP / locked)")]
    [SerializeField] Button actionButton;
    [SerializeField] Image actionFill;
    [SerializeField] TMP_Text actionLabel;
    [SerializeField] Color buyColor = new Color(0.910f, 0.690f, 0.290f);
    [SerializeField] Color equipColor = new Color(0.561f, 0.784f, 0.910f);
    [SerializeField] Color disabledColor = new Color(0.227f, 0.251f, 0.263f);
    [SerializeField] Color inkColor = new Color(0.106f, 0.122f, 0.137f);
    [SerializeField] Color paperColor = new Color(0.961f, 0.933f, 0.871f);

    [Header("Ad status colours")]
    [SerializeField] Color priceColor = new Color(0.106f, 0.122f, 0.137f);
    [SerializeField] Color ownedColor = new Color(0.227f, 0.251f, 0.263f);
    [SerializeField] Color lockedColor = new Color(0.45f, 0.45f, 0.45f);
    [SerializeField] Color equippedColor = new Color(0.851f, 0.325f, 0.290f);

    [Header("3D photo (scene objects of RickshawSkinShop)")]
    [SerializeField] Camera previewCam;
    [SerializeField] GameObject previewModel;
    [SerializeField] string bodyMaterialName = "body";
    [SerializeField] float spinSpeed = 28f;
    [SerializeField] Color photoBackground = new Color(0.86f, 0.82f, 0.72f);

    int selected;
    Vector3 modelCenter;

    PlayerProfileData Profile
    {
        get { return ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null; }
    }

    // ---------- Buttons ----------

    /// <summary>ITEM SHOP: shows the shop with the equipped skin selected.</summary>
    public void Open()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        string equipped = RickshawSkins.EquippedId(Profile);
        selected = 0;
        for (int i = 0; i < RickshawSkins.All.Length; i++)
            if (RickshawSkins.All[i].id == equipped) selected = i;

        if (previewCam != null)
        {
            previewCam.backgroundColor = photoBackground;
            previewCam.enabled = true;
        }
        if (previewModel != null)
        {
            Bounds b = new Bounds(previewModel.transform.position, Vector3.zero);
            bool any = false;
            foreach (Renderer r in previewModel.GetComponentsInChildren<Renderer>())
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            modelCenter = b.center;
        }

        SetMessage(Profile == null ? "Make a profile in Switch first." : "");
        ApplyPreview();
        Refresh();
    }

    /// <summary>BACK.</summary>
    public void Close()
    {
        if (previewCam != null) previewCam.enabled = false;
        gameObject.SetActive(false);
    }

    /// <summary>Clicking an ad (its OnClick passes the ad's index).</summary>
    public void Select(int index)
    {
        if (index < 0 || index >= RickshawSkins.All.Length) return;
        selected = index;
        SetMessage("");
        ApplyPreview();
        Refresh();
    }

    /// <summary>The big BUY / EQUIP button.</summary>
    public void OnAction()
    {
        RickshawSkins.Skin skin = RickshawSkins.All[selected];
        RickshawSkins.ActionResult result = RickshawSkins.BuyOrEquip(Profile, skin);
        if (result == RickshawSkins.ActionResult.NotEnoughCoins)
            SetMessage("Not enough coins. You need " + skin.price + " EGP, earn more on a shift!");
        else if (result == RickshawSkins.ActionResult.Bought)
            SetMessage("Sold! " + skin.name + " is yours.");
        else if (result == RickshawSkins.ActionResult.Equipped)
            SetMessage(skin.name + " is on your tuk-tuk.");
        Refresh();

        NewspaperMenuView menu = FindFirstObjectByType<NewspaperMenuView>();
        if (menu != null) menu.Refresh(); // the wallet on the ID card
    }

    // ---------- drawing ----------

    void Update()
    {
        // The old RickshawSkinShop switches the photo camera off in its Start(). When the shop opens straight
        // away on loading the menu (ITEM SHOP from the city), that runs after Open(), so switch it back on.
        if (previewCam != null && !previewCam.enabled) previewCam.enabled = true;
        if (previewModel != null)
            previewModel.transform.RotateAround(modelCenter, Vector3.up, spinSpeed * Time.unscaledDeltaTime);
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    void ApplyPreview()
    {
        if (previewModel != null)
            RickshawSkins.Apply(previewModel.transform, bodyMaterialName, RickshawSkins.All[selected]);
    }

    void Refresh()
    {
        PlayerProfileData p = Profile;
        if (walletText != null) walletText.text = p == null ? "0 EGP" : p.money.ToString("N0") + " EGP";

        for (int i = 0; i < ads.Length && i < RickshawSkins.All.Length; i++)
        {
            SkinAdView ad = ads[i];
            if (ad == null) continue;
            RickshawSkins.Skin skin = RickshawSkins.All[i];
            bool equipped = p != null && RickshawSkins.IsEquipped(p, skin);
            bool owned = RickshawSkins.Owns(p, skin);
            bool locked = RickshawSkins.IsLockedFor(p, skin);

            if (ad.nameText != null) ad.nameText.text = skin.name;
            if (ad.swatch != null) ad.swatch.color = skin.swatch;
            if (ad.equippedStamp != null) ad.equippedStamp.SetActive(equipped);
            if (ad.selectedMarker != null) ad.selectedMarker.SetActive(i == selected);
            if (ad.lockedShade != null) ad.lockedShade.SetActive(locked);
            if (ad.statusText != null)
            {
                if (equipped) { ad.statusText.text = "IN USE"; ad.statusText.color = equippedColor; }
                else if (owned) { ad.statusText.text = "OWNED"; ad.statusText.color = ownedColor; }
                else if (locked)
                {
                    ad.statusText.text = skin.unlockLevel == RickshawSkins.ComingSoon ? "COMING SOON" : "BEAT LEVEL " + skin.unlockLevel;
                    ad.statusText.color = lockedColor;
                }
                else { ad.statusText.text = skin.price + " EGP"; ad.statusText.color = priceColor; }
            }
        }

        RickshawSkins.Skin sel = RickshawSkins.All[selected];
        if (captionText != null) captionText.text = "FEATURED: " + sel.name.ToUpperInvariant();

        if (p == null) SetAction("NO PROFILE", disabledColor, paperColor, false);
        else if (RickshawSkins.IsEquipped(p, sel)) SetAction("IN USE", disabledColor, paperColor, false);
        else if (RickshawSkins.Owns(p, sel)) SetAction("EQUIP", equipColor, inkColor, true);
        else if (RickshawSkins.IsLockedFor(p, sel))
            SetAction(sel.unlockLevel == RickshawSkins.ComingSoon ? "COMING SOON" : "LOCKED", disabledColor, paperColor, false);
        else SetAction("BUY  " + sel.price + " EGP", buyColor, inkColor, true);
    }

    void SetAction(string label, Color fill, Color text, bool interactable)
    {
        if (actionLabel != null) { actionLabel.text = label; actionLabel.color = text; }
        if (actionFill != null) actionFill.color = fill;
        if (actionButton != null) actionButton.interactable = interactable;
    }

    void SetMessage(string message)
    {
        if (messageText != null) messageText.text = message;
    }
}
