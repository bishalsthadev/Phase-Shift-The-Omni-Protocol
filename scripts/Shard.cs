using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Chronal Shard (Sprint 5)
/// Collectible currency / puzzle resource. Replaces the old coin system.
/// 12 shards per level (set by level scripts via GameManager.SetTotalShards).
///
/// Editor: attach to an Area2D node. Optionally set RealmConstraint to restrict
/// collection to a specific realm (null = any realm).
///
/// The shard glows in the realm's accent color and pulses visually.
/// Collection plays a scale+fade animation before QueueFree.
/// </summary>
public partial class Shard : Area2D
{
    // If set, shard can only be collected while in this realm
    [Export] public bool UseRealmConstraint = false;
    [Export] public RealmType RequiredRealm = RealmType.Growth;

    private ColorRect  _gem;
    private bool       _collected = false;
    private float      _pulseTime = 0f;

    // Unique label for tracking (optional, set by level script)
    [Export] public int ShardIndex = 0;

    public override void _Ready()
    {
        AddToGroup("shard");
        CollisionLayer = 0;
        CollisionMask  = 4; // Player body layer (matches DeathPit/Coin convention)
        Monitoring     = true;
        BodyEntered += OnBodyEntered;

        // Visual — simple glowing diamond shape (rotated square)
        _gem = new ColorRect
        {
            Size     = new Vector2(10, 10),
            Position = new Vector2(-5, -5),
            Color    = Colors.White,
            ZIndex   = 1,
        };
        _gem.SetMeta("rotation_degrees", 45f);
        AddChild(_gem);

        // Pick up the accent color from the current realm at spawn time
        // (level scripts can also set RequiredRealm to tint correctly)
        if (UseRealmConstraint)
        {
            var props = RealmRegistry.GetProperties(RequiredRealm);
            _gem.Color = props.AccentColor;
        }
        else
        {
            _gem.Color = new Color(0.9f, 0.85f, 0.3f); // Chronal gold
        }

        // Add a glow outline via a slightly larger rect behind it
        var glow = new ColorRect
        {
            Size     = new Vector2(14, 14),
            Position = new Vector2(-7, -7),
            Color    = new Color(_gem.Color.R, _gem.Color.G, _gem.Color.B, 0.3f),
            ZIndex   = 0,
        };
        AddChild(glow);
    }

    public override void _Process(double delta)
    {
        if (_collected) return;

        _pulseTime += (float)delta * 2.5f;
        float pulse = 0.75f + 0.25f * Mathf.Sin(_pulseTime);

        if (_gem != null)
            _gem.Modulate = new Color(1f, 1f, 1f, pulse);
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_collected)                              return;
        if (!body.IsInGroup("player"))               return;

        // Realm constraint check
        if (UseRealmConstraint)
        {
            var rm = GetTree().GetFirstNodeInGroup("realm_manager") as RealmManager;
            if (rm != null && rm.CurrentRealm != RequiredRealm)
                return; // Wrong realm — shard is untouchable
        }

        Collect();
    }

    private void Collect()
    {
        _collected = true;

        // Disable further detection
        CollisionLayer = 0;
        CollisionMask  = 0;

        GameManager.Instance?.AddShard();

        // Collect animation: scale up + fade out
        var tween = GetTree().CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(_gem, "scale",      new Vector2(2.5f, 2.5f), 0.25f)
             .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(_gem, "modulate:a", 0f, 0.25f);
        tween.SetParallel(false);
        tween.TweenCallback(Callable.From(() => QueueFree()));
    }
}
