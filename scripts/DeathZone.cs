using Godot;

/// <summary>
/// Phase-Shift — Death Zone trigger.
/// Attach to an Area2D node. Any body in the "player" group that enters
/// will trigger GameManager.RegisterDeath().
/// </summary>
public partial class DeathZone : Area2D
{
    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask  = 4; // player layer
        Monitoring     = true;
        BodyEntered   += OnBodyEntered;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body.IsInGroup("player"))
            GameManager.Instance?.RegisterDeath();
    }
}
