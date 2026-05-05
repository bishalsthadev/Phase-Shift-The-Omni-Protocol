using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Act I, Level 1: "The Shattered Anchor"
///
/// World design: ground-based corridor. The player walks on solid ground (y=160).
/// Obstacles are:
///   - GAPS  — sections of missing floor. Filled by a realm-specific ground bridge.
///   - WALLS — tall barriers that block passage in one realm, absent in the other.
///
/// The realm pair here is Growth (green) ↔ Grid (blue).
///
/// Section layout (left → right, x = 0 … 1600):
///
///   [  START ROOM  ]  [GAP1/Grid bridge]  [Growth wall]  [GAP2/Growth bridge + Grid wall]  [EXIT]
///   x 0–320             x 320–560             x 560–800     x 800–1280                       x 1280–1600
///
/// Teaching flow:
///   1. Walk and jump basics in the safe start room.
///   2. Hit a gap you cannot jump — shift to Grid to materialise the bridge.
///   3. Hit a vine wall that only exists in Growth — shift to Grid to walk through.
///   4. Combined: a gap filled only in Growth, then a wall only in Grid.
///      Player must shift twice in quick succession.
///   5. Final climb and exit.
/// </summary>
public partial class Level_Tutorial : LevelBase
{
    protected override Vector2 StartSpawn => new Vector2(24, 140);
    protected override string  LevelName  => "Act I — The Shattered Anchor";

    // Ground y — platforms placed at this y are flush with the floor surface.
    private const float G = 160f;
    // Passage ceiling y — barriers taller than (G - PassageCeiling) block the player.
    // Player sprite is ~20px tall, so 48px barrier definitely blocks.
    private const float BarrierH = 48f;

