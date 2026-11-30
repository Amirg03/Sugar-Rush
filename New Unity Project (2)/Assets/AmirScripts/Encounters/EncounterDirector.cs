using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

// Utility-based encounter director with constrained procedural formations.
//
// Every time the pacing clock says a new arrival is due, it expands the authored
// formations in EncounterLibrary into concrete variants (mirror x anchor x omitted unit),
// rejects the ones that break a hard constraint (threat cap, closing the last escape gap,
// repeating the previous formation, not unlocked yet) and plays the one with the best
// utility score. It never aims at the bottle: the player's position is not an input.
//
// It owns enemy spawning only in Director mode (or when replaying a log). In Legacy mode it
// only samples metrics, and the old Enemy_Spawner coroutines run as before.
// It is created at runtime when Level_1 loads, like PowerUpSpawner, so no scene edit is needed.
public class EncounterDirector : MonoBehaviour
{
    const int GameSceneIndex = 1;
    const float EdgeMargin = 0.1f;

    [Header("Pacing (legacy spawn rate as the target)")]
    [Tooltip("Legacy: three spawners with base delays 4-7, 5-8 and 6-9 s give about one spawn per 2.06 s at multiplier 1.")]
    public float secondsPerSpawn = 2.06f;
    public float maxOwedSpawns = 3f;
    public float openingDelay = 0.6f;
    public float minRest = 0.8f;
    [Tooltip("Legacy spawners divide their wait by 0.55 while Mint is active.")]
    public float mintCadence = 0.55f;

    [Header("Threat budget (live threat + candidate cost must stay under the cap)")]
    public float[] threatCapByLevel = { 9f, 12f, 15f, 18f };   // Easy, Medium, Hard, Tahma at the start of a run
    public float threatCapAfterTahma = 21f;                    // Tahma ramps toward this, like GameDifficulty

    [Header("Selection")]
    public float retryInterval = 0.5f;
    public float maxDeferSeconds = 4f;
    public int recentWindow = 3;
    public float buildFill = 0.45f, peakFill = 0.85f, releaseFill = 0.15f;
    public float wFit = 1f, wPhase = 0.8f, wNovelty = 0.5f, wEscape = 0.4f, wVariety = 0.2f, wJitter = 0.1f;

    [Header("Ghost (same rule as Enemy_Spawner)")]
    public float ghostDelay = 0.4f;

    [Header("Metrics")]
    public float metricInterval = 0.5f;
    public bool verboseLog = false;

    // ---- runtime state (visible in the Inspector in Play Mode for debugging)
    [SerializeField] string mode;
    [SerializeField] int seed;
    [SerializeField] float owed;
    [SerializeField] float droppedOwed;
    [SerializeField] float liveThreat;
    [SerializeField] int liveCount;
    [SerializeField] int encounterIndex;
    [SerializeField] string lastTemplate;

    struct PlannedUnit
    {
        public EnemyKind Kind;
        public float X;
        public int Dir;
        public float Offset;
    }

    sealed class Candidate
    {
        public EncounterTemplate Template;
        public string Variant;
        public readonly List<PlannedUnit> Units = new List<PlannedUnit>();
        public float Cost, Score, MinGap;
        public string Reason;
    }

    System.Random rng;
    bool pacing;
    List<EncounterTemplate> templates;
    readonly List<EnemyKind> kinds = new List<EnemyKind>();
    readonly List<EnemyKind> ghostKinds = new List<EnemyKind>();
    readonly List<EnemyKind>[] kindsByRole = { new List<EnemyKind>(), new List<EnemyKind>(), new List<EnemyKind>() };
    Dictionary<string, EnemyKind> kindsByTag;
    Enemy_Spawner[] spawners;
    float spawnerY = float.NegativeInfinity;
    float ghostChance, ghostCooldown, lastGhostTime;
    bool ghostPending;
    int phaseIndex;
    readonly List<string> recent = new List<string>();
    readonly HashSet<EncounterRole> previousRoles = new HashSet<EncounterRole>();

