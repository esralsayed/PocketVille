
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PlayerProfileData
{
    // Unique identifier for each profile.
    public string profileId;

    // Name chosen by the player.
    public string profileName;

    // Player economy.
    public int money;

    // Rickshaw skins bought in the item shop (skin ids) and the one currently equipped.
    public List<string> ownedSkins = new List<string>();
    public string equippedSkin = "";

    // Tuk-tuk music is queued in purchase order. The selected song and mute
    // choice follow the player between the Main Menu and the city.
    public List<string> ownedTukTukMusic = new List<string>();
    public string selectedTukTukMusic = "";
    public bool tukTukMusicMuted;
    public bool tukTukMusicCollapsed;   // music box folded into the MUSIC button (old saves load as open)

    // Player progress.
    public string currentProfession;
    public int levelsCompleted;          // Driver rank (tuk-tuk contracts completed)
    public int kosharyLevelsCompleted;   // Koshary Chef rank (shifts completed)
    public bool kosharyTutorialDone;    // Koshary Chef tutorial finished or skipped (old saves load as false)

    // Player position.
    public Vector3 playerPosition;

    // Save metadata.
    public string createdAt;
    public string lastPlayedAt;

    // Creates a new profile with default values.
    public PlayerProfileData(string name)
    {
        profileId = Guid.NewGuid().ToString();

        profileName = name;

        money = 50; // new profiles start with 50 coins

        currentProfession = "Unemployed";

        playerPosition = Vector3.zero;

        createdAt = DateTime.UtcNow.ToString("o");
        lastPlayedAt = createdAt;
    }
}
