using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Act I, Level 4: "The Gravity Core"
///
/// High-G vs Zero-G. High-G: heavy gravity, barely jump. Zero-G: no gravity, float forever.
/// Complex Echo + Tether + Pressure Plate combos.
/// Architect Logs 004 and 005 (the final transmissions).
/// This is the FINAL LEVEL — triggers the ending system on exit.
///
/// 12 Shards.
/// </summary>
public partial class Level_Chamber3 : LevelBase
{
    protected override Vector2 StartSpawn => new Vector2(24, 128);
    protected override string  LevelName  => "Act I — The Gravity Core";
    protected override bool    IsFinalLevel => true;   // triggers EndingManager

    protected override void BuildLevel()
    {
        // ── Bounding walls ────────────────────────────────────────────────────
        Wall(-8,  0, 200);
        Wall(640, 0, 200);

        // ── Starting floor (shared) ───────────────────────────────────────────
        Floor(0, 80);

        // ── Death pit ─────────────────────────────────────────────────────────
        DeathPit(0, 640);

        // ── Section 1: High-G zone (heavy gravity, short hops) ───────────────
        // Platforms are close together because the player can barely jump
        HighGPlatform( 96, 152, 40);   // Step 1 — very close (High-G = low jump)
        HighGPlatform(152, 144, 40);   // Step 2
        HighGPlatform(208, 136, 40);   // Step 3
        HighGPlatform(264, 128, 40);   // Step 4 — reaches the realm shift zone

        // High-G spike danger underfoot
        PlaceHazard(120, 168, 32, 8, Hazard.HazardType.Spikes, RealmType.HighG);
        PlaceHazard(176, 168, 32, 8, Hazard.HazardType.Spikes, RealmType.HighG);

        // ── Realm transition: shift to Zero-G here ────────────────────────────
        Hint(264, 80, "Shift to Zero-G here —\nno gravity, full momentum!", 0.9f, 0.7f, 0.3f);

        // ── Section 2: Zero-G platforms (spread far apart — player floats) ────
        ZeroGPlatform(320, 120, 48);   // Launch pad into Zero-G section
        ZeroGPlatform(420,  80, 48);   // Far above — reachable because ZeroG=no gravity
        ZeroGPlatform(510,  48, 48);   // Even higher
        ZeroGPlatform(580,  20, 48);   // Near exit

        // Bonus: secret High-G platform below the Zero-G path (hard to reach)
        HighGPlatform(380, 148, 40);

        // ── Echo + Pressure Plate puzzle ──────────────────────────────────────
        // A High-G plate at (344, 148) must be held to reveal a Zero-G bridge (400-480 y=64)
        BuildGravityPuzzle();

        // ── Moving Zero-G platform ────────────────────────────────────────────
        MovingGridPlatform(490, 44, 36,
            MovingPlatform.Axis.Horizontal, 28f, 18f);

        // ── Glitch Zone — forces shift back to High-G (danger!) ───────────────
        PlaceGlitchZone(420, 68, 44, 20, 6f, RealmType.HighG);

        // ── Cooldown zone after the glitch zone ───────────────────────────────
        PlaceCooldownZone(510, 36, 40, 14);

        // ── Enemies ───────────────────────────────────────────────────────────
        SpawnEnemy( 48, 144, 32f, 0);            // Shared start guard
        SpawnEnemy(200, 118, 48f, 0, true);      // Purple patrol (heavy gravity area)

        // ── Shards (12 total) ─────────────────────────────────────────────────
        PlaceShard( 48, 110);
        PlaceShard( 96, 134, true, RealmType.HighG);
        PlaceShard(152, 126, true, RealmType.HighG);
        PlaceShard(208, 118, true, RealmType.HighG);
        PlaceShard(320, 102);
        PlaceShard(380, 130, true, RealmType.HighG);   // secret below
        PlaceShard(420,  62, true, RealmType.ZeroG);
        PlaceShard(440,  36, true, RealmType.ZeroG);   // on the puzzle bridge
        PlaceShard(510,  30, true, RealmType.ZeroG);
        PlaceShard(580,   2, true, RealmType.ZeroG);
        // Hidden: must tether an enemy to reach
        PlaceShard(264, 110);
        PlaceShard(600, -10);   // above screen — requires Zero-G momentum launch

        // ── Architect's Logs ──────────────────────────────────────────────────
        ArchitectLog(430, 62,
            "ARCHITECT LOG 004\n\nKaelen.\nIf you are reading this — you are the one.\n\n" +
            "The ship's core can re-anchor the Spire.\n" +
            "But the choice of WHICH realm survives...\nis yours.\n\n— Theron Vael (Final transmission)",
            4);

        ArchitectLog(565, 2,
            "ARCHITECT LOG 005\n\n[CORRUPTED]\n\n...I built the Echo mechanic as a gift.\n" +
            "Death should not be an ending.\n\nIt should be a tool.\n\n" +
            "Use your deaths well, Kaelen.\nAll of them led here.\n\n— Theron Vael",
            5);

        // ── Exit ──────────────────────────────────────────────────────────────
        Exit(624, 4);

        // ── Hints ─────────────────────────────────────────────────────────────
        Hint( 36,  90, "High-G zone: gravity × 2.5\nShort hops only. Stay close to platforms.",
              1.0f, 0.3f, 0.3f);
        Hint(298,  72, "Zero-G: no gravity.\nPush off a wall to steer!", 0.8f, 0.8f, 1.0f);
        Hint(346, 114, "Die here in High-G.\nYour Echo holds the plate → bridge appears!",
              0.9f, 0.7f, 0.3f);
        Hint(405,  28, "⚡ GLITCH ZONE above.\nYou will slam back into High-G. Tether something!",
              1.0f, 0.2f, 0.8f);
    }

    private void BuildGravityPuzzle()
    {
        // Zero-G bridge (hidden until High-G plate is pressed with Echo weight)
        var bridge = new StaticBody2D
        {
            Name           = "GravityBridge",
            Position       = new Vector2(450, 64),
            CollisionLayer = 6, // ZeroG layer
            CollisionMask  = 0,
            Visible        = false,
        };
        bridge.AddToGroup("realm_zerog");
        bridge.Modulate = new Color(1f, 1f, 1f, 0f);

        var bcs = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(80, 16) }
        };
        bridge.AddChild(bcs);

        var bvis = new ColorRect
        {
            Size     = new Vector2(80, 16),
            Position = new Vector2(-40, -8),
            Color    = ColZeroG,
        };
        bridge.AddChild(bvis);
        AddChild(bridge);

        // TriggerMechanism
        var trigger = new TriggerMechanism
        {
            Name           = "GravityTrigger",
            InvertBehavior = false,
            OneTimeUse     = false,
        };
        AddChild(trigger);
        trigger.Set("TargetPath", trigger.GetPathTo(bridge));

        // Pressure plate (High-G platform — heavy zone, player must die to leave Echo)
        var plate = new PressurePlate
        {
            PlateSize   = new Vector2(24, 6),
            TriggerPath = new NodePath("../GravityTrigger"),
        };
        plate.Position = new Vector2(344, 148);
        AddChild(plate);
    }
}