    DooghSkinView view;
    Harkat mover;
    readonly Occupancy liveOcc = new Occupancy();
    readonly Occupancy candOcc = new Occupancy();
    readonly float[] liveGaps = new float[ThreatForecast.BucketCount];
    readonly List<Vector2> scratch = new List<Vector2>(256);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded += (scene, loadMode) =>
        {
            if (scene.buildIndex != GameSceneIndex) return;
            if (FindObjectOfType<EncounterDirector>() != null) return;
            new GameObject("Encounter Director").AddComponent<EncounterDirector>();
        };
    }

    void Start()
    {
        spawners = FindObjectsOfType<Enemy_Spawner>(true);
        var seen = new HashSet<GameObject>();
        foreach (Enemy_Spawner s in spawners)
        {
            spawnerY = Mathf.Max(spawnerY, s.transform.position.y);
            if (s.EnemyPrefabs == null) continue;
            foreach (GameObject p in s.EnemyPrefabs)
            {
                if (p == null || !seen.Add(p)) continue;
                EnemyKind k = EnemyKinds.Build(p);
                kinds.Add(k);
                if (k.IsGhost) ghostKinds.Add(k);
                else kindsByRole[(int)k.Role].Add(k);
            }
        }
        kindsByTag = EnemyKinds.ByTag(kinds);
        templates = EncounterLibrary.CreateDefault();

        ghostChance = 0.08f;
        ghostCooldown = 25f;
        if (spawners.Length > 0)
        {
            ghostChance = spawners[0].GhostChance;
            ghostCooldown = spawners[0].GhostCooldown;
        }
        ghostChance = Mathf.Clamp01(ghostChance * DooghSkins.DropMultiplier("Herbs"));
        lastGhostTime = Time.time;   // no ghost right at the start, like Enemy_Spawner

        view = FindObjectOfType<DooghSkinView>();
        mover = FindObjectOfType<Harkat>();

        seed = EncounterSettings.FixedSeed;
        if (seed == 0) seed = (System.Environment.TickCount & 0x7fffffff) | 1;
        EncounterSettings.LastSeed = seed;
        rng = new System.Random(seed);

        if (EncounterSettings.ReplayRequested)
        {
            mode = "replay";
            EncounterTelemetry.Begin(mode, seed);
            StartCoroutine(Replay(EncounterSettings.ReplayPath));
        }
        else if (EncounterSettings.Mode == EncounterSettings.SpawnMode.Director)
        {
            mode = "director";
            EncounterTelemetry.Begin(mode, seed);
            if (kinds.Count - ghostKinds.Count == 0)
                Debug.LogError("EncounterDirector: no enemy prefabs found on the Enemy_Spawner objects.");
            pacing = true;
            StartCoroutine(Run());
        }
        else
        {
            mode = "legacy";
            EncounterTelemetry.Begin(mode, seed);
        }
        StartCoroutine(Sampler());
        Debug.Log("EncounterDirector: mode=" + mode + " seed=" + seed + " log=" + EncounterTelemetry.CurrentPath);
    }

    void OnDestroy()
    {
        EncounterTelemetry.End();
    }

    void Update()
    {
        if (!pacing) return;
        float rate = 1f / (secondsPerSpawn * Mathf.Max(0.05f, GameDifficulty.SpawnDelayMultiplier));
        if (PowerUps.MintActive) rate *= mintCadence;
        owed += Time.deltaTime * rate;
        if (owed > maxOwedSpawns)
        {
            droppedOwed += owed - maxOwedSpawns;
            owed = maxOwedSpawns;
        }
    }

    // ---------------------------------------------------------------- main loop

    IEnumerator Run()
    {
        yield return WaitGame(openingDelay);
        owed = Mathf.Max(owed, 1f);
        float deferred = 0f;
        while (true)
        {
            while (owed < 1f || Time.timeScale <= 0f) yield return null;

            Candidate pick = Choose(out int valid, out int total);
            if (pick == null)
            {
                EncounterTelemetry.Row("DEFER", valid + "/" + total, liveThreat, ThreatCap());
                deferred += retryInterval;
                if (deferred < maxDeferSeconds)
                {
                    yield return WaitGame(retryInterval);
                    continue;
                }
                bool spawned = TrySpawnFallback();
                deferred = 0f;
                yield return WaitGame(spawned ? minRest * PaceScale() : retryInterval);
                continue;
            }
            deferred = 0f;
            yield return Execute(pick, valid, total);
        }
    }

    IEnumerator Execute(Candidate c, int valid, int total)
    {
        encounterIndex++;
        lastTemplate = c.Template.Id;
        EncounterPhase phase = EncounterLibrary.Cycle[phaseIndex % EncounterLibrary.Cycle.Length];
        EncounterTelemetry.Row("DECISION", encounterIndex, c.Template.Id, c.Variant, phase, c.Cost,
            liveThreat, ThreatCap(), c.Score, valid + "/" + total, c.MinGap, c.Reason);
        if (verboseLog)
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "Encounter #{0} {1} [{2}] phase={3} cost={4:0.0} live={5:0.0} cap={6:0.0} score={7:0.00} {8}",
                encounterIndex, c.Template.Id, c.Variant, phase, c.Cost, liveThreat, ThreatCap(), c.Score, c.Reason));

        recent.Add(c.Template.Id);
        while (recent.Count > Mathf.Max(1, recentWindow)) recent.RemoveAt(0);
        previousRoles.Clear();
        foreach (PlannedUnit u in c.Units) previousRoles.Add(u.Kind.Role);
        phaseIndex++;

        float scale = PaceScale();
        float previous = 0f;
        foreach (PlannedUnit u in c.Units)
        {
            yield return WaitGame((u.Offset - previous) * scale);
            previous = u.Offset;
            SpawnUnit(u.Kind, u.X, u.Dir, encounterIndex, c.Template.Id);
            owed -= 1f;
            if (!ghostPending && GhostReady()) ghostPending = true;
        }

        if (ghostPending)
        {
            yield return WaitGame(ghostDelay);
            SpawnGhost();
            owed -= 1f;
            ghostPending = false;
        }

        yield return WaitGame((minRest + c.Template.ExtraRest) * scale);
    }

    // ---------------------------------------------------------------- decision

    Candidate Choose(out int valid, out int total)
    {
        valid = total = 0;
        if (!Playfield.TryCapture(view, mover, out Playfield pf)) return null;
        pf.SpawnY = Mathf.Max(pf.SpawnY, spawnerY);

        CollectLive(pf);
        float cap = ThreatCap();
        float required = pf.RequiredGap;
        for (int b = 0; b < ThreatForecast.BucketCount; b++)
            liveGaps[b] = ThreatForecast.LargestGap(pf, liveOcc.Buckets[b], null, scratch, out float unusedCenter);

        EncounterPhase phase = EncounterLibrary.Cycle[phaseIndex % EncounterLibrary.Cycle.Length];
        float target = phase == EncounterPhase.Build ? buildFill : phase == EncounterPhase.Peak ? peakFill : releaseFill;
        float headroom = Mathf.Max(0.5f, cap - liveThreat);
        string last = recent.Count > 0 ? recent[recent.Count - 1] : null;

        Candidate best = null;
        foreach (EncounterTemplate t in templates)
        {
            // Hard constraints on the template itself
            if (GameDifficulty.Progress < t.MinProgress) continue;
            if (t.NeedsPressure && liveThreat < 0.5f * cap) continue;
            if (t.Id == last) continue;

            int mirrors = t.Mirrorable ? 2 : 1;
            int omits = t.OmitOne && t.Units.Length > 1 ? t.Units.Length : 1;
            for (int m = 0; m < mirrors; m++)
            foreach (float anchor in t.Anchors)
            for (int o = 0; o < omits; o++)
            {
                total++;
                Candidate c = Resolve(t, m == 1, anchor, t.OmitOne ? o : -1, pf);
                if (c == null) continue;

                // Hard: threat budget
                if (c.Cost > 0f && liveThreat + c.Cost > cap) continue;

                // Hard: never close the last usable gap in a time slice that had one
                if (!Escape(pf, c, required, out float escapeScore, out float minGap)) continue;
                c.MinGap = minGap;
                valid++;

                // Preferences
                float fit = 1f - Mathf.Clamp01(Mathf.Abs(c.Cost / headroom - target) / 0.5f);
                float phaseMatch = t.Phase == phase ? 1f : 0f;
                int repeats = 0;
                foreach (string id in recent) if (id == t.Id) repeats++;
                float novelty = 1f - (float)repeats / Mathf.Max(1, recentWindow);
                float variety = Variety(c);
                float jitter = (float)rng.NextDouble();
                c.Score = wFit * fit + wPhase * phaseMatch + wNovelty * novelty
                        + wEscape * escapeScore + wVariety * variety + wJitter * jitter;
                c.Reason = string.Format(CultureInfo.InvariantCulture,
                    "fit={0:0.00} phase={1:0} novelty={2:0.00} escape={3:0.00} variety={4:0.00}",
                    fit, phaseMatch, novelty, escapeScore, variety);

                if (best == null || c.Score > best.Score) best = c;
            }
        }
        return best;
    }

    Candidate Resolve(EncounterTemplate t, bool mirror, float anchor, int omit, in Playfield pf)
    {
        var c = new Candidate();
        c.Template = t;
        c.Variant = string.Format(CultureInfo.InvariantCulture, "m{0} a{1:0.##} o{2}", mirror ? 1 : 0, anchor, omit);
        for (int i = 0; i < t.Units.Length; i++)
        {
            if (i == omit) continue;
            UnitSpec spec = t.Units[i];
            EnemyKind kind = PickKind(spec.Role);
            if (kind == null) return null;
            float lane = Mathf.Clamp(anchor + (mirror ? -spec.Lane : spec.Lane), -1f, 1f);
            float half = Mathf.Max(0f, 0.5f * (pf.InnerRight - pf.InnerLeft) - kind.Radius - EdgeMargin);
            float x = pf.Center + lane * half;
            var u = new PlannedUnit();
            u.Kind = kind;
            u.X = x;
            u.Dir = ResolveSide(spec.Side, mirror, x, pf.Center);
            u.Offset = spec.Offset;
            c.Units.Add(u);
            c.Cost += kind.Threat;
        }
        c.Units.Sort((a, b) => a.Offset.CompareTo(b.Offset));
        return c;
    }

    bool Escape(in Playfield pf, Candidate c, float required, out float score, out float minGap)
    {
        score = 1f;
        minGap = float.PositiveInfinity;
        if (c.Units.Count == 0)
        {
            for (int b = 0; b < ThreatForecast.BucketCount; b++) minGap = Mathf.Min(minGap, liveGaps[b]);
            return true;
        }

        candOcc.Clear();
        float scale = PaceScale();
        bool mint = PowerUps.MintActive;
        float speed = GameDifficulty.Speed * (mint ? PowerUps.SlowFactor : 1f);
        float gravity = Mathf.Abs(Physics2D.gravity.y) * GameDifficulty.Gravity
                      * (mint ? PowerUps.SlowFactor * PowerUps.SlowFactor : 1f);
        float startScale = scale / (mint ? mintCadence : 1f);
        foreach (PlannedUnit u in c.Units)
        {
            var body = new ForecastBody();
            body.Position = new Vector2(u.X, pf.SpawnY);
            body.Velocity = new Vector2(u.Dir * u.Kind.LaunchVx * speed, u.Kind.LaunchVy * speed);
            body.Gravity = gravity;
            body.Radius = u.Kind.Radius;
            body.ApexShare = u.Kind.ApexShare;
            body.WallRestitution = u.Kind.WallRestitution;
            body.KickShare = u.Kind.KickShare;
            body.StartTime = u.Offset * startScale;
            ThreatForecast.Add(pf, body, candOcc);
        }

        float sum = 0f;
        for (int b = 0; b < ThreatForecast.BucketCount; b++)
        {
            float gap = ThreatForecast.LargestGap(pf, liveOcc.Buckets[b], candOcc.Buckets[b], scratch, out float unusedCenter);
            if (liveGaps[b] >= required && gap < required) return false;
            minGap = Mathf.Min(minGap, gap);
            sum += Mathf.Clamp01(gap / (2f * required));
        }
        score = sum / ThreatForecast.BucketCount;
        return true;
    }

    float Variety(Candidate c)
    {
        if (c.Units.Count == 0) return 0f;
        if (previousRoles.Count == 0) return 0.5f;
        var roles = new HashSet<EncounterRole>();
        foreach (PlannedUnit u in c.Units) roles.Add(u.Kind.Role);
        int fresh = 0;
        foreach (EncounterRole r in roles) if (!previousRoles.Contains(r)) fresh++;
        return (float)fresh / roles.Count;
    }

    EnemyKind PickKind(EncounterRole role)
    {
        List<EnemyKind> list = kindsByRole[(int)role];
        return list.Count == 0 ? null : list[rng.Next(list.Count)];
    }

    int ResolveSide(LaunchSide side, bool mirror, float x, float center)
    {
        switch (side)
        {
            case LaunchSide.Right: return mirror ? -1 : 1;
            case LaunchSide.Left: return mirror ? 1 : -1;
            case LaunchSide.Inward: return Mathf.Abs(x - center) < 0.01f ? RandomSide() : (x < center ? 1 : -1);
            case LaunchSide.Outward: return Mathf.Abs(x - center) < 0.01f ? RandomSide() : (x < center ? -1 : 1);
            default: return RandomSide();
        }
    }

    int RandomSide() { return rng.Next(2) == 0 ? -1 : 1; }

    // ---------------------------------------------------------------- live state

    void CollectLive(in Playfield pf)
    {
        liveOcc.Clear();
        liveThreat = 0f;
        liveCount = 0;
        foreach (Enemy e in FindObjectsOfType<Enemy>())
        {
            if (e.CompareTag("ghost") || e.health <= 0f) continue;
            Rigidbody2D rb = e.GetComponent<Rigidbody2D>();
            if (rb == null) continue;
            EnemyKind kind = KindFor(e.gameObject);
            liveThreat += kind.Threat;
            liveCount++;

            var body = new ForecastBody();
            body.Position = rb.worldCenterOfMass;
            body.Velocity = rb.velocity;
            body.Gravity = Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale;
            body.Radius = EnemyKinds.InstanceRadius(e.gameObject, kind.Radius);
            body.ApexShare = kind.ApexShare;
            body.WallRestitution = kind.WallRestitution;
            body.KickShare = kind.KickShare;
            body.StartTime = 0f;
            ThreatForecast.Add(pf, body, liveOcc);
        }
    }

    EnemyKind KindFor(GameObject go)
    {
        string tag = go.tag;
        if (kindsByTag.TryGetValue(tag, out EnemyKind kind)) return kind;
        kind = EnemyKinds.Fallback(tag);
        kindsByTag.Add(tag, kind);
        return kind;
    }

    float ThreatCap()
    {
        int i = (int)GameDifficulty.Current;
        float next = i < threatCapByLevel.Length - 1 ? threatCapByLevel[i + 1] : threatCapAfterTahma;
        return Mathf.Lerp(threatCapByLevel[i], next, GameDifficulty.Progress);
    }

    // Formation timings are authored at Medium pace and stretch or shrink with the difficulty ramp.
    static float PaceScale()
    {
        return Mathf.Clamp(GameDifficulty.SpawnDelayMultiplier, 0.5f, 1.6f);
    }

    // Game-time wait that pauses with Time.timeScale and stretches while Mint is active.
    IEnumerator WaitGame(float seconds)
    {
        float left = seconds;
        while (left > 0f || Time.timeScale <= 0f)
        {
            yield return null;
            left -= Time.deltaTime * (PowerUps.MintActive ? mintCadence : 1f);
        }
    }

    // ---------------------------------------------------------------- spawning

    GameObject SpawnUnit(EnemyKind kind, float x, int dir, int encounter, string template)
    {
        float top = Enemy_Spawner.ScreenTop();
        float y = float.IsNegativeInfinity(top) ? spawnerY : Mathf.Max(spawnerY, top + 1.5f);
        if (float.IsNegativeInfinity(y)) y = 15f;
        GameObject go = Instantiate(kind.Prefab, new Vector3(x, y, SpawnZ(x)), Quaternion.identity);
        Enemy enemy = go.GetComponent<Enemy>();
        if (enemy != null && dir != 0) enemy.launchDirection = dir;   // read in Enemy.Start, next frame
        Enemy_Spawner.PushAboveScreen(go);
        EncounterTelemetry.Spawn(kind.Prefab, x, dir, encounter, template);
        return go;
    }

    // Same depth as the nearest legacy spawner, so sprite sorting does not change.
    float SpawnZ(float x)
    {
        float z = 0f, best = float.PositiveInfinity;
        foreach (Enemy_Spawner s in spawners)
        {
            if (s == null) continue;
            float d = Mathf.Abs(s.transform.position.x - x);
            if (d < best) { best = d; z = s.transform.position.z; }
        }
        return z;
    }

    bool GhostReady()
    {
        return ghostKinds.Count > 0
            && Time.time - lastGhostTime >= ghostCooldown
            && GameObject.FindWithTag("ghost") == null
            && rng.NextDouble() < ghostChance;
    }

    void SpawnGhost()
    {
        float x = 0f;
        if (Playfield.TryCapture(view, mover, out Playfield pf))
        {
            CollectLive(pf);
            ThreatForecast.LargestGap(pf, liveOcc.Buckets[ThreatForecast.BucketCount / 2], null, scratch, out x);
            x = Mathf.Clamp(x, -2.5f, 2.5f);
        }
        lastGhostTime = Time.time;
        SpawnUnit(ghostKinds[rng.Next(ghostKinds.Count)], x, RandomSide(), encounterIndex, "ghost");
    }

    // When no formation fits, try one light enemy without bypassing either constraint.
    bool TrySpawnFallback()
    {
        EnemyKind lightest = null;
        foreach (EnemyKind k in kinds)
            if (!k.IsGhost && (lightest == null || k.Threat < lightest.Threat)) lightest = k;
        if (lightest == null || !Playfield.TryCapture(view, mover, out Playfield pf)) return false;

        pf.SpawnY = Mathf.Max(pf.SpawnY, spawnerY);
        CollectLive(pf);
        if (liveThreat + lightest.Threat > ThreatCap()) return false;

        for (int b = 0; b < ThreatForecast.BucketCount; b++)
            liveGaps[b] = ThreatForecast.LargestGap(pf, liveOcc.Buckets[b], null, scratch, out _);

        float half = Mathf.Max(0f, 0.5f * (pf.InnerRight - pf.InnerLeft) - lightest.Radius - EdgeMargin);
        var candidate = new Candidate();
        PlannedUnit best = new PlannedUnit();
        float bestScore = float.NegativeInfinity;
        for (int lane = 0; lane < 7; lane++)
        {
            for (int dir = -1; dir <= 1; dir += 2)
            {
                var unit = new PlannedUnit
                {
                    Kind = lightest,
                    X = pf.Center + (-0.9f + 0.3f * lane) * half,
                    Dir = dir,
                };
                candidate.Units.Clear();
                candidate.Units.Add(unit);
                if (!Escape(pf, candidate, pf.RequiredGap, out float score, out _) || score <= bestScore)
                    continue;
                bestScore = score;
                best = unit;
            }
        }

        if (best.Kind == null) return false;
        EncounterTelemetry.Row("FALLBACK", best.Kind.Name, best.X, best.Dir);
        SpawnUnit(best.Kind, best.X, best.Dir, encounterIndex, "fallback");
        owed -= 1f;
        return true;
    }

    IEnumerator Replay(string path)
    {
        List<EncounterTelemetry.LoggedSpawn> spawns;
        try { spawns = EncounterTelemetry.ReadSpawns(path); }
        catch (System.Exception e)
        {
            Debug.LogError("EncounterDirector: cannot read replay log " + path + ": " + e.Message);
            yield break;
        }
        Debug.LogWarning("EncounterDirector: REPLAYING " + spawns.Count + " spawns from " + path
            + " (Tools > Sugar Rush Encounters > Stop Replay to play normally)");
        foreach (EncounterTelemetry.LoggedSpawn s in spawns)
        {
            while (Time.timeSinceLevelLoad < s.Time || Time.timeScale <= 0f) yield return null;
            EnemyKind kind = null;
            foreach (EnemyKind k in kinds) if (k.Name == s.Prefab) { kind = k; break; }
            if (kind == null) { Debug.LogWarning("Replay: unknown prefab " + s.Prefab); continue; }
            SpawnUnit(kind, s.X, s.Dir, -1, "replay");
        }
    }

    // ---------------------------------------------------------------- metrics

    IEnumerator Sampler()
    {
        var wait = new WaitForSeconds(metricInterval);
        while (true)
        {
            yield return wait;
            if (view == null || !view.gameObject.activeInHierarchy) continue;
            if (!Playfield.TryCapture(view, mover, out Playfield pf)) continue;
            CollectLive(pf);
            // Usable escape now: a wide-enough gap in each of the next three slices (0.75 s).
            float gap = float.PositiveInfinity;
            for (int b = 0; b < 3; b++)
                gap = Mathf.Min(gap, ThreatForecast.LargestGap(pf, liveOcc.Buckets[b], null, scratch, out float unusedCenter));
            EncounterTelemetry.Sample(liveCount, liveThreat, gap, gap >= pf.RequiredGap);
        }
    }
}
