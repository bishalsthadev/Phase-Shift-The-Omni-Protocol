using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Act I, Level 3: "The Thermal Flux Corridor"
///
/// Forge vs Tundra. Lava hazards (Forge) become ice ledges (Tundra).
/// GlitchTimerZones force realm shifts mid-jump.
/// Drone 0-R10N appears for the first time.
/// Tether an enemy over a lava pit to kill it.
///
/// 12 Shards.
/// </summary>
public partial class Level_Chamber2 : LevelBase
{
    protected override Vector2 StartSpawn => new Vector2(24, 128);
    protected override string  LevelName  => "Act I — The Thermal Flux Corridor";

    protected override void BuildLevel()
    {
        // ── Bounding walls ────────────────────────────────────────────────────
        Wall(-8,  0, 200);
        Wall(640, 0, 200);

        // ── Starting floor (shared) ───────────────────────────────────────────
        Floor(0, 80);

        // ── Death pit ─────────────────────────────────────────────────────────
        DeathPit(0, 640);

        // ── Drone companion ───────────────────────────────────────────────────
        PlaceDrone(80, 100);

        // ── Section 1: Forge realm path ───────────────────────────────────────
        ForgePlatform(128, 140, 56);
        ForgePlatform(208, 124, 56);

        // Lava hazard in the pit below (Forge realm) — becomes ice ledge in Tundra
        PlaceHazard(168, 168, 48, 8, Hazard.HazardType.Lava, RealmType.Forge);
        PlaceHazard(248, 168, 48, 8, Hazard.HazardType.Lava, RealmType.Forge);

        // ── Section 2: Tundra path (ice ledges) ───────────────────────────────
        TundraPlatform(288, 124, 56);   // slippery — friction 0.3
        TundraPlatform(368, 108, 56);

        // ── Glitch Timer Zone — forces shift from Tundra → Forge mid-section ──
        PlaceGlitchZone(290, 112, 50, 20, 4f, RealmType.Forge);

        // ── Section 3: Alternating Forge/Tundra climb ────────────────────────
        ForgePlatform (440, 96,  48);
        TundraPlatform(510, 80,  48);
        ForgePlatform (570, 64,  48);

        // Spike hazard at the narrow passage
        PlaceHazard(450, 120, 32, 8, Hazard.HazardType.Spikes, RealmType.Forge);

        // Laser hazard blocking Tundra path — must time your crossing
        PlaceHazard(518, 96, 8, 24, Hazard.HazardType.Laser, RealmType.Tundra);

        // ── Cooldown zone (helps player after the forced shift) ───────────────
        PlaceCooldownZone(410, 100, 32, 16);

        // ── Moving Forge platform ─────────────────────────────────────────────
        MovingForgePlatform(540, 60, 36, MovingPlatform.Axis.Vertical, 18f, 28f);

        // ── Enemies ───────────────────────────────────────────────────────────
        SpawnEnemy( 48, 144, 28f, 0);           // Shared guard at start
        SpawnEnemy(208, 106, 44f, 1);           // Forge-only patrol (Growth layer 1 = Forge for enemies)
        // Note: enemy RealmLayer 1 was Growth in old system; these enemies just patrol
        // in their placed position and use tether for interesting combat

        // ── Shards (12 total) ─────────────────────────────────────────────────
        PlaceShard( 48, 110);
        PlaceShard(128, 122);
        PlaceShard(208, 106);
        PlaceShard(288, 106, true, RealmType.Tundra);  // icy ledge shard
        PlaceShard(368,  90, true, RealmType.Tundra);
        PlaceShard(440,  78);
        PlaceShard(510,  62, true, RealmType.Tundra);
        PlaceShard(570,  46);
        // Bonus shards requiring tether / risky jump
        PlaceShard(168, 148, true, RealmType.Tundra);  // on the ice ledge in Tundra
        PlaceShard(248, 148, true, RealmType.Tundra);
        PlaceShard(450, 100);
        PlaceShard(600,  20);

        // ── Architect's Log ───────────────────────────────────────────────────
        ArchitectLog(370, 90,
            "ARCHITECT LOG 003\n\nI have isolated the deletion vector.\n\n" +
            "To save one realm, I must erase the other.\n" +
            "But which is truly 'real'?\n\n" +
            "The lava knows. The ice remembers.\n\nThey are the same fire.\n\n— Theron Vael",
            3);

        // ── Exit ──────────────────────────────────────────────────────────────
        Exit(620, 48);

        // ── Hints ─────────────────────────────────────────────────────────────
        Hint( 36,  90, "UNIT 0-R10N will follow you.\nIt has... opinions about your deaths.",
              0.3f, 0.9f, 0.8f);
        Hint(140,  82, "Forge realm: LAVA below.\nShift to Tundra — lava becomes ice!",
              1.0f, 0.5f, 0.1f);
        Hint(275,  66, "⚡ GLITCH ZONE — you will be\nforce-shifted. Time your jump!",
              1.0f, 0.2f, 0.8f);
        Hint(415,  58, "R — Tether that enemy.\nDrag it into the lava.", 0.9f, 0.5f, 1.0f);
    }
}
