using System.Collections.Generic;
using UnityEngine;

// What the director knows about one enemy prefab: its role, its threat, and the numbers
// the forecast needs to predict its path.
public sealed class EnemyKind
{
    public GameObject Prefab;
    public string Name;
    public string Tag;
    public bool IsGhost;
    public EncounterRole Role;
    public float SelfThreat;
    public float Threat;            // self + discounted children it leaves on death
    public float Radius;            // half of the collider diagonal (covers any rotation)
    public float ApexShare;
    public float WallRestitution;
    public float KickShare;
    public float LaunchVx;          // launch speed per unit of GameDifficulty.Speed
    public float LaunchVy;

    public char Letter
    {
        get
        {
            if (IsGhost) return 'G';
            return Role == EncounterRole.Light ? 'S' : Role == EncounterRole.Medium ? 'B' : 'R';
        }
    }
}

public static class EnemyKinds
{
    // Children only appear if the player destroys the parent, and they appear one wave later,
    // so they count for half of their own threat.
    public const float SplitDiscount = 0.5f;

    // Floor-bounce model of the current main branch (Enemy.BounceCanOffFloor and Enemy_Bounce).
    // When tune-enemy-floor-bounce is merged, change these three to 0.75f, 0.75f and 0.075f.
    public const float CanApexShare = 0.5f;        // cans: apex at half of the play height
    public const float BouncerApexShare = 1.0f;    // sugar: keeps its speed, capped just under the camera top
    public const float DefaultKickShare = 0f;      // main has no sideways kick

    // Enemy.Start pushes with AddForce(new Vector2(9.8f * 25f * dir, 9.8f * 50f) * GameDifficulty.Speed)
    // in the default ForceMode2D.Force, i.e. for one physics step.
    const float LaunchForceX = 9.8f * 25f;
    const float LaunchForceY = 9.8f * 50f;

    public static EnemyKind Build(GameObject prefab)
    {
        var kind = new EnemyKind();
        kind.Prefab = prefab;
        kind.Name = prefab.name;
        kind.Tag = prefab.tag;
        kind.IsGhost = prefab.CompareTag("ghost");

        DefaultsForTag(kind.Tag, out kind.Role, out kind.SelfThreat);

        bool arcadeBounce = prefab.GetComponent<Enemy_Bounce>() != null;
        kind.ApexShare = arcadeBounce ? BouncerApexShare : CanApexShare;
        kind.WallRestitution = arcadeBounce ? 1f : MaterialBounciness(prefab);
        kind.KickShare = DefaultKickShare;

        EncounterProfile profile = prefab.GetComponent<EncounterProfile>();
        if (profile != null)
        {
            kind.Role = profile.role;
            kind.SelfThreat = profile.selfThreat;
            if (profile.apexShare >= 0f) kind.ApexShare = profile.apexShare;
            if (profile.wallRestitution >= 0f) kind.WallRestitution = Mathf.Clamp01(profile.wallRestitution);
            if (profile.kickShare >= 0f) kind.KickShare = profile.kickShare;
        }

        kind.Radius = PrefabRadius(prefab);
        Rigidbody2D rb = prefab.GetComponent<Rigidbody2D>();
        float mass = rb != null ? Mathf.Max(0.0001f, rb.mass) : 1f;
        kind.LaunchVx = LaunchForceX * Time.fixedDeltaTime / mass;
        kind.LaunchVy = LaunchForceY * Time.fixedDeltaTime / mass;
        kind.Threat = kind.IsGhost ? 0f : EffectiveThreat(prefab, 0);
        return kind;
    }

    static void DefaultsForTag(string tag, out EncounterRole role, out float selfThreat)
    {
        switch (tag)
        {
            case "Enemy1": role = EncounterRole.Light; selfThreat = 1.0f; break;   // sugar cube, 2 hits, fast sideways
            case "Enemy2": role = EncounterRole.Medium; selfThreat = 1.5f; break;  // black can, 3 hits
            case "Enemy3": role = EncounterRole.Heavy; selfThreat = 2.0f; break;   // red can, 4 hits
            default: role = EncounterRole.Medium; selfThreat = 1.5f; break;
        }
    }

    static float SelfThreatOf(GameObject prefab)
    {
        EncounterProfile profile = prefab.GetComponent<EncounterProfile>();
        if (profile != null) return profile.selfThreat;
        DefaultsForTag(prefab.tag, out EncounterRole unusedRole, out float self);
        return self;
    }

    // Self threat plus the discounted threat of whatever Enemy.NextModel spawns on death.
    // Verified in the prefabs on main: red can -> 2 black cans -> 2 sugar cubes each -> 1 coin each.
    static float EffectiveThreat(GameObject prefab, int depth)
    {
        float threat = SelfThreatOf(prefab);
        Enemy enemy = prefab.GetComponent<Enemy>();
        if (enemy == null || depth >= 4) return threat;
        GameObject child = enemy.NextModel;
        if (child == null || child.GetComponent<Enemy>() == null || child.CompareTag("ghost")) return threat;
        if (!child.tag.StartsWith("Enemy")) return threat;
        return threat + SplitDiscount * enemy.DeathSpawnCount * EffectiveThreat(child, depth + 1);
    }

    static float MaterialBounciness(GameObject prefab)
    {
        float best = 0f;
        foreach (Collider2D c in prefab.GetComponents<Collider2D>())
            if (!c.isTrigger && c.sharedMaterial != null) best = Mathf.Max(best, c.sharedMaterial.bounciness);
        return Mathf.Clamp01(best);
    }

    // Prefab colliders have no world bounds yet, so use the box size and the root scale.
    static float PrefabRadius(GameObject prefab)
    {
        float radius = 0f;
        Vector3 s = prefab.transform.localScale;
        Vector2 scale = new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y));
        foreach (BoxCollider2D box in prefab.GetComponents<BoxCollider2D>())
            radius = Mathf.Max(radius, 0.5f * Vector2.Scale(box.size, scale).magnitude);
        return radius > 0f ? radius : 0.5f;
    }

    // Same measure for a live instance (uses its current scale).
    public static float InstanceRadius(GameObject go, float fallback)
    {
        float radius = 0f;
        Vector3 s = go.transform.lossyScale;
        Vector2 scale = new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y));
        foreach (BoxCollider2D box in go.GetComponents<BoxCollider2D>())
            radius = Mathf.Max(radius, 0.5f * Vector2.Scale(box.size, scale).magnitude);
        return radius > 0f ? radius : fallback;
    }

    public static char LetterForTag(string tag)
    {
        switch (tag)
        {
            case "Enemy1": return 'S';
            case "Enemy2": return 'B';
            case "Enemy3": return 'R';
            case "ghost": return 'G';
            default: return '?';
        }
    }

    public static EnemyKind Fallback(string tag)
    {
        var kind = new EnemyKind();
        kind.Name = tag;
        kind.Tag = tag;
        DefaultsForTag(tag, out kind.Role, out kind.SelfThreat);
        kind.Threat = kind.SelfThreat;
        kind.Radius = 0.8f;
        kind.ApexShare = CanApexShare;
        kind.WallRestitution = 0.6f;
        kind.KickShare = DefaultKickShare;
        return kind;
    }

    public static Dictionary<string, EnemyKind> ByTag(List<EnemyKind> kinds)
    {
        var map = new Dictionary<string, EnemyKind>();
        foreach (EnemyKind k in kinds)
            if (!map.ContainsKey(k.Tag)) map.Add(k.Tag, k);
        return map;
    }
}
