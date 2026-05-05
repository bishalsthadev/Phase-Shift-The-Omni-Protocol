using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Act I, Level 2: "The Marble Vault"
///
/// Growth vs Grid. Teaches Echo puzzles and pressure plate mechanics.
/// A Grid pressure plate holds open a Growth bridge.
/// Player must die in Grid realm to create an Echo that holds the plate.
///
/// 12 Shards — 6 on Growth path, 6 on Grid path.
/// </summary>
public partial class Level_Chamber1 : LevelBase
{
    protected override Vector2 StartSpawn => new Vector2(24, 128);
    protected override string  LevelName  => "Act I — The Marble Vault";

    protected override void BuildLevel()
    {
        // ── Bounding walls ────────────────────────────────────────────────────
        Wall(-8,  0, 200);
        Wall(640, 0, 200);

        // ── Starting floor ────────────────────────────────────────────────────
        Floor(0, 80);

        // ── Death pit ─────────────────────────────────────────────────────────
        DeathPit(0, 640);

        // ── Section 1: Growth path (left side) ───────────────────────────────
        GrowthPlatform(128, 140, 56);
        GrowthPlatform(208, 124, 56);

        // ── Section 1: Grid path (parallel) ──────────────────────────────────
        GridPlatform(128, 108, 56);    // Grid platform above growth one
        GridPlatform(208,  92, 56);    // Grid platform 2

        // ── Section 2: Echo puzzle zone ───────────────────────────────────────
        // The Growth bridge (300-380 y=132) is controlled by a TriggerMechanism.
        // A Grid pressure plate (at 290, 116) must be held to keep it open.
        // Player must die in Grid realm here so their Echo holds the plate.

        GridPlatform(272, 124, 48);    // Platform with the pressure plate on it

        // The pressure plate + trigger bridge is built inline below
        BuildEchoPuzzle();

        // ── Section 3: Upper Growth platforms ─────────────────────────────────
        GrowthPlatform(400, 120, 56);
        GrowthPlatform(480, 104, 56);
        GridPlatform  (560,  88, 56);

        // ── Moving shared platform ─────────────────────────────────────────────
        MovingSharedPlatform(520, 88, 32, MovingPlatform.Axis.Vertical, 20f, 22f);

        // ── Enemies ───────────────────────────────────────────────────────────
        SpawnEnemy( 48, 144, 32f, 1);         // Growth-only guard
        SpawnEnemy(208, 106, 40f, 2, true);   // Grid-only purple slime

        // ── Shards (12 total) ─────────────────────────────────────────────────
        // Growth path
        PlaceShard( 48, 110);
        PlaceShard(128, 122);
        PlaceShard(208, 106);
        PlaceShard(400, 102);
        PlaceShard(480,  86);
        // Grid path (realm-gated)
        PlaceShard(128,  90, true, RealmType.Grid);
        PlaceShard(208,  74, true, RealmType.Grid);
        PlaceShard(272, 106, true, RealmType.Grid);
        PlaceShard(560,  70, true, RealmType.Grid);
        // Shared / open shards
        PlaceShard(340, 106);   // on the puzzle bridge
        PlaceShard(520,  68);   // near moving platform
        PlaceShard(590,  38);   // near exit

        // ── Architect's Log ───────────────────────────────────────────────────
        ArchitectLog(440, 102,
            "ARCHITECT LOG 002\n\nBoth realms are REAL —\nparallel states of the same matter.\n\n" +
            "The Anchor kept them from occupying\nthe same space.\n" +
            "Without it, one will consume the other.\n\n— Theron Vael",
            2);

        // ── Exit ──────────────────────────────────────────────────────────────
        Exit(620, 72);

        // ── Hints ─────────────────────────────────────────────────────────────
        Hint( 90,  76, "Two paths — Growth (green)\nand Grid (cyan). Both are real.",
              0.6f, 1.0f, 0.6f);
        Hint(255,  68, "Die in Grid realm here.\nYour Echo will hold the plate!",
              0.2f, 0.85f, 1.0f);
        Hint(385,  78, "Echo held the bridge open.\nThe dead open doors for the living.",
              0.9f, 0.7f, 0.3f);
    }

    private void BuildEchoPuzzle()
    {
        // The "bridge" — a Growth platform that starts HIDDEN, revealed when plate pressed
        // We build a TriggerMechanism target: a Growth platform at 340, 132, w=80
        var bridgePlatform = new StaticBody2D
        {
            Name           = "EchoBridge",
            Position       = new Vector2(340, 132),
            CollisionLayer = 1, // Growth layer
            CollisionMask  = 0,
            Visible        = false, // Starts hidden (TriggerMechanism will show it)
        };
        bridgePlatform.AddToGroup("realm_growth");
        bridgePlatform.Modulate = new Color(1f, 1f, 1f, 0f);

        var bcs = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(80, 16) }
        };
        bridgePlatform.AddChild(bcs);

        var bvis = new ColorRect
        {
            Size     = new Vector2(80, 16),
            Position = new Vector2(-40, -8),
            Color    = ColGrowth,
        };
        bridgePlatform.AddChild(bvis);
        AddChild(bridgePlatform);

        // TriggerMechanism controlling the bridge (normal behavior: activate = visible)
        var trigger = new TriggerMechanism
        {
            Name           = "BridgeTrigger",
            InvertBehavior = false,
            OneTimeUse     = false,
        };
        AddChild(trigger);
        // Link target after both are in tree
        trigger.Set("TargetPath", trigger.GetPathTo(bridgePlatform));

        // Pressure plate sitting on the Grid platform at x=290, y=116
        var plate = new PressurePlate
        {
            PlateSize    = new Vector2(24, 6),
            TriggerPath  = new NodePath("../BridgeTrigger"),
        };
        plate.Position = new Vector2(290, 116);
        AddChild(plate);
    }
}
