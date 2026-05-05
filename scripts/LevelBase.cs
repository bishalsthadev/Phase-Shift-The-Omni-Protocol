using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Base class for all level geometry scripts.
/// Subclasses call BuildLevel() helpers to place platforms, enemies,
/// hazards, shards, pressure plates, glitch zones, drone, and exits.
///
/// REALM LAYERS (new system):
///   Growth=1  Grid=2  Forge=3  Tundra=4  HighG=5  ZeroG=6  Matter=7  Glitch=8
///   Shared (legacy) = 3 | Shared (new) = 9
/// </summary>
public partial class LevelBase : Node2D
{
    protected const int T = 16; // tile size in pixels

    // ── Colour palette ────────────────────────────────────────────────────────
    protected static readonly Color ColShared  = new Color(0.40f, 0.32f, 0.24f);
    protected static readonly Color ColDay     = new Color(0.85f, 0.78f, 0.35f);  // backward compat
    protected static readonly Color ColNight   = new Color(0.35f, 0.45f, 0.90f);  // backward compat
    protected static readonly Color ColGrowth  = new Color(0.25f, 0.65f, 0.30f);
    protected static readonly Color ColGrid    = new Color(0.10f, 0.70f, 0.90f);
    protected static readonly Color ColForge   = new Color(0.80f, 0.35f, 0.10f);
    protected static readonly Color ColTundra  = new Color(0.40f, 0.75f, 0.95f);
    protected static readonly Color ColHighG   = new Color(0.75f, 0.20f, 0.20f);
    protected static readonly Color ColZeroG   = new Color(0.75f, 0.75f, 0.85f);
    protected static readonly Color ColMatter  = new Color(0.50f, 0.50f, 0.55f);
    protected static readonly Color ColGlitch  = new Color(0.50f, 0.10f, 0.90f);
    protected static readonly Color ColExit    = new Color(0.20f, 0.90f, 0.30f, 0.85f);

    protected virtual Vector2 StartSpawn        => new Vector2(24, 128);
    protected virtual string  LevelName         => "Chamber";
    protected virtual bool    IsFinalLevel       => false;

    // ── Tracking ──────────────────────────────────────────────────────────────
    private int       _totalCoins  = 0;
    private int       _totalShards = 0;
    private int       _totalLogs   = 0;
    private ColorRect _exitBg;
    private Label     _exitLabel;

    // ── Ready ─────────────────────────────────────────────────────────────────

    public override void _Ready()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.SpawnPoint = StartSpawn;

        BuildLevel();

