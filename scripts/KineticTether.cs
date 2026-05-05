using Godot;
using PhaseShift;
using System;

/// <summary>
/// Phase-Shift — Kinetic Tether System
/// Add as a child of the player node (done automatically by PlayerMovement._Ready).
///
/// Input: "tether" action (R key / Right Bumper) to attach / release.
///
/// Tether archetypes:
///   Static target (Echo) — player is spring-pulled toward the Echo.
///   Dynamic target (Enemy) — enemy is dragged toward the player; dies on wall impact.
///
/// Auto-breaks when:
///   • R pressed again (manual release)
///   • Target becomes untetherable (wrong realm, ghosted, destroyed)
///   • Distance exceeds BreakDistance
///   • BreakTether() is called explicitly (player death)
/// </summary>
public partial class KineticTether : Node2D
{
    // ─── Tuning ──────────────────────────────────────────────────────────────
    private const float TetherRange     = 200.0f;             // Detection radius
    private const float BreakDistance   = TetherRange * 1.6f; // Stretch limit
    private const float SpringStrength  = 700.0f;             // Force on player toward Echo
    private const float EnemyPullSpeed  = 120.0f;             // How fast enemy moves toward player

    // ─── State ───────────────────────────────────────────────────────────────
    private ITetherable   _target;
    private Node2D        _targetNode;
    private bool          _isTethered;

    // ─── References ──────────────────────────────────────────────────────────
    private CharacterBody2D _player;
    private RealmManager    _realmManager;

    // ─── Visual ──────────────────────────────────────────────────────────────
    private Line2D _line;

    // ─── Public ──────────────────────────────────────────────────────────────
    public bool IsTethered => _isTethered;

    // ─────────────────────────────────────────────────────────────────────────

    public override void _Ready()
    {
        _player = GetParent<CharacterBody2D>();

        _line = new Line2D
        {
            Width          = 2.5f,
            DefaultColor   = new Color(0.6f, 1.0f, 0.7f, 0.85f),
            ZIndex         = 10,
            Visible        = false,
            BeginCapMode   = Line2D.LineCapMode.Round,
            EndCapMode     = Line2D.LineCapMode.Round,
        };
        AddChild(_line);
    }

    public override void _Process(double delta)
    {
        if (!_isTethered) return;

        if (!IsInstanceValid(_targetNode))
        {
            DetachTether();
            return;
        }

        // Update tether line (points are relative to this node = relative to player)
        Vector2 offset = _targetNode.GlobalPosition - _player.GlobalPosition;
        _line.SetPointPosition(0, Vector2.Zero);
        _line.SetPointPosition(1, offset);

        // Subtle pulse on the line alpha
        float pulse = 0.7f + 0.3f * Mathf.Sin((float)Time.GetTicksMsec() * 0.006f);
        _line.DefaultColor = new Color(0.6f, 1.0f, 0.7f, pulse);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        // Resolve realm manager once
        if (_realmManager == null)
            _realmManager = GetTree().GetFirstNodeInGroup("realm_manager") as RealmManager;

        // ── Input ─────────────────────────────────────────────────────────────
        if (Input.IsActionJustPressed("tether") && !StoryOverlay.Active)
        {
            if (_isTethered)
                DetachTether();
            else
                TryAttach();
        }

        if (!_isTethered) return;

        // ── Validity checks every frame ───────────────────────────────────────
        if (!IsInstanceValid(_targetNode) || _targetNode.IsQueuedForDeletion())
        {
            DetachTether();
            return;
        }

        // Break if target can no longer accept a tether (ghosted enemy, wrong-realm Echo)
        if (!_target.CanTether())
        {
            DetachTether();
            return;
        }

        // Break on realm mismatch (target has a specific realm, player left it)
        if (_target.TetherRealm.HasValue && _realmManager != null)
        {
            if (_realmManager.CurrentRealm != _target.TetherRealm.Value)
            {
                DetachTether();
                return;
            }
        }

        // Break if stretched too far
        float dist = _player.GlobalPosition.DistanceTo(_targetNode.GlobalPosition);
        if (dist > BreakDistance)
        {
            DetachTether();
            return;
        }

        // ── Apply physics ─────────────────────────────────────────────────────
        if (_target.IsDynamicTarget)
            ApplyEnemyPull(dt);
        else
            ApplyPlayerPull(dt, dist);
    }

    // ─── Attachment ──────────────────────────────────────────────────────────

    private void TryAttach()
    {
        ITetherable nearest     = null;
        Node2D      nearestNode = null;
        float       nearestDist = TetherRange;

        ScanGroup("echo_body", ref nearest, ref nearestNode, ref nearestDist);
        ScanGroup("enemy",     ref nearest, ref nearestNode, ref nearestDist);

        if (nearest == null) return;

        _target     = nearest;
        _targetNode = nearestNode;
        _isTethered = true;

        // Initialise line with 2 points at origin
        _line.Points  = new Vector2[] { Vector2.Zero, Vector2.Zero };
        _line.Visible = true;

        nearest.OnTetherAttached(_player);
        GD.Print($"[Tether] Attached to {nearestNode.Name} ({(nearest.IsDynamicTarget ? "dynamic" : "static")}) dist={nearestDist:F0}");
    }

    private void ScanGroup(string group, ref ITetherable nearest, ref Node2D nearestNode, ref float nearestDist)
    {
        foreach (Node node in GetTree().GetNodesInGroup(group))
        {
            if (node is not ITetherable t) continue;
            if (node is not Node2D n2d)   continue;
            if (!t.CanTether())            continue;

            float d = _player.GlobalPosition.DistanceTo(n2d.GlobalPosition);
            if (d < nearestDist)
            {
                nearest     = t;
                nearestNode = n2d;
                nearestDist = d;
            }
        }
    }

    // ─── Detachment ──────────────────────────────────────────────────────────

    private void DetachTether()
    {
        if (!_isTethered) return;

        // Guard: only call OnTetherDetached if the target node is still valid
        if (_target != null && IsInstanceValid(_targetNode))
            _target.OnTetherDetached();

        _target     = null;
        _targetNode = null;
        _isTethered = false;
        _line.Visible = false;
        GD.Print("[Tether] Detached");
    }

    /// <summary>Forcibly breaks the tether (called on player death).</summary>
    public void BreakTether() => DetachTether();

    // ─── Physics helpers ─────────────────────────────────────────────────────

    /// <summary>Static target: spring-pull the player toward the Echo.</summary>
    private void ApplyPlayerPull(float dt, float dist)
    {
        // Only pull when player is at least a little distance away
        if (dist < 12.0f) return;

        Vector2 dir   = (_targetNode.GlobalPosition - _player.GlobalPosition).Normalized();
        float   force = SpringStrength * Mathf.Clamp(dist / TetherRange, 0.3f, 1.0f);
        _player.Velocity += dir * force * dt;
    }

    /// <summary>Dynamic target: pull the enemy toward the player; detect kill on impact.</summary>
    private void ApplyEnemyPull(float dt)
    {
        if (_targetNode is not CharacterBody2D enemy) return;

        Vector2 toPlayer = _player.GlobalPosition - enemy.GlobalPosition;
        if (toPlayer.Length() < 8.0f) return;

        Vector2 dir = toPlayer.Normalized();

        // Override enemy X velocity toward player
        enemy.Velocity = new Vector2(dir.X * EnemyPullSpeed, enemy.Velocity.Y);

        // Wall impact check is handled by Enemy._PhysicsProcess via IsDragged flag
        if (enemy is Enemy e)
            e.SetTetherDrag(true, dir);
    }
}
