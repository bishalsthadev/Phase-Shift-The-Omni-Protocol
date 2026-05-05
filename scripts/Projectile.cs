using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Projectile
/// A realm-specific moving body fired by enemies.
/// Kills the player on contact; is blocked (destroyed) by Echo bodies.
/// Disappears automatically when the player shifts out of the projectile's realm.
///
/// Usage (from an enemy script):
///   Projectile.Fire(parentNode, startPosition, direction, realmType, speed);
/// </summary>
public partial class Projectile : CharacterBody2D
{
    // ── Configuration ─────────────────────────────────────────────────────────
    [Export] public float      Speed      = 180f;
    [Export] public RealmType  ProjRealm  = RealmType.Growth;

    private Vector2    _direction  = Vector2.Right;
    private ColorRect  _visual;
    private bool       _dead       = false;

    // Lifetime safety: auto-destroy after 6 seconds
    private float _lifetime = 6f;

    // ── Static factory ────────────────────────────────────────────────────────

    /// <summary>Spawns a projectile as a child of <paramref name="parent"/>.</summary>
    public static Projectile Fire(Node parent, Vector2 position,
                                  Vector2 direction, RealmType realm, float speed = 180f)
    {
        var p = new Projectile
        {
            Speed     = speed,
            ProjRealm = realm,
            _direction = direction.Normalized(),
        };
        p.GlobalPosition = position;
        parent.AddChild(p);
        return p;
    }

    // ── Godot lifecycle ───────────────────────────────────────────────────────

    public override void _Ready()
    {
        // Collision layer: same as its realm (1-8); mask: player (4) + echo (realm layer)
        CollisionLayer = (uint)((int)ProjRealm + 1);
        CollisionMask  = 4 | CollisionLayer; // hits player and Echoes in same realm

        // Visual: small coloured square
        var props = RealmRegistry.GetProperties(ProjRealm);
        _visual = new ColorRect
        {
            Size     = new Vector2(6, 6),
            Position = new Vector2(-3, -3),
            Color    = props.AccentColor,
            ZIndex   = 5,
        };
        AddChild(_visual);

        // Collision shape
        var cs = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(5, 5) }
        };
        AddChild(cs);

        AddToGroup("projectile");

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
        // Disappear when player leaves this projectile's realm
        if (realm != ProjRealm && !_dead)
            SelfDestruct(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_dead) return;

        _lifetime -= (float)delta;
        if (_lifetime <= 0f) { SelfDestruct(false); return; }

        Velocity = _direction * Speed;
        MoveAndSlide();

        // Check collisions
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var collision = GetSlideCollision(i);
            var collider  = collision.GetCollider();

            if (collider is Node2D n)
            {
                if (n.IsInGroup("player"))
                {
                    if (!(GameManager.Instance?.IsInvincible ?? false))
                        GameManager.Instance?.RegisterDeath();
                    SelfDestruct(true);
                    return;
                }

                if (n.IsInGroup("echo_body"))
                {
                    // Echo blocks the projectile
                    SelfDestruct(true);
                    return;
                }

                // Hit a wall or platform → destroy
                SelfDestruct(false);
                return;
            }
        }

        // Spin visual
        if (_visual != null)
        {
            float angle = (float)(Time.GetTicksMsec() % 1000) / 1000f * Mathf.Tau;
            _visual.Rotation = angle;
        }
    }

    private void SelfDestruct(bool impact)
    {
        if (_dead) return;
        _dead = true;

        if (impact && _visual != null)
        {
            // Quick flash on impact
            var tween = GetTree().CreateTween();
            tween.TweenProperty(_visual, "scale", new Vector2(2.5f, 2.5f), 0.06f);
            tween.TweenProperty(_visual, "modulate:a", 0f, 0.08f);
            tween.TweenCallback(Callable.From(() => QueueFree()));
        }
        else
        {
            QueueFree();
        }
    }
}