        GameManager.Instance?.SetTotalCoins(_totalCoins);
        GameManager.Instance?.SetTotalLogs(_totalLogs);
        GameManager.Instance?.SetTotalShards(_totalShards);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.CoinsUpdated  += OnCollectablesUpdated;
            GameManager.Instance.ShardsUpdated += OnCollectablesUpdated;
        }

        var nameLabel = GetTree().Root.GetNodeOrNull<Label>("Main/UI/LevelNameLabel");
        if (nameLabel != null) nameLabel.Text = LevelName;

        UpdateExitVisual();
    }

    public override void _ExitTree()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.CoinsUpdated  -= OnCollectablesUpdated;
            GameManager.Instance.ShardsUpdated -= OnCollectablesUpdated;
        }

        // Record stats for ending system before level unloads
        var gm = GameManager.Instance;
        if (gm != null)
            EndingManager.Instance?.RecordLevelStats(
                gm.ShardCount, gm.TotalShards,
                gm.LogCount,   gm.TotalLogs);
    }

    protected virtual void BuildLevel() { }

    // ── Exit visual ───────────────────────────────────────────────────────────

    private void OnCollectablesUpdated(int _) => UpdateExitVisual();

    private void UpdateExitVisual()
    {
        if (_exitBg == null) return;
        var  gm = GameManager.Instance;
        if (gm == null) { _exitBg.Color = ColExit; _exitLabel.Text = "DATA RELAY"; return; }

        bool unlocked;
        string lockText;

        if (gm.TotalShards > 0)
        {
            unlocked = gm.ShardCount >= gm.TotalShards;
            lockText = $"◈{gm.ShardCount}/{gm.TotalShards} SHARDS";
        }
        else if (gm.TotalCoins > 0)
        {
            unlocked = gm.CoinCount >= gm.TotalCoins;
            lockText = $"◈{gm.CoinCount}/{gm.TotalCoins} SHARDS";
        }
        else
        {
            unlocked = true;
            lockText = "";
        }

        _exitBg.Color   = unlocked ? ColExit : new Color(0.45f, 0.45f, 0.45f, 0.75f);
        _exitLabel.Text = unlocked ? "DATA RELAY" : lockText;
    }

    // ── Floor ─────────────────────────────────────────────────────────────────

    protected void Floor(float x0, float x1, float y = 160f)
    {
        float w = x1 - x0;
        Platform(x0 + w * 0.5f, y, w, 9, ColShared); // layer 9 = shared (new)
    }

    // ── Static Platform ───────────────────────────────────────────────────────

    // Convert a 1-indexed layer number to its bitmask value (layer 1=1, layer 2=2, layer 9=256, …)
    private static uint LayerBit(int layer) => 1u << (layer - 1);

    protected void Platform(float cx, float cy, float w, int layer, Color col)
    {
        var body = new StaticBody2D
        {
            Position       = new Vector2(cx, cy),
            CollisionLayer = LayerBit(layer),
            CollisionMask  = 0,
        };

        AssignRealmGroup(body, layer);

        var cs = new CollisionShape2D();
        cs.Shape = new RectangleShape2D { Size = new Vector2(w, T) };
        body.AddChild(cs);

        var vis = new ColorRect
        {
            Size     = new Vector2(w, T),
            Position = new Vector2(-w * 0.5f, -T * 0.5f),
            Color    = col,
        };
        body.AddChild(vis);

        var hi = new ColorRect
        {
            Size     = new Vector2(w, 2),
            Position = new Vector2(-w * 0.5f, -T * 0.5f),
            Color    = new Color(col.R + 0.2f, col.G + 0.2f, col.B + 0.2f, 0.8f),
        };
        body.AddChild(hi);

        AddChild(body);
    }

    private static void AssignRealmGroup(Node body, int layer)
    {
        switch (layer)
        {
            case 1: body.AddToGroup("day_platforms");   body.AddToGroup("realm_growth");  break;
            case 2: body.AddToGroup("night_platforms"); body.AddToGroup("realm_grid");    break;
            case 3: body.AddToGroup("realm_forge");   break;
            case 4: body.AddToGroup("realm_tundra");  break;
            case 5: body.AddToGroup("realm_highg");   break;
            case 6: body.AddToGroup("realm_zerog");   break;
            case 7: body.AddToGroup("realm_matter");  break;
            case 8: body.AddToGroup("realm_glitch");  break;
            // layer 9 = shared, no realm group
        }
    }

    // ── Barrier (tall blocking wall, realm-specific) ──────────────────────────
    // cx/cy = centre, w = width (usually T), h = height in pixels.
    // Use this for doorways / passages blocked only in one realm.

    protected void Barrier(float cx, float cy, float w, float h, int layer, Color col)
    {
        var body = new StaticBody2D
        {
            Position       = new Vector2(cx, cy),
            CollisionLayer = LayerBit(layer),
            CollisionMask  = 0,
        };
        AssignRealmGroup(body, layer);

        var cs = new CollisionShape2D();
        cs.Shape = new RectangleShape2D { Size = new Vector2(w, h) };
        body.AddChild(cs);

        var vis = new ColorRect
        {
            Size     = new Vector2(w, h),
            Position = new Vector2(-w * 0.5f, -h * 0.5f),
            Color    = col,
        };
        body.AddChild(vis);

        // Thin highlight stripe on top
        var hi = new ColorRect
        {
            Size     = new Vector2(w, 2),
            Position = new Vector2(-w * 0.5f, -h * 0.5f),
            Color    = new Color(col.R + 0.25f, col.G + 0.25f, col.B + 0.25f, 0.9f),
        };
        body.AddChild(hi);

        AddChild(body);
    }

    // Barrier shortcuts — realm-specific passage blockers
    protected void GrowthBarrier(float cx, float cy, float w, float h) => Barrier(cx, cy, w, h, 1, ColGrowth);
    protected void GridBarrier  (float cx, float cy, float w, float h) => Barrier(cx, cy, w, h, 2, ColGrid);
    protected void ForgeBarrier (float cx, float cy, float w, float h) => Barrier(cx, cy, w, h, 3, ColForge);
    protected void TundraBarrier(float cx, float cy, float w, float h) => Barrier(cx, cy, w, h, 4, ColTundra);
    protected void SharedBarrier(float cx, float cy, float w, float h) => Barrier(cx, cy, w, h, 9, ColShared);

    // ── Realm-specific platform shortcuts ─────────────────────────────────────

    protected void GrowthPlatform (float cx, float cy, float w) => Platform(cx, cy, w, 1, ColGrowth);
    protected void GridPlatform   (float cx, float cy, float w) => Platform(cx, cy, w, 2, ColGrid);
    protected void ForgePlatform  (float cx, float cy, float w) => Platform(cx, cy, w, 3, ColForge);
    protected void TundraPlatform (float cx, float cy, float w) => Platform(cx, cy, w, 4, ColTundra);
    protected void HighGPlatform  (float cx, float cy, float w) => Platform(cx, cy, w, 5, ColHighG);
    protected void ZeroGPlatform  (float cx, float cy, float w) => Platform(cx, cy, w, 6, ColZeroG);
    protected void MatterPlatform (float cx, float cy, float w) => Platform(cx, cy, w, 7, ColMatter);
    protected void GlitchPlatform (float cx, float cy, float w) => Platform(cx, cy, w, 8, ColGlitch);
    protected void SharedPlatform9(float cx, float cy, float w) => Platform(cx, cy, w, 9, ColShared);

    // Backward-compatible aliases (old Day/Night → Growth/Grid)
    protected void DayPlatform   (float cx, float cy, float w) => GrowthPlatform(cx, cy, w);
    protected void NightPlatform (float cx, float cy, float w) => GridPlatform(cx, cy, w);
    protected void SharedPlatform(float cx, float cy, float w) => SharedPlatform9(cx, cy, w);

    // ── Moving Platform ───────────────────────────────────────────────────────

    protected void BuildMovingPlatform(float cx, float cy, float w, int layer, Color col,
        MovingPlatform.Axis axis = MovingPlatform.Axis.Horizontal,
        float distance = 48f, float speed = 35f)
    {
        var mp = new MovingPlatform
        {
            MoveAxis       = axis,
            Distance       = distance,
            Speed          = speed,
            RealmLayer     = layer <= 2 ? layer : 0,
            CollisionLayer = LayerBit(layer),
            CollisionMask  = 0,
        };
        mp.Position = new Vector2(cx, cy);
        AssignRealmGroup(mp, layer);

        var cs = new CollisionShape2D();
        cs.Shape = new RectangleShape2D { Size = new Vector2(w, T) };
        mp.AddChild(cs);

        var vis = new ColorRect
        {
            Size     = new Vector2(w, T),
            Position = new Vector2(-w * 0.5f, -T * 0.5f),
            Color    = col,
        };
        mp.AddChild(vis);

        var hi = new ColorRect
        {
            Size     = new Vector2(w, 2),
            Position = new Vector2(-w * 0.5f, -T * 0.5f),
            Color    = new Color(col.R + 0.2f, col.G + 0.2f, col.B + 0.2f, 0.8f),
        };
        mp.AddChild(hi);

        var arrow = new Label
        {
            Text     = axis == MovingPlatform.Axis.Vertical ? "↕" : "↔",
            Position = new Vector2(-6, -T * 0.5f - 8),
        };
        SetPixelFont(arrow, 6);
        mp.AddChild(arrow);

        AddChild(mp);
    }

    protected void MovingGrowthPlatform (float cx, float cy, float w,
        MovingPlatform.Axis axis = MovingPlatform.Axis.Horizontal, float dist = 48f, float spd = 40f)
        => BuildMovingPlatform(cx, cy, w, 1, ColGrowth, axis, dist, spd);

    protected void MovingGridPlatform   (float cx, float cy, float w,
        MovingPlatform.Axis axis = MovingPlatform.Axis.Horizontal, float dist = 48f, float spd = 40f)
        => BuildMovingPlatform(cx, cy, w, 2, ColGrid, axis, dist, spd);

    protected void MovingForgePlatform  (float cx, float cy, float w,
        MovingPlatform.Axis axis = MovingPlatform.Axis.Horizontal, float dist = 48f, float spd = 35f)
        => BuildMovingPlatform(cx, cy, w, 3, ColForge, axis, dist, spd);

    protected void MovingTundraPlatform (float cx, float cy, float w,
        MovingPlatform.Axis axis = MovingPlatform.Axis.Horizontal, float dist = 48f, float spd = 30f)
        => BuildMovingPlatform(cx, cy, w, 4, ColTundra, axis, dist, spd);

    protected void MovingSharedPlatform (float cx, float cy, float w,
        MovingPlatform.Axis axis = MovingPlatform.Axis.Horizontal, float dist = 48f, float spd = 35f)
        => BuildMovingPlatform(cx, cy, w, 9, ColShared, axis, dist, spd);

    // Backward compat
    protected void MovingDayPlatform   (float cx, float cy, float w,
        MovingPlatform.Axis axis = MovingPlatform.Axis.Horizontal, float dist = 48f, float spd = 40f)
        => MovingGrowthPlatform(cx, cy, w, axis, dist, spd);

    protected void MovingNightPlatform  (float cx, float cy, float w,
        MovingPlatform.Axis axis = MovingPlatform.Axis.Vertical,   float dist = 32f, float spd = 30f)
        => MovingGridPlatform(cx, cy, w, axis, dist, spd);

    // ── Wall ──────────────────────────────────────────────────────────────────

    protected void Wall(float x, float topY, float h)
    {
        var body = new StaticBody2D
        {
            Position       = new Vector2(x, topY + h * 0.5f),
            CollisionLayer = LayerBit(9),
            CollisionMask  = 0,
        };
        var cs = new CollisionShape2D();
        cs.Shape = new RectangleShape2D { Size = new Vector2(T, h) };
        body.AddChild(cs);
        AddChild(body);
    }

    // ── Death Pit ─────────────────────────────────────────────────────────────

    protected void DeathPit(float x0, float x1, float y = 192f)
    {
        float w    = x1 - x0;
        var   area = new Area2D
        {
            Position       = new Vector2(x0 + w * 0.5f, y),
            Monitoring     = true,
            CollisionLayer = 0,
            CollisionMask  = 4,
        };
        var cs = new CollisionShape2D();
        cs.Shape = new RectangleShape2D { Size = new Vector2(w, 48) };
        area.AddChild(cs);
        area.BodyEntered += (Node2D body) =>
        {
            if (body.IsInGroup("player"))
                GameManager.Instance?.RegisterDeath();
        };
        AddChild(area);
    }

    // ── Hazard ────────────────────────────────────────────────────────────────

    protected void PlaceHazard(float cx, float cy, float w, float h,
        Hazard.HazardType type = Hazard.HazardType.Spikes,
        RealmType realm = RealmType.Growth)
    {
        var hazard = new Hazard
        {
            Type        = type,
            HazardRealm = realm,
            HazardSize  = new Vector2(w, h),
        };
        hazard.Position = new Vector2(cx, cy);
        AddChild(hazard);
    }

    // ── Shard (collectible) ───────────────────────────────────────────────────

    protected void PlaceShard(float x, float y,
        bool realmGated = false, RealmType requiredRealm = RealmType.Growth)
    {
        _totalShards++;
        var shard = new Shard
        {
            ShardIndex          = _totalShards,
            UseRealmConstraint  = realmGated,
            RequiredRealm       = requiredRealm,
        };
        shard.Position = new Vector2(x, y);
        AddChild(shard);
    }

    // ── Coin (legacy — kept for backward compat) ──────────────────────────────

    protected void Coin(float x, float y)
    {
        _totalCoins++;

        var area = new Area2D
        {
            Position       = new Vector2(x, y),
            Monitoring     = true,
            CollisionLayer = 0,
            CollisionMask  = 4,
        };

        var cs = new CollisionShape2D();
        cs.Shape = new CircleShape2D { Radius = 7f };
        area.AddChild(cs);

        var frames = new SpriteFrames();
        frames.AddAnimation("spin");
        var tex = GD.Load<Texture2D>("res://assets/sprites/coin.png");
        if (tex != null)
        {
            for (int i = 0; i < 12; i++)
                frames.AddFrame("spin", new AtlasTexture
                {
                    Atlas  = tex,
                    Region = new Rect2(i * 16, 0, 16, 16),
                });
        }
        frames.SetAnimationSpeed("spin", 12f);

        var anim = new AnimatedSprite2D
        {
            Name         = "Visual",
            SpriteFrames = frames,
            Animation    = "spin",
        };
        anim.Play();
        area.AddChild(anim);

        bool picked = false;
        area.BodyEntered += (Node2D body) =>
        {
            if (picked || !body.IsInGroup("player")) return;
            picked = true;
            PlaySound("res://assets/sounds/coin.wav");
            area.GetNodeOrNull<AnimatedSprite2D>("Visual")?.Hide();
            area.GetChild<CollisionShape2D>(0).SetDeferred("disabled", true);
            GameManager.Instance?.AddCoin();
            area.CallDeferred("queue_free");
        };

        AddChild(area);
    }

    // ── Glitch Timer Zone ─────────────────────────────────────────────────────

    protected void PlaceGlitchZone(float cx, float cy, float w, float h,
        float duration = 5f, RealmType targetRealm = RealmType.Grid)
    {
        var zone = new GlitchTimerZone
        {
            TimerDuration = duration,
            TargetRealm   = targetRealm,
        };
        zone.Position = new Vector2(cx, cy);

        var shape = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(w, h) },
            Name  = "CollisionShape2D",
        };
        zone.AddChild(shape);
        AddChild(zone);
    }

    // ── Cooldown Zone ─────────────────────────────────────────────────────────

    protected void PlaceCooldownZone(float cx, float cy, float w, float h)
    {
        var zone = new CooldownZone();
        zone.Position = new Vector2(cx, cy);

        var shape = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(w, h) },
            Name  = "CollisionShape2D",
        };
        zone.AddChild(shape);
        AddChild(zone);
    }

    // ── Drone ─────────────────────────────────────────────────────────────────

    protected void PlaceDrone(float x, float y)
    {
        var drone = new Drone();
        drone.Position = new Vector2(x, y);
        AddChild(drone);
    }

    // ── Exit ──────────────────────────────────────────────────────────────────

    protected void Exit(float x, float y)
    {
        var area = new Area2D
        {
            Name           = "Exit",
            Position       = new Vector2(x, y),
            Monitoring     = true,
            CollisionLayer = 0,
            CollisionMask  = 4,
        };

        var cs = new CollisionShape2D
        {
            Position = new Vector2(0, -16),
            Shape    = new RectangleShape2D { Size = new Vector2(20, 32) },
        };
        area.AddChild(cs);

        _exitBg = new ColorRect
        {
            Size     = new Vector2(20, 32),
            Position = new Vector2(-10, -32),
            Color    = new Color(0.45f, 0.45f, 0.45f, 0.75f),
        };
        area.AddChild(_exitBg);

        _exitLabel = new Label { Position = new Vector2(-14, -44) };
        SetPixelFont(_exitLabel, 7);
        area.AddChild(_exitLabel);

        bool entered = false;
        area.BodyEntered += (Node2D body) =>
        {
            if (entered || !body.IsInGroup("player")) return;
            var gm = GameManager.Instance;

            // Check lock condition
            bool locked = false;
            if (gm != null)
            {
                if (gm.TotalShards > 0 && gm.ShardCount < gm.TotalShards) locked = true;
                else if (gm.TotalCoins > 0 && gm.CoinCount < gm.TotalCoins) locked = true;
            }

            if (locked)
            {
                PlaySound("res://assets/sounds/tap.wav");
                return;
            }

            entered = true;

            if (IsFinalLevel)
                EndingManager.Instance?.TriggerEnding();
            else
                gm?.LoadNextLevel();
        };

        AddChild(area);
    }

    // ── Hint Label ────────────────────────────────────────────────────────────

    protected void Hint(float x, float y, string text,
                        float r = 1f, float g = 1f, float b = 1f)
    {
        var lbl = new Label
        {
            Text     = text,
            Position = new Vector2(x, y),
            Modulate = new Color(r, g, b, 0.85f),
        };
        SetPixelFont(lbl, 7);
        AddChild(lbl);
    }

    // ── Enemy ─────────────────────────────────────────────────────────────────

    protected void SpawnEnemy(float x, float y, float patrolDist = 48f,
                              int realmLayer = 0, bool purple = false)
    {
        var e = new Enemy
        {
            PatrolDistance = patrolDist,
            Speed          = 35f,
            RealmLayer     = realmLayer,
            UsePurple      = purple,
        };
        e.Position = new Vector2(x, y);
        AddChild(e);
    }

    // ── Architect's Log ───────────────────────────────────────────────────────

    protected void ArchitectLog(float x, float y, string logText, int index = -1)
    {
        _totalLogs++;
        int logIndex = index >= 0 ? index : _totalLogs;

        var log = new ArchitectLog();
        log.Init(logIndex, logText);
        log.Position = new Vector2(x, y);
        AddChild(log);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static FontFile _pixelFont;

    public static void SetPixelFont(Label lbl, int size)
    {
        if (_pixelFont == null)
            _pixelFont = GD.Load<FontFile>("res://assets/fonts/PixelOperator8.ttf");
        if (_pixelFont != null)
        {
            lbl.AddThemeFontOverride("font", _pixelFont);
            lbl.AddThemeFontSizeOverride("font_size", size);
        }
    }

    private void PlaySound(string path)
    {
        var sfx = new AudioStreamPlayer();
        sfx.Stream   = GD.Load<AudioStream>(path);
        sfx.Autoplay = true;
        AddChild(sfx);
        sfx.Finished += sfx.QueueFree;
    }
}
