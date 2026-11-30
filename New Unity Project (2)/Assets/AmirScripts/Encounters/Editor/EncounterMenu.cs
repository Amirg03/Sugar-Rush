using System.IO;
using UnityEditor;
using UnityEngine;

// Tools > Sugar Rush Encounters: switch spawn mode, pin a seed, replay a log.
// Values live in PlayerPrefs (EncounterSettings) and apply from the next time Level_1 loads.
public static class EncounterMenu
{
    const string Root = "Tools/Sugar Rush Encounters/";
    const string DirectorItem = Root + "Use Encounter Director";
    const string LegacyItem = Root + "Use Legacy Spawners";

    [MenuItem(DirectorItem, false, 1)]
    static void UseDirector() { EncounterSettings.Mode = EncounterSettings.SpawnMode.Director; Report(); }

    [MenuItem(DirectorItem, true)]
    static bool UseDirectorCheck()
    {
        Menu.SetChecked(DirectorItem, EncounterSettings.Mode == EncounterSettings.SpawnMode.Director);
        return true;
    }

    [MenuItem(LegacyItem, false, 2)]
    static void UseLegacy() { EncounterSettings.Mode = EncounterSettings.SpawnMode.Legacy; Report(); }

    [MenuItem(LegacyItem, true)]
    static bool UseLegacyCheck()
    {
        Menu.SetChecked(LegacyItem, EncounterSettings.Mode == EncounterSettings.SpawnMode.Legacy);
        return true;
    }

    [MenuItem(Root + "Seed: New Every Run", false, 20)]
    static void RandomSeed() { EncounterSettings.FixedSeed = 0; Report(); }

    [MenuItem(Root + "Seed: Reuse Last Run", false, 21)]
    static void ReuseSeed() { EncounterSettings.FixedSeed = EncounterSettings.LastSeed; Report(); }

    [MenuItem(Root + "Replay Last Log", false, 40)]
    static void ReplayLast()
    {
        string path = EncounterSettings.LastLogPath;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            Debug.LogWarning("No encounter log to replay yet. Play one run first.");
            return;
        }
        EncounterSettings.ReplayPath = path;
        Report();
    }

    [MenuItem(Root + "Stop Replay", false, 41)]
    static void StopReplay() { EncounterSettings.ReplayPath = ""; Report(); }

    [MenuItem(Root + "Open Log Folder", false, 60)]
    static void OpenLogs()
    {
        string dir = Path.Combine(Application.persistentDataPath, "encounter_logs");
        Directory.CreateDirectory(dir);
        EditorUtility.RevealInFinder(dir);
    }

    static void Report()
    {
        Debug.Log("Encounters: mode=" + EncounterSettings.Mode
            + " fixedSeed=" + EncounterSettings.FixedSeed + " (0 = new each run)"
            + " lastSeed=" + EncounterSettings.LastSeed
            + " replay=" + (EncounterSettings.ReplayRequested ? EncounterSettings.ReplayPath : "off"));
    }
}
