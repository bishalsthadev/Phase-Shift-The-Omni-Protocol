using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Slime Enemy
/// Patrols left/right, turns at walls or patrol boundary.
/// Kills player on contact. Realm-specific: 0=shared, 1=Growth-only, 2=Grid-only.
///
/// Implements ITetherable: when the player attaches a Kinetic Tether, the enemy
/// is dragged toward the player. Hitting a wall while being dragged kills the enemy.
/// </summary>
public partial class Enemy : CharacterBody2D, ITetherable
{
    public float PatrolDistance = 64f;
    public float Speed          = 35f;
    public int   RealmLayer     = 0;   // 0=shared, 1=Growth, 2=Grid (backward-compat)
    public bool  UsePurple      = false;

    private const float Gravity = 980f;

    private Vector2           _origin;
    private float             _dir    = 1f;
    private bool              _active = true;
    private AnimatedSprite2D  _anim;
    private CollisionShape2D  _shape;

    // ── Tether state ────────────────────────────────────────────────────────
    private bool    _isTethered    = false;
    private Vector2 _tetherDir     = Vector2.Zero; // Direction to pull (toward player)

    // ────────────────────────────────────────────────────────────────────────

    public override void _Ready()
    {
        _origin = GlobalPosition;

        AddToGroup("enemy");

        // Stand on all platform layers (Growth=1, Grid=2, shared=3 → mask covers all)
        CollisionLayer = 8;
        CollisionMask  = RealmLayer == 0 ? 3u : (uint)RealmLayer;

        // Grid enemies start ghosted when in Growth realm at startup
        if (RealmLayer == 2) { _active = false; Modulate = new Color(1f, 1f, 1f, 0.28f); }

        // Sprite sheet: 96×72 = 4 cols × 3 rows of 24×24 px frames.
        var slimeTex = GD.Load<Texture2D>(UsePurple
            ? "res://assets/sprites/slime_purple.png"
            : "res://assets/sprites/slime_green.png");

        var sf = new SpriteFrames();
        sf.AddAnimation("walk");
        sf.SetAnimationSpeed("walk", 8f);
        sf.SetAnimationLoop("walk", true);
        for (int row = 0; row < 2; row++)
            for (int col = 0; col < 4; col++)
                sf.AddFrame("walk", new AtlasTexture
                {
                    Atlas  = slimeTex,
                    Region = new Rect2(col * 24, row * 24, 24, 24),
                });

        _anim = new AnimatedSprite2D
        {
            SpriteFrames = sf,
            Animation    = "walk",
            Position     = new Vector2(0f, -7f),
        };
        _anim.Play();
        AddChild(_anim);

        _shape = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(12f, 10f) },
        };
        AddChild(_shape);

        // Kill zone — slightly larger than body, detects player layer (4)
        var killArea = new Area2D { CollisionLayer = 0, CollisionMask = 4 };
        var aks = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(14f, 12f) },
        };
        killArea.AddChild(aks);
        killArea.BodyEntered += OnPlayerHit;
        AddChild(killArea);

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
        if (RealmLayer == 0) return; // Shared — always active

        // Map legacy RealmLayer to the new realm system:
        //   RealmLayer 1 → active in Growth (the "day-side" realm of the first pair)
        //   RealmLayer 2 → active in Grid   (the "night-side" realm of the first pair)
        _active = RealmLayer == 1
            ? realm == RealmType.Growth
            : realm == RealmType.Grid;

        Modulate = _active ? Colors.White : new Color(1f, 1f, 1f, 0.28f);

        // Break tether if enemy is now inactive
        if (!_active && _isTethered)
        {
            _isTethered = false;
            _tetherDir  = Vector2.Zero;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        // Fall off map — free the node so the tether auto-detaches
        if (GlobalPosition.Y > 220f)
        {
            _isTethered = false;
            QueueFree();
            return;
        }

        var vel = Velocity;
        vel.Y += Gravity * (float)delta;

        if (!_active)
        {
            vel.X    = 0f;
            Velocity = vel;
            MoveAndSlide();
            return;
        }

        if (_isTethered)
        {
            // Dragged by tether — move toward player at boosted speed
            vel.X    = _tetherDir.X * Speed * 3.5f;
            Velocity = vel;
            MoveAndSlide();

            // Wall impact → die
            if (IsOnWall())
                TetherKill();

            return;
        }

        // Normal patrol
        vel.X    = _dir * Speed;
        Velocity = vel;
        MoveAndSlide();

        // Edge detection: cast a ray ahead to check for ground
        if (IsOnFloor())
        {
            var space = GetWorld2D().DirectSpaceState;
            var from  = GlobalPosition + new Vector2(_dir * 8f, 5f);
            var to    = from + new Vector2(0f, 20f);
            var q     = PhysicsRayQueryParameters2D.Create(from, to, CollisionMask);
            q.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
            if (space.IntersectRay(q).Count == 0)
            {
                _dir        = -_dir;
                _anim.FlipH = _dir < 0f;
            }
        }

        // Reverse at patrol boundary or wall
        float dist = GlobalPosition.X - _origin.X;
        if (Mathf.Abs(dist) >= PatrolDistance || IsOnWall())
        {
            _dir        = -_dir;
            _anim.FlipH = _dir < 0f;
        }
    }

    private void OnPlayerHit(Node2D body)
    {
        if (!_active)    return;
        if (_isTethered) return; // Enemy being dragged can't kill player (it's a weapon now)
        if (body.IsInGroup("player") && !(GameManager.Instance?.IsInvincible ?? false))
            GameManager.Instance?.RegisterDeath();
    }

    /// <summary>
    /// Called each physics frame by KineticTether to inform this enemy it is being dragged.
    /// </summary>
    public void SetTetherDrag(bool dragging, Vector2 direction)
    {
        _isTethered = dragging;
        _tetherDir  = direction;
    }

    private void TetherKill()
    {
        GD.Print("[Enemy] Killed by tether wall impact");
        _isTethered = false;

        // Flash and remove
        var tween = GetTree().CreateTween();
        tween.TweenProperty(this, "modulate:a", 0f, 0.15f);
        tween.TweenCallback(Callable.From(() => QueueFree()));
    }

    // ── ITetherable ──────────────────────────────────────────────────────────

    public Vector2   GetTetherPoint()    => GlobalPosition;
    public bool      CanTether()         => _active;
    public RealmType? TetherRealm        => null; // Handled via CanTether() / OnRealmChanged
    public bool      IsDynamicTarget     => true;

    public void OnTetherAttached(Node2D source)
    {
        _isTethered = true;
        // Tint enemy to show it's caught
        Modulate = new Color(1f, 0.5f, 0.5f, 1f);
    }

    public void OnTetherDetached()
    {
        _isTethered = false;
        _tetherDir  = Vector2.Zero;
        Modulate    = Colors.White;
    }

    public void OnTetherImpactKill() => TetherKill();
}