    protected override void BuildLevel()
    {
        // ── Outer walls ───────────────────────────────────────────────────────
        Wall(-8,   0, 400);
        Wall(1600, 0, 400);
        DeathPit(0, 1600);

        // ═════════════════════════════════════════════════════════════════════
        // SECTION 0 — Safe start room  (x 0 – 320)
        //
        //  ████████████████████████████████  ← ground
        //  Player spawns here. Learn move+jump. Collect first shard.
        //  No threats. Architect Log and control hints on walls.
        // ═════════════════════════════════════════════════════════════════════
        Floor(0, 320);

        // A low ledge inside the start room — teaches jumping
        SharedPlatform(200, G - 32, 64);           // step-up ledge, 32px above ground
        PlaceShard(200, G - 32 - 16);              // reward on top of the ledge
        PlaceShard(80, G - 16);                    // easy floor shard

        ArchitectLog(80, G - 16,
            "ARCHITECT LOG 001\n\n" +
            "The Temporal Anchor held for 800 years.\n" +
            "The collision tore it loose.\n" +
            "The realms are bleeding together —\n" +
            "Growth and Grid, once separate worlds,\n" +
            "now share the same space.\n\n" +
            "Somewhere in Grid, there is a path.\n" +
            "Somewhere in Growth, there is a bridge.\n\n" +
            "You will need both.\n\n" +
            "— Theron Vael, Architect", 1);

        Hint( 16, G - 36, "A / D   Move        Space   Jump", 0.9f, 0.9f, 0.9f);
        Hint( 16, G - 24, "E — Phase-Rig: shift between Growth and Grid realms", 0.4f, 1.0f, 0.5f);
        Hint( 16, G - 12, "Q — Pulse-Scanner: peek at the other realm", 0.2f, 0.85f, 1.0f);

        // ═════════════════════════════════════════════════════════════════════
        // SECTION 1 — First gap  (x 320 – 560)
        //
        //  ████▓▓▓▓▓▓▓▓████  ← ground with gap (▓ = no floor)
        //        ╌╌╌╌╌╌      ← Grid bridge (only in Grid realm)
        //
        //  Gap is 112px wide — unjumpable without the bridge.
        //  Player must press E to shift to Grid and walk across.
        // ═════════════════════════════════════════════════════════════════════
        Floor(320, 400);                           // left bank
        // gap: 400 – 512  (112px)
        GridPlatform(456, G, 112);                 // Grid bridge, flush with ground
        Floor(512, 640);                           // right bank

        PlaceShard(456, G - 16);                   // shard on the bridge itself (in Grid only)
        Hint(360, G - 28, "The gap is too wide to jump!\nHold Q to scan — do you see a bridge?", 0.2f, 0.85f, 1.0f);
        Hint(430, G - 28, "Shift to Grid realm (E)\nto make the bridge solid.", 0.0f, 0.85f, 1.0f);

        // ═════════════════════════════════════════════════════════════════════
        // SECTION 2 — First wall  (x 560 – 800)
        //
        //  ████████[▓▓]████████  ← ground  (▓▓ = Growth vine wall blocking path)
        //
        //  A wall of overgrowth fills the corridor in Growth realm.
        //  It does not exist in Grid realm — walk straight through.
        // ═════════════════════════════════════════════════════════════════════
        Floor(640, 800);                           // floor continues after previous right bank

        // Growth vine wall — blocks at x≈700, 16px wide, 48px tall from ground up
        GrowthBarrier(700, G - BarrierH * 0.5f, 16, BarrierH);

        PlaceShard(750, G - 16);                   // reward just past the wall
        Hint(650, G - 36, "A wall of overgrowth blocks the path.\nIt only exists in Growth realm.\nShift to Grid (E) to pass through it.", 0.25f, 0.75f, 0.30f);

        // ═════════════════════════════════════════════════════════════════════
        // SECTION 3 — Combined: Growth bridge + Grid wall  (x 800 – 1200)
        //
        //  ████▓▓▓▓▓▓████[▓▓]████  ← ground with gap then wall
        //      ╌╌╌╌╌╌             ← Growth bridge fills the gap
        //              [  ]        ← Grid wall blocks after (absent in Growth)
        //
        //  Player must:
        //    ① Shift to Growth to get across the gap via the Growth bridge.
        //    ② Then shift to Grid to dissolve the Grid wall and continue.
        //  This teaches that neither realm is always "correct".
        // ═════════════════════════════════════════════════════════════════════
        Floor(800, 880);
        // gap: 880 – 992  (112px)
        GrowthPlatform(936, G, 112);               // Growth bridge fills this gap
        Floor(992, 1120);

        // Grid wall just past the gap — shift back to Growth to pass
        GridBarrier(1072, G - BarrierH * 0.5f, 16, BarrierH);

        Floor(1120, 1280);

        PlaceShard(936, G - 16);                   // shard on the Growth bridge
        PlaceShard(1140, G - 16);                  // reward past the Grid wall
        Hint(820,  G - 36, "Now the gap needs a Growth bridge!\nShift back to Growth (E).", 0.4f, 1.0f, 0.5f);
        Hint(1020, G - 36, "A Grid wall ahead.\nShift to Growth to pass.", 0.2f, 0.85f, 1.0f);

        // ═════════════════════════════════════════════════════════════════════
        // SECTION 4 — Elevated exit platform  (x 1280 – 1600)
        //
        //  Ground rises via shared steps. Echo hint near base.
        //  Exit (DATA RELAY) at the top.
        // ═════════════════════════════════════════════════════════════════════
        Floor(1280, 1360);

        // Two shared steps up to elevated exit shelf
        SharedPlatform(1360, G - 32,  48);         // step 1
        SharedPlatform(1424, G - 64,  48);         // step 2
        SharedPlatform(1488, G - 96,  48);         // step 3 (landing before exit)
        Floor(1520, 1600);                          // note: not reachable, cosmetic

        // The actual exit shelf is elevated — use a long shared platform
        // and raise the exit above it
        SharedPlatform(1540, G - 96, 128);         // exit shelf
        Exit(1570, G - 96 - 16);                   // portal on top of shelf

        Hint(1300, G - 20, "Die to leave an Echo —\na solid platform you can stand on.", 0.9f, 0.7f, 0.3f);
        Hint(1340, G - 50, "↑ Climb to the DATA RELAY\nand exit the chamber.", 0.2f, 0.9f, 0.3f);
    }
}
