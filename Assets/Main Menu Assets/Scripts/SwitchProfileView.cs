using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// "NOT YOU? SWITCH" popup of the newspaper menu (prefab Parts/SwitchProfilePopup, hidden inside
/// NewspaperMainMenu). Pick a profile, make a new one, or delete one (press DELETE twice).
///
/// The popup and its 5 rows are normal GameObjects; this script only holds references, fills in the
/// texts and has the methods the buttons call from their OnClick lists.
/// </summary>
public class SwitchProfileView : MonoBehaviour
{
    [SerializeField] ProfileSlotRowView[] rows;

    [Header("New profile")]
    [SerializeField] Button newProfileButton;
    [SerializeField] GameObject createRow;
    [SerializeField] TMP_InputField nameInput;

    [SerializeField] TMP_Text messageText;

    int pendingDelete = -1;

    ProfileManager Profiles { get { return ProfileManager.Instance; } }

    public void Open()
    {
        gameObject.SetActive(true);
        pendingDelete = -1;
        HideCreate();
        Say("");
        Refresh();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    void Update()
    {
        if (Keyboard.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        if (createRow != null && createRow.activeSelf && Keyboard.current.enterKey.wasPressedThisFrame) ConfirmCreate();
    }

    void Refresh()
    {
        IReadOnlyList<PlayerProfileData> list = Profiles != null ? Profiles.Profiles : null;
        PlayerProfileData active = Profiles != null ? Profiles.ActiveProfile : null;
        int count = list != null ? list.Count : 0;

        for (int i = 0; i < rows.Length; i++)
        {
            ProfileSlotRowView row = rows[i];
            if (row == null) continue;
            bool used = i < count;
            PlayerProfileData p = used ? list[i] : null;

            row.selectButton.interactable = used;
            row.nameText.text = used ? p.profileName : "empty slot";
            row.nameText.alpha = used ? 1f : 0.4f;
            row.infoText.text = used
                ? p.money + " EGP · Driver " + (p.levelsCompleted + 1) + " · Chef " + (p.kosharyLevelsCompleted + 1)
                : "";
            row.playingTag.SetActive(used && p == active);
            row.deleteButton.gameObject.SetActive(used);
            row.deleteLabel.text = pendingDelete == i ? "SURE?" : "DELETE";
        }

        if (newProfileButton != null)
            newProfileButton.interactable = Profiles != null && Profiles.CanCreateProfile();
    }

    // ---------- Buttons ----------

    public void SelectSlot(int index)
    {
        if (Profiles == null || index >= Profiles.Profiles.Count) return;
        if (Profiles.SelectProfile(Profiles.Profiles[index].profileId))
            Close();
    }

    public void DeleteSlot(int index)
    {
        if (Profiles == null || index >= Profiles.Profiles.Count) return;

        // first press asks, second press deletes
        if (pendingDelete != index)
        {
            pendingDelete = index;
            Say("Press SURE? to delete " + Profiles.Profiles[index].profileName + " for good.");
            Refresh();
            return;
        }

        string name = Profiles.Profiles[index].profileName;
        pendingDelete = -1;
        if (Profiles.DeleteProfile(Profiles.Profiles[index].profileId))
            Say(name + " was deleted.");
        Refresh();
    }

    public void ShowCreate()
    {
        if (Profiles == null || !Profiles.CanCreateProfile())
        {
            Say("All " + ProfileManager.MaxProfiles + " profile slots are used. Delete one first.");
            return;
        }
        pendingDelete = -1;
        createRow.SetActive(true);
        nameInput.text = "";
        nameInput.Select();
        nameInput.ActivateInputField();
        Say("");
        Refresh();
    }

    public void HideCreate()
    {
        if (createRow != null) createRow.SetActive(false);
    }

    public void ConfirmCreate()
    {
        if (Profiles == null) return;
        string name = nameInput.text.Replace("​", "").Trim();
        if (name.Length == 0)
        {
            Say("Type a name first.");
            return;
        }
        if (!Profiles.CreateProfile(name))
        {
            Say("Could not make that profile (max 20 letters, 5 profiles).");
            return;
        }
        // the new profile is the last one in the list: play as it right away
        Profiles.SelectProfile(Profiles.Profiles[Profiles.Profiles.Count - 1].profileId);
        HideCreate();
        Close();
    }

    void Say(string message)
    {
        if (messageText != null) messageText.text = message;
    }
}
