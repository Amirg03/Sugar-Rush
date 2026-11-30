using UnityEngine;

// Run-level switches for enemy spawning, stored in PlayerPrefs so the editor menu
// (Tools > Sugar Rush Encounters) and a device build read the same values.
// They are read once when Level_1 loads; changing them mid-run has no effect.
public static class EncounterSettings
{
    public enum SpawnMode { Director = 0, Legacy = 1 }

    const string ModeKey = "Encounter.Mode";
    const string SeedKey = "Encounter.Seed";            // 0 = a new seed every run
    const string LastSeedKey = "Encounter.LastSeed";
    const string ReplayKey = "Encounter.ReplayPath";    // empty = no replay
    const string LastLogKey = "Encounter.LastLogPath";

    // The feature branch plays with the director by default. Legacy stays one menu click away.
    public const SpawnMode DefaultMode = SpawnMode.Director;

    public static SpawnMode Mode
    {
        get { return (SpawnMode)Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, (int)DefaultMode), 0, 1); }
        set { PlayerPrefs.SetInt(ModeKey, (int)value); PlayerPrefs.Save(); }
    }

    public static int FixedSeed
    {
        get { return PlayerPrefs.GetInt(SeedKey, 0); }
        set { PlayerPrefs.SetInt(SeedKey, value); PlayerPrefs.Save(); }
    }

    public static int LastSeed
    {
        get { return PlayerPrefs.GetInt(LastSeedKey, 0); }
        set { PlayerPrefs.SetInt(LastSeedKey, value); PlayerPrefs.Save(); }
    }

    public static string ReplayPath
    {
        get { return PlayerPrefs.GetString(ReplayKey, ""); }
        set { PlayerPrefs.SetString(ReplayKey, value ?? ""); PlayerPrefs.Save(); }
    }

    public static string LastLogPath
    {
        get { return PlayerPrefs.GetString(LastLogKey, ""); }
        set { PlayerPrefs.SetString(LastLogKey, value ?? ""); PlayerPrefs.Save(); }
    }

    public static bool ReplayRequested { get { return !string.IsNullOrEmpty(ReplayPath); } }

    // True when the old Enemy_Spawner coroutines must stay off for this run.
    // Exactly one spawn path is active: the director (live or replaying a log) or the legacy spawners.
    public static bool DirectorOwnsSpawning
    {
        get { return Mode == SpawnMode.Director || ReplayRequested; }
    }
}
