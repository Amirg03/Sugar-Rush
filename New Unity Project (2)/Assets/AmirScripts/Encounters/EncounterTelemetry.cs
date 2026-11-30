using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

// One CSV per run in <persistentDataPath>/encounter_logs/, written the same way for the
// director and for the legacy spawners so the two can be compared. Times are
// Time.timeSinceLevelLoad (game time: it stops while paused).
//
// Rows:  time,SPAWN,prefab,x,dir,encounter,template
//        time,DECISION,encounter,template,variant,phase,cost,live,cap,score,valid/total,minGap
//        time,DEFER,valid/total,live,cap         time,FALLBACK,prefab,x,dir
//        time,METRIC,liveCount,liveThreat,gap,usable
//        time,END,seconds,spawns,spawnsPerMin,usableShare,meanLiveThreat,groups,repeatShare,distinctGroups
public static class EncounterTelemetry
{
    public const float GroupGap = 1.2f;      // arrivals closer than this belong to one arrival group
    const int RepeatWindow = 3;

    static StreamWriter writer;
    static bool active;
    static float startTime;
    static int spawns;
    static int samples, usableSamples;
    static double threatSum;
    static float lastSpawnTime;
    static readonly List<string> currentGroup = new List<string>();
    static readonly List<string> groupHistory = new List<string>();
    static int groups, repeats;
    static readonly HashSet<string> distinct = new HashSet<string>();

    public static string CurrentPath { get; private set; }

    public static void Begin(string mode, int seed)
    {
        End();
        active = true;
        startTime = Time.timeSinceLevelLoad;
        spawns = samples = usableSamples = groups = repeats = 0;
        threatSum = 0;
        lastSpawnTime = float.NegativeInfinity;
        currentGroup.Clear();
        groupHistory.Clear();
        distinct.Clear();
        CurrentPath = "";

#if !UNITY_WEBGL || UNITY_EDITOR
        try
        {
            string dir = Path.Combine(Application.persistentDataPath, "encounter_logs");
            Directory.CreateDirectory(dir);
            string file = string.Format(CultureInfo.InvariantCulture, "{0}_{1}_{2:yyyyMMdd_HHmmss_fff}.csv",
                mode, seed, DateTime.Now);
            CurrentPath = Path.Combine(dir, file);
            writer = new StreamWriter(CurrentPath, false, new UTF8Encoding(false));
            writer.AutoFlush = true;
            writer.WriteLine("# sugar-rush encounter log v1");
            writer.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "# mode={0} seed={1} difficulty={2} fixedDt={3} unity={4}",
                mode, seed, GameDifficulty.Current, Time.fixedDeltaTime, Application.unityVersion));
            EncounterSettings.LastLogPath = CurrentPath;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Encounter log disabled: " + e.Message);
            writer = null;
        }
#endif
    }

    public static void Row(string evt, params object[] fields)
    {
        if (!active || writer == null) return;
        var sb = new StringBuilder();
        sb.Append(Time.timeSinceLevelLoad.ToString("G9", CultureInfo.InvariantCulture)).Append(',').Append(evt);
        foreach (object f in fields) sb.Append(',').Append(F(f));
        try { writer.WriteLine(sb.ToString()); }
        catch (Exception e) { Debug.LogWarning("Encounter log write failed: " + e.Message); writer = null; }
    }

    public static void Spawn(GameObject prefab, float x, int dir, int encounter, string template)
    {
        if (!active || prefab == null) return;
        float now = Time.timeSinceLevelLoad;
        spawns++;
        if (now - lastSpawnTime > GroupGap) CloseGroup();
        lastSpawnTime = now;
        char lane = x < -1.2f ? 'L' : x > 1.2f ? 'R' : 'C';
        currentGroup.Add(EnemyKinds.LetterForTag(prefab.tag).ToString() + lane);
        Row("SPAWN", prefab.name, x, dir, encounter, template);
    }

    public static void Sample(int liveCount, float liveThreat, float gap, bool usable)
    {
        if (!active) return;
        samples++;
        if (usable) usableSamples++;
        threatSum += liveThreat;
        Row("METRIC", liveCount, liveThreat, gap, usable ? 1 : 0);
    }

    public static void End()
    {
        if (!active) return;
        CloseGroup();
        float seconds = Mathf.Max(0.001f, Time.timeSinceLevelLoad - startTime);
        float perMin = spawns * 60f / seconds;
        float usableShare = samples > 0 ? (float)usableSamples / samples : 0f;
        float meanThreat = samples > 0 ? (float)(threatSum / samples) : 0f;
        float repeatShare = groups > 1 ? (float)repeats / (groups - 1) : 0f;
        Row("END", seconds, spawns, perMin, usableShare, meanThreat, groups, repeatShare, distinct.Count);
        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "Encounter run: {0:0.0}s, {1} spawns ({2:0.0}/min), usable gap {3:P0}, mean live threat {4:0.0}, {5} groups, repeat {6:P0}, distinct {7}. Log: {8}",
            seconds, spawns, perMin, usableShare, meanThreat, groups, repeatShare, distinct.Count, CurrentPath));
        active = false;
        if (writer != null)
        {
            try { writer.Dispose(); } catch (Exception) { }
            writer = null;
        }
    }

    // Arrival-group signature, e.g. "SL+SC+SR". Compared with the previous RepeatWindow groups.
    static void CloseGroup()
    {
        if (currentGroup.Count == 0) return;
        string sig = string.Join("+", currentGroup);
        currentGroup.Clear();
        if (groups > 0)
        {
            int from = Mathf.Max(0, groupHistory.Count - RepeatWindow);
            for (int i = from; i < groupHistory.Count; i++)
                if (groupHistory[i] == sig) { repeats++; break; }
        }
        groupHistory.Add(sig);
        distinct.Add(sig);
        groups++;
    }

    static string F(object o)
    {
        if (o is float f) return f.ToString("0.###", CultureInfo.InvariantCulture);
        if (o is double d) return d.ToString("0.###", CultureInfo.InvariantCulture);
        if (o is IFormattable fmt) return fmt.ToString(null, CultureInfo.InvariantCulture);
        return o != null ? o.ToString().Replace(',', ';') : "";
    }

    // SPAWN rows of a log, for replay.
    public struct LoggedSpawn
    {
        public float Time;
        public string Prefab;
        public float X;
        public int Dir;
    }

    public static List<LoggedSpawn> ReadSpawns(string path)
    {
        var list = new List<LoggedSpawn>();
        foreach (string line in File.ReadAllLines(path))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] p = line.Split(',');
            if (p.Length < 5 || p[1] != "SPAWN") continue;
            var s = new LoggedSpawn();
            if (!float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out s.Time)) continue;
            s.Prefab = p[2];
            if (!float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out s.X)) continue;
            int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Dir);
            list.Add(s);
        }
        return list;
    }
}
