using Godot;

/// <summary>
/// Phase-Shift — Trigger Mechanism (Sprint 7)
/// Toggles a linked node (door, platform, barrier) when activated/deactivated.
/// Typically driven by a PressurePlate, but can also be called directly.
///
/// Editor: attach to any Node2D. Set TargetPath to the node you want to control.
/// The target node's visibility and PhysicsBody2D collision are toggled.
///
/// InvertBehavior = false (default):
///   Activated   → target APPEARS / becomes solid   (platform rises)
///   Deactivated → target HIDES  / becomes passable (platform lowers)
///
/// InvertBehavior = true:
///   Activated   → target HIDES  / becomes passable (door opens)
///   Deactivated → target APPEARS / becomes solid   (door closes)
///
/// OneTimeUse: once activated, stays active permanently (e.g. unlocked door).
/// </summary>
public partial class TriggerMechanism : Node2D
{
    [Export] public NodePath TargetPath;
    [Export] public bool     InvertBehavior = false; // true = activated means hidden
    [Export] public bool     OneTimeUse     = false;
    [Export] public float    TransitionTime = 0.25f; // Tween duration in seconds

    private Node2D _target;
    private bool   _activated  = false;
    private bool   _usedUp     = false;

    public override void _Ready()
    {
        if (TargetPath != null && !TargetPath.IsEmpty)
            _target = GetNodeOrNull<Node2D>(TargetPath);

        // Set initial visual state (deactivated by default)
        ApplyState(false, false);
    }

    /// <summary>Activate the mechanism (e.g. plate pressed).</summary>
    public void Activate()
    {
        if (_usedUp) return;

        _activated = true;
        ApplyState(true, true);

        if (OneTimeUse)
            _usedUp = true;

        GD.Print($"[TriggerMechanism] Activated → {TargetPath}");
    }

    /// <summary>Deactivate the mechanism (e.g. plate released).</summary>
    public void Deactivate()
    {
        if (_usedUp) return; // OneTimeUse stays activated

        _activated = false;
        ApplyState(false, true);

        GD.Print($"[TriggerMechanism] Deactivated → {TargetPath}");
    }

    private void ApplyState(bool activated, bool animate)
    {
        if (_target == null) return;

        // Determine whether the target should be visible/solid
        bool makeVisible = InvertBehavior ? !activated : activated;

        if (animate)
        {
            var tween = GetTree().CreateTween();
            tween.TweenProperty(_target, "modulate:a", makeVisible ? 1.0f : 0.0f, TransitionTime)
                 .SetTrans(Tween.TransitionType.Sine);
            tween.TweenCallback(Callable.From(() => FinishApply(makeVisible)));
        }
        else
        {
            _target.Modulate = new Color(1f, 1f, 1f, makeVisible ? 1.0f : 0.0f);
            FinishApply(makeVisible);
        }
    }

    private void FinishApply(bool makeVisible)
    {
        if (_target == null) return;

        _target.Visible = makeVisible;

        // Toggle collision for physics bodies
        if (_target is PhysicsBody2D body)
        {
            uint savedLayer = body.CollisionLayer;
            body.CollisionLayer = makeVisible ? savedLayer : 0;
            body.CollisionMask  = makeVisible ? body.CollisionMask : 0;
        }
    }

    public bool IsActivated => _activated;
}
