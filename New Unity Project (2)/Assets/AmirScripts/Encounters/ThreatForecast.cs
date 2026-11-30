using System.Collections.Generic;
using UnityEngine;

// The play area as the forecast sees it, captured once per decision.
public struct Playfield
{
    public float InnerLeft, InnerRight;   // inner faces of LeftWall / RightWall
    public float FloorTop;                // top of Ground
    public float CameraTop;
    public float BandTop;                 // top of the player's hitbox: enemies below this line can hit the bottle
    public float PlayerX, PlayerWidth;
    public float PlayerMinX, PlayerMaxX;  // Harkat clamp for the bottle's centre
    public float SpawnY;

    public float PlayHeight { get { return Mathf.Max(2f, CameraTop - FloorTop); } }
    public float Center { get { return 0.5f * (InnerLeft + InnerRight); } }
    public float RequiredGap { get { return PlayerWidth + 2f * ThreatForecast.GapPadding; } }

    public static bool TryCapture(DooghSkinView view, Harkat mover, out Playfield pf)
    {
        pf = new Playfield();
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return false;

        float camX = cam.transform.position.x, camY = cam.transform.position.y;
        float halfW = cam.orthographicSize * cam.aspect;
        pf.CameraTop = camY + cam.orthographicSize;
        pf.InnerLeft = TagBounds("LeftWall", out Bounds l) ? l.max.x : camX - halfW;
        pf.InnerRight = TagBounds("RightWall", out Bounds r) ? r.min.x : camX + halfW;
        pf.FloorTop = TagBounds("Ground", out Bounds g) ? g.max.y : camY - cam.orthographicSize;
        pf.SpawnY = Enemy_Spawner.ScreenTop() + 1.5f;

        pf.PlayerMinX = mover != null ? mover.minX : -3.8f;
        pf.PlayerMaxX = mover != null ? mover.maxX : 3.8f;

        Collider2D hitbox = view != null ? view.BodyHitbox : null;
        if (hitbox != null && hitbox.enabled && hitbox.gameObject.activeInHierarchy)
        {
            Bounds b = hitbox.bounds;
            pf.BandTop = b.max.y;
            pf.PlayerX = b.center.x;
            pf.PlayerWidth = Mathf.Max(0.3f, b.size.x);
        }
        else
        {
            // Player hidden (lost / reviving): use the scene's Shooter height and a typical width.
            pf.BandTop = pf.FloorTop + 2f;
            pf.PlayerX = 0f;
            pf.PlayerWidth = 0.8f;
        }
        return pf.InnerRight > pf.InnerLeft;
    }

    static bool TagBounds(string tag, out Bounds bounds)
    {
        bounds = new Bounds();
        GameObject go = GameObject.FindWithTag(tag);
        if (go == null) return false;
        Collider2D c = go.GetComponent<Collider2D>();
        if (c == null) return false;
        bounds = c.bounds;
        return true;
    }
}

// One body to forecast: a live enemy, or a planned arrival that starts later.
public struct ForecastBody
{
    public Vector2 Position, Velocity;
    public float Gravity;          // positive, already includes gravityScale (and Mint)
    public float Radius;
    public float ApexShare, WallRestitution, KickShare;
    public float StartTime;        // seconds from now; 0 for live bodies
}

// Which horizontal spans are blocked at the player's height, per time bucket.
public sealed class Occupancy
{
    public readonly List<Vector2>[] Buckets;

    public Occupancy()
    {
        Buckets = new List<Vector2>[ThreatForecast.BucketCount];
        for (int i = 0; i < Buckets.Length; i++) Buckets[i] = new List<Vector2>(32);
    }

    public void Clear()
    {
        for (int i = 0; i < Buckets.Length; i++) Buckets[i].Clear();
    }
}

// Approximate kinematic forecast. It ignores collisions between enemies, rotation,
// bullets, deaths and the children they spawn, Mint starting or ending inside the horizon,
// and how fast a finger can actually move. It is a screening heuristic, not physics replay.
public static class ThreatForecast
{
    public const float Step = 0.05f;
    public const float Horizon = 5f;
    public const float BucketSeconds = 0.25f;
    public const int BucketCount = 20;          // Horizon / BucketSeconds
    public const float BodyPadding = 0.1f;
    public const float GapPadding = 0.12f;
    public const float MaxSpread = 1.5f;

    static readonly Comparison SortByStart = new Comparison();

    public static void Add(in Playfield pf, in ForecastBody b, Occupancy occ)
    {
        float h = pf.PlayHeight;
        Vector2 p = b.Position, v = b.Velocity;
        float g = Mathf.Max(0f, b.Gravity), r = b.Radius;
        bool bounced = false;
        float bounceTime = 0f, kickSpeed = 0f;

        int steps = Mathf.CeilToInt((Horizon - b.StartTime) / Step);
        for (int s = 0; s < steps; s++)
        {
            float t = b.StartTime + s * Step;
            v.y -= g * Step;
            p += v * Step;

            if (p.x - r < pf.InnerLeft) { p.x = pf.InnerLeft + r; v.x = Mathf.Abs(v.x) * b.WallRestitution; }
            else if (p.x + r > pf.InnerRight) { p.x = pf.InnerRight - r; v.x = -Mathf.Abs(v.x) * b.WallRestitution; }

            if (p.y - r < pf.FloorTop && v.y < 0f)
            {
                p.y = pf.FloorTop + r;
                float apex = pf.FloorTop + b.ApexShare * h - r;
                v.y = Mathf.Sqrt(2f * g * Mathf.Max(0f, apex - p.y));
                if (!bounced) { bounced = true; bounceTime = t; kickSpeed = b.KickShare * v.y; }
            }

            if (p.y - r > pf.BandTop) continue;
            float spread = bounced ? Mathf.Min(MaxSpread, kickSpeed * (t - bounceTime)) : 0f;
            float half = r + BodyPadding + spread;
            int i = (int)(t / BucketSeconds);
            if (i >= 0 && i < BucketCount) occ.Buckets[i].Add(new Vector2(p.x - half, p.x + half));
        }
    }

    // Widest free span (inside the walls, reachable by the bottle) left by the union of two interval lists.
    public static float LargestGap(in Playfield pf, List<Vector2> a, List<Vector2> b, List<Vector2> scratch, out float center)
    {
        scratch.Clear();
        if (a != null) scratch.AddRange(a);
        if (b != null) scratch.AddRange(b);
        scratch.Sort(SortByStart);

        float lo = Mathf.Max(pf.InnerLeft, pf.PlayerMinX - 0.5f * pf.PlayerWidth);
        float hi = Mathf.Min(pf.InnerRight, pf.PlayerMaxX + 0.5f * pf.PlayerWidth);
        float cursor = lo, best = 0f;
        center = 0.5f * (lo + hi);
        for (int i = 0; i < scratch.Count && cursor < hi; i++)
        {
            Vector2 span = scratch[i];
            if (span.y <= cursor) continue;
            if (span.x > cursor)
            {
                float end = Mathf.Min(span.x, hi);
                if (end - cursor > best) { best = end - cursor; center = 0.5f * (cursor + end); }
            }
            cursor = Mathf.Max(cursor, span.y);
        }
        if (hi - cursor > best) { best = hi - cursor; center = 0.5f * (cursor + hi); }
        return Mathf.Max(0f, best);
    }

    sealed class Comparison : IComparer<Vector2>
    {
        public int Compare(Vector2 x, Vector2 y) { return x.x.CompareTo(y.x); }
    }
}
