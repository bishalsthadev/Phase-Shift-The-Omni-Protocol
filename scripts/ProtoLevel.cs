using Godot;

/// <summary>
/// Echo Realm — Prototype Chamber (C#)
/// Phase 2 test level — demonstrates realm-shifting with colored geometry.
///
/// PUZZLE FLOW:
///   1. Player spawns in Day realm on the floor.
///   2. A gold Day platform provides an initial step up.
///   3. The next Day platform is too far to reach directly.
///   4. Shift to Night (E) — a blue Night platform appears as a stepping stone.
///   5. Use Night platforms to reach the EXIT.
///
/// COLOR LEGEND:
///   Brown  → shared floor (layer 3 — always solid)
///   Gold   → Day-only platforms (layer 1)
///   Blue   → Night-only platforms (layer 2)
/// </summary>
public partial class ProtoLevel : Node2D
{
    private const int TileSize = 16;

    public override void _Ready()
    {
        BuildFloor();
        BuildDayPlatforms();
        BuildNightPlatforms();
        BuildExit();
        BuildWalls();
    }

    // ── Shared floor ──────────────────────────────────────────────────────────

    private void BuildFloor()
    {
        for (int i = 0; i < 21; i++)
            Platform(new Vector2(i * TileSize + TileSize * 0.5f, 160), TileSize,
                     3, new Color(0.40f, 0.32f, 0.24f));
    }

    // ── Day-only platforms (gold) ─────────────────────────────────────────────

    private void BuildDayPlatforms()
    {
        Platform(new Vector2( 80, 128), 48, 1, new Color(0.85f, 0.78f, 0.35f));
        Platform(new Vector2(208,  96), 48, 1, new Color(0.85f, 0.78f, 0.35f));
    }

    // ── Night-only platforms (blue) ───────────────────────────────────────────

    private void BuildNightPlatforms()
    {
        Platform(new Vector2(144, 112), 32, 2, new Color(0.35f, 0.45f, 0.90f));
        Platform(new Vector2(256,  80), 48, 2, new Color(0.35f, 0.45f, 0.90f));
    }

    // ── Exit area ─────────────────────────────────────────────────────────────

    private void BuildExit()
    {
        var area = new Area2D();
        area.Position  = new Vector2(296, 64);
        area.Name      = "Exit";
        area.Monitoring = true;

        var cs   = new CollisionShape2D();
        var rect = new RectangleShape2D();
        rect.Size = new Vector2(20, 32);
        cs.Shape  = rect;
        area.AddChild(cs);

        var visual = new ColorRect();
        visual.Size     = new Vector2(20, 32);
        visual.Position = new Vector2(-10, -16);
        visual.Color    = new Color(0.2f, 0.9f, 0.3f, 0.7f);
        area.AddChild(visual);

        var lbl = new Label();
        lbl.Text     = "EXIT";
        lbl.Position = new Vector2(-14, -32);
        area.AddChild(lbl);

        area.BodyEntered += (Node2D body) =>
        {
            if (body.IsInGroup("player"))
                GD.Print("🎉 Prototype complete — realm-shifting works!");
        };

        AddChild(area);
    }

    // ── Side walls (keep player in level bounds) ──────────────────────────────

    private void BuildWalls()
    {
        Wall(new Vector2(  -8, 80), 168);   // left
        Wall(new Vector2( 328, 80), 168);   // right
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void Platform(Vector2 pos, float width, int physicsLayer, Color color)
    {
        var body = new StaticBody2D();
        body.Position        = pos;
        body.CollisionLayer  = (uint)physicsLayer;
        body.CollisionMask   = 0;
        body.Visible         = physicsLayer != 2;   // Night-only starts hidden

        switch (physicsLayer)
        {
            case 1: body.AddToGroup("day_platforms");   break;
            case 2: body.AddToGroup("night_platforms"); break;
            // case 3: shared — no group needed
        }

        var cs   = new CollisionShape2D();
        var rect = new RectangleShape2D();
        rect.Size = new Vector2(width, TileSize);
        cs.Shape  = rect;
        body.AddChild(cs);

        var visual = new ColorRect();
        visual.Size     = new Vector2(width, TileSize);
        visual.Position = new Vector2(-width * 0.5f, -TileSize * 0.5f);
        visual.Color    = color;
        body.AddChild(visual);

        AddChild(body);
    }

    private void Wall(Vector2 pos, float height)
    {
        var body = new StaticBody2D();
        body.Position       = pos;
        body.CollisionLayer = 3;
        body.CollisionMask  = 0;

        var cs   = new CollisionShape2D();
        var rect = new RectangleShape2D();
        rect.Size = new Vector2(16, height);
        cs.Shape  = rect;
        body.AddChild(cs);

        AddChild(body);
    }
}
