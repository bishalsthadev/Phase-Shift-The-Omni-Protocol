using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Hazard (Spikes / Lava / Lasers)
/// A StaticBody2D that kills the player on contact when the player is in
/// the HazardRealm. In the paired realm the hazard becomes visually different
/// but harmless (e.g. lava → ice ledge that the player can stand on).
///
/// Editor: attach to a StaticBody2D. Set HazardRealm, HazardType, and size.
/// The node self-registers in the correct realm group so RealmManager handles
/// visibility automatically.
///
/// HazardType.Lava   — kills in Forge, becomes a solid ice ledge in Tundra
/// HazardType.Spikes — kills in any realm it is placed in (no safe form)
/// HazardType.Laser  — toggles on/off on a timer; kills when beam is active
/// </summary>
public partial class Hazard : StaticBody2D
{
    public enum HazardType { Spikes, Lava, Laser }

    [Export] public HazardType Type        = HazardType.Spikes;
    [Export] public RealmType  HazardRealm = RealmType.Forge;
    [Export] public Vector2    HazardSize  = new Vector2(32, 8);

    // Laser-only
    [Export] public float LaserOnTime  = 1.5f;
    [Export] public float LaserOffTime = 1.0f;

    // ── Internal state ────────────────────────────────────────────────────────
    private ColorRect  _visual;
    private ColorRect  _safeVisual;   // Paired-realm "safe" appearance
    private Area2D     _killZone;
    private bool       _laserActive  = true;
    private float      _laserTimer   = 0f;
    private RealmType  _currentRealm = RealmType.Growth;

    // Colour map per type × state
    private static readonly Color ColSpikes   = new Color(0.65f, 0.65f, 0.65f);
    private static readonly Color ColLavaHot  = new Color(0.95f, 0.35f, 0.05f);
    private static readonly Color ColIceCold  = new Color(0.5f,  0.82f, 0.96f);
    private static readonly Color ColLaserOn  = new Color(1.0f,  0.15f, 0.15f);
    private static readonly Color ColLaserOff = new Color(0.4f,  0.1f,  0.1f);

    public override void _Ready()
    {
        // Register in realm group so RealmManager toggles visibility
        string group = $"realm_{HazardRealm.ToString().ToLower()}";
        AddToGroup(group);
        AddToGroup("hazard");

        // Build kill zone (always checks realm at runtime)
        _killZone = new Area2D { CollisionLayer = 0, CollisionMask = 4 };
        var killShape = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = HazardSize - new Vector2(2, 2) }
        };
        _killZone.AddChild(killShape);
        _killZone.BodyEntered += OnBodyEntered;
        AddChild(_killZone);

        // Collision shape for "safe" form (lava → ice ledge player can stand on)
        if (Type == HazardType.Lava)
        {
            var safeShape = new CollisionShape2D
            {
                Shape = new RectangleShape2D { Size = HazardSize }
            };
            AddChild(safeShape);
        }

        // Primary visual
        _visual = new ColorRect
        {
            Size     = HazardSize,
            Position = -HazardSize / 2f,
            Color    = GetPrimaryColor(),
            ZIndex   = 2,
        };
        AddChild(_visual);

        // Safe-form visual (shown in paired realm)
        if (Type == HazardType.Lava)
        {
            _safeVisual = new ColorRect
            {
                Size     = HazardSize,
                Position = -HazardSize / 2f,
                Color    = ColIceCold,
                ZIndex   = 2,
                Visible  = false,
            };
            AddChild(_safeVisual);
        }

        // Laser initial timer
        if (Type == HazardType.Laser)
            _laserTimer = LaserOnTime;

        // Collision layer — same as hazard realm (1-8)
        CollisionLayer = (uint)((int)HazardRealm + 1);
        CollisionMask  = 0;

        // Listen for realm changes
        CallDeferred(MethodName.ConnectToRealm);
    }

    private void ConnectToRealm()
    {
        var rm = GetTree().GetFirstNodeInGroup("realm_manager") as Node;
        if (rm != null && rm.HasSignal("RealmChanged"))
            rm.Connect("RealmChanged", Callable.From<RealmType>(OnRealmChanged));
    }

    private void OnRealmChanged(RealmType realm)
    {
        _currentRealm = realm;
        bool inHazardRealm = realm == HazardRealm;

        if (Type == HazardType.Lava)
        {
            // In hazard realm: primary (lava), kill zone active, no collision for player
            // In paired realm: safe form (ice), player can stand on it
            _visual.Visible     = inHazardRealm;
            if (_safeVisual != null) _safeVisual.Visible = !inHazardRealm;

            // Toggle solid collision
            CollisionLayer = inHazardRealm ? 0u : (uint)((int)HazardRealm + 1);
        }
    }

    public override void _Process(double delta)
    {
        if (Type != HazardType.Laser) return;

        _laserTimer -= (float)delta;
        if (_laserTimer <= 0f)
        {
            _laserActive  = !_laserActive;
            _laserTimer   = _laserActive ? LaserOnTime : LaserOffTime;
            _visual.Color = _laserActive ? ColLaserOn : ColLaserOff;

            // Pulse size when firing
            if (_laserActive)
            {
                var tween = GetTree().CreateTween();
                tween.TweenProperty(_visual, "scale", new Vector2(1.05f, 1.2f), 0.05f);
                tween.TweenProperty(_visual, "scale", Vector2.One, 0.1f);
            }
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (!body.IsInGroup("player")) return;
        if (GameManager.Instance?.IsInvincible ?? false) return;

        // Spikes kill in any realm they're placed; Lava only in HazardRealm
        if (Type == HazardType.Spikes) { Kill(); return; }

        if (Type == HazardType.Lava && _currentRealm == HazardRealm) { Kill(); return; }

        if (Type == HazardType.Laser && _laserActive && _currentRealm == HazardRealm) { Kill(); return; }
    }

    private void Kill() => GameManager.Instance?.RegisterDeath();

    private Color GetPrimaryColor() => Type switch
    {
        HazardType.Lava   => ColLavaHot,
        HazardType.Laser  => ColLaserOn,
        _                 => ColSpikes,
    };
}
