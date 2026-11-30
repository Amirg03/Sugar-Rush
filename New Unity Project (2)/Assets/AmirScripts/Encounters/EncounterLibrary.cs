using System.Collections.Generic;

public enum EncounterPhase { Build = 0, Peak = 1, Release = 2 }

// Initial horizontal direction of an arrival (Enemy.launchDirection).
public enum LaunchSide { Random = 0, Right = 1, Left = 2, Inward = 3, Outward = 4 }

public struct UnitSpec
{
    public EncounterRole Role;
    public float Lane;      // -1 = left wall, +1 = right wall (relative to the template anchor)
    public float Offset;    // seconds after the first arrival, at Medium pace
    public LaunchSide Side;

    public UnitSpec(EncounterRole role, float lane, float offset, LaunchSide side)
    {
        Role = role; Lane = lane; Offset = offset; Side = side;
    }
}

// One authored arrival formation. The director tries every variant
// (mirror x anchor x omitted unit) and scores the ones that pass the hard constraints.
public sealed class EncounterTemplate
{
    public string Id;
    public EncounterPhase Phase;
    public float MinProgress;          // GameDifficulty.Progress needed before it may appear
    public bool Mirrorable;
    public bool OmitOne;               // variants that leave out one unit (the "gap" of a comb)
    public bool NeedsPressure;         // only when the screen is already at least half full
    public float ExtraRest;            // added quiet time after the encounter, seconds at Medium pace
    public float[] Anchors = { 0f };
    public UnitSpec[] Units = new UnitSpec[0];
}

public static class EncounterLibrary
{
    const EncounterRole L = EncounterRole.Light;
    const EncounterRole M = EncounterRole.Medium;
    const EncounterRole H = EncounterRole.Heavy;

    // Intensity cycle: two build-ups, one peak, one release, repeat.
    public static readonly EncounterPhase[] Cycle =
    {
        EncounterPhase.Build, EncounterPhase.Build, EncounterPhase.Peak, EncounterPhase.Release
    };

    public static List<EncounterTemplate> CreateDefault()
    {
        return new List<EncounterTemplate>
        {
            // Sugar cubes sweep across the screen one after another, with one lane left out.
            new EncounterTemplate
            {
                Id = "comb", Phase = EncounterPhase.Build, Mirrorable = true, OmitOne = true,
                Units = new[]
                {
                    new UnitSpec(L, -0.85f, 0.00f, LaunchSide.Random),
                    new UnitSpec(L, -0.30f, 0.30f, LaunchSide.Random),
                    new UnitSpec(L,  0.30f, 0.60f, LaunchSide.Random),
                    new UnitSpec(L,  0.85f, 0.90f, LaunchSide.Random),
                }
            },
            // Light, medium, light arriving left to right, all moving the same way.
            new EncounterTemplate
            {
                Id = "staircase", Phase = EncounterPhase.Build, Mirrorable = true,
                Units = new[]
                {
                    new UnitSpec(L, -0.80f, 0.00f, LaunchSide.Right),
                    new UnitSpec(M,  0.00f, 0.55f, LaunchSide.Right),
                    new UnitSpec(L,  0.80f, 1.10f, LaunchSide.Right),
                }
            },
            // Two sugar cubes from opposite walls whose paths cross in the middle.
            new EncounterTemplate
            {
                Id = "crossfire", Phase = EncounterPhase.Build,
                Units = new[]
                {
                    new UnitSpec(L, -0.70f, 0.00f, LaunchSide.Inward),
                    new UnitSpec(L,  0.70f, 0.00f, LaunchSide.Inward),
                }
            },
            // Two black cans from both walls moving toward the centre.
            new EncounterTemplate
            {
                Id = "pincer", Phase = EncounterPhase.Peak,
                Units = new[]
                {
                    new UnitSpec(M, -0.95f, 0.00f, LaunchSide.Inward),
                    new UnitSpec(M,  0.95f, 0.15f, LaunchSide.Inward),
                }
            },
            // A red can with two sugar escorts peeling away from it.
            new EncounterTemplate
            {
                Id = "escort", Phase = EncounterPhase.Peak, MinProgress = 0.1f,
                Anchors = new[] { -0.35f, 0f, 0.35f },
                Units = new[]
                {
                    new UnitSpec(H,  0.00f, 0.00f, LaunchSide.Random),
                    new UnitSpec(L, -0.55f, 0.80f, LaunchSide.Outward),
                    new UnitSpec(L,  0.55f, 0.80f, LaunchSide.Outward),
                }
            },
            // Red then black down one side, both drifting inward.
            new EncounterTemplate
            {
                Id = "heavy_flank", Phase = EncounterPhase.Peak, MinProgress = 0.25f, Mirrorable = true,
                Units = new[]
                {
                    new UnitSpec(H, -0.80f, 0.00f, LaunchSide.Inward),
                    new UnitSpec(M, -0.35f, 1.20f, LaunchSide.Inward),
                }
            },
            // One sugar cube, then extra quiet time.
            new EncounterTemplate
            {
                Id = "breather", Phase = EncounterPhase.Release, ExtraRest = 1.5f,
                Anchors = new[] { -0.7f, 0f, 0.7f },
                Units = new[] { new UnitSpec(L, 0f, 0f, LaunchSide.Random) }
            },
            // Nothing new while the screen is busy; the pacing debt is paid back later.
            new EncounterTemplate
            {
                Id = "lull", Phase = EncounterPhase.Release, NeedsPressure = true, ExtraRest = 2.5f,
            },
        };
    }
}
