using Godot;

/// <summary>
/// Echo Realm — Camera Follow Controller (C#)
/// Phase 5: Game Feel and Polish
///
/// Smooth follow with horizontal look-ahead based on player velocity.
/// </summary>
public partial class CameraController : Camera2D
{
    [Export] public CharacterBody2D Target              { get; set; }
    [Export] public float           SmoothSpeed         { get; set; } = 6.0f;
    [Export] public float           LookAheadDistance   { get; set; } = 32.0f;
    [Export] public float           LookAheadSpeed      { get; set; } = 4.0f;

    private Vector2 _lookAhead = Vector2.Zero;

    public override void _Ready()
    {
        // Fallback: find player by group if export didn't resolve
        if (Target == null)
            Target = GetTree().GetFirstNodeInGroup("player") as CharacterBody2D;

        // Snap to player immediately — no initial lerp flash
        if (Target != null)
            GlobalPosition = Target.GlobalPosition;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Target == null) return;

        float dt   = (float)delta;
        float velX = Target.Velocity.X;

        Vector2 desiredLookAhead = new Vector2(
            Mathf.Abs(velX) > 10.0f ? Mathf.Sign(velX) * LookAheadDistance : 0.0f,
            0.0f
        );

        _lookAhead    = _lookAhead.Lerp(desiredLookAhead, LookAheadSpeed * dt);
        GlobalPosition = GlobalPosition.Lerp(
            Target.GlobalPosition + _lookAhead,
            SmoothSpeed * dt
        );
    }
}
