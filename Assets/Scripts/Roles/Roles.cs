using UnityEngine;

/// <summary>
/// The playable roles (professions) and the one the active profile has picked.
/// The choice is stored in PlayerProfileData.currentProfession, so it is saved with the profile.
/// Each role's root system (RickshawRideSystem, KosharyStandSystem) checks Roles.Current in Start()
/// and switches itself off when it is not the active role.
/// </summary>
public static class Roles
{
    public const string Driver = "Driver";
    public const string KosharyChef = "KosharyChef";

    // Used when the city scene is played directly from the editor with no profile.
    // Change it in code (or from a test script) to try the chef role without going through the menu.
    public static string RoleWithoutProfile = Driver;

    /// <summary>The active profile's role. New profiles ("Unemployed") count as Driver.</summary>
    public static string Current
    {
        get
        {
            PlayerProfileData p = ActiveProfile;
            if (p == null)
                return RoleWithoutProfile;
            return Normalize(p.currentProfession);
        }
    }

    public static bool IsActive(string role)
    {
        return Current == role;
    }

    /// <summary>Saves the chosen role into the active profile (or the no-profile fallback).</summary>
    public static void SetCurrent(string role)
    {
        role = Normalize(role);
        PlayerProfileData p = ActiveProfile;
        if (p == null)
        {
            RoleWithoutProfile = role;
            return;
        }

        p.currentProfession = role;
        ProfileManager.Instance.SaveActiveProfile();
    }

    /// <summary>Name shown to the player.</summary>
    public static string DisplayName(string role)
    {
        return Normalize(role) == KosharyChef ? "Koshary Chef" : "Tuk-tuk Driver";
    }

    /// <summary>Rank (completed contracts / shifts) of a role for the given profile.</summary>
    public static int Rank(PlayerProfileData p, string role)
    {
        if (p == null) return 0;
        return Normalize(role) == KosharyChef ? p.kosharyLevelsCompleted : p.levelsCompleted;
    }

    static string Normalize(string role)
    {
        return role == KosharyChef ? KosharyChef : Driver;
    }

    static PlayerProfileData ActiveProfile
    {
        get { return ProfileManager.Instance != null ? ProfileManager.Instance.ActiveProfile : null; }
    }
}
