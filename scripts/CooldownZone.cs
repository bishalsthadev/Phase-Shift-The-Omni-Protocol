using Godot;

/// <summary>
/// Phase-Shift — Cooldown Zone (Sprint 4)
/// An Area2D that instantly resets the RealmManager's overheat state
/// when the player walks into it. Place in levels where the designer
/// wants to give the player a breather or a strategic reset point.
///
/// Editor: attach this script to an Area2D node. Set the collision shape
/// to cover the desired floor area. The zone is invisible by default;
/// add a ColorRect child if you want a visual indicator.
/// </summary>
public partial class CooldownZone : Area2D
{
    [Export] public bool ShowVisual = true;
    [Export] public Color ZoneColor = new Color(0.0f, 1.0f, 0.8f, 0.15f);

    private ColorRect _visual;

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;

        if (ShowVisual)
        {
            _visual = new ColorRect
            {
                Color  = ZoneColor,
                ZIndex = -2,
            };
            // Size the rect to match the first collision shape if present
            var shape = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
            if (shape?.Shape is RectangleShape2D rect)
            {
                _visual.Size     = rect.Size;
                _visual.Position = -rect.Size / 2f;
            }
            AddChild(_visual);
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (!body.IsInGroup("player")) return;

        var rm = GetTree().GetFirstNodeInGroup("realm_manager") as RealmManager;
        if (rm == null) return;

        // Only reset if actually overheated — no point triggering otherwise
        if (!rm.IsOverheated) return;

        rm.ResetOverheat();
        GD.Print("[CooldownZone] Overheat reset");

        // Brief visual pulse to confirm the reset
        if (_visual != null)
        {
            var tween = GetTree().CreateTween();
            tween.TweenProperty(_visual, "color:a", 0.6f, 0.1f);
            tween.TweenProperty(_visual, "color:a", ZoneColor.A, 0.4f);
        }
    }
}
