using Godot;

/// <summary>
/// Phase-Shift — Pressure Plate (Sprint 7)
/// Detects weight from the player OR an Echo body.
/// When at least one valid body is on the plate → Pressed.
/// When all bodies leave → Released.
///
/// Editor: attach to a Node2D. It creates its own Area2D, collision shape,
/// and visual ColorRects at runtime. Export TriggerPath to link a TriggerMechanism.
///
/// Signals: Pressed, Released (connect from linked TriggerMechanism or directly).
/// </summary>
public partial class PressurePlate : Node2D
{
    // Link to a TriggerMechanism in the scene
    [Export] public NodePath TriggerPath;

    // Plate size in pixels
    [Export] public Vector2 PlateSize = new Vector2(32, 8);

    // Colors for unpressed / pressed states
    [Export] public Color UnpressedColor = new Color(0.6f, 0.6f, 0.6f);
    [Export] public Color PressedColor   = new Color(0.2f, 1.0f, 0.4f);

    [Signal] public delegate void PressedEventHandler();
    [Signal] public delegate void ReleasedEventHandler();

    private int       _bodyCount = 0;
    private bool      _isPressed = false;
    private ColorRect _plate;
    private ColorRect _indicator; // Small indicator that shows press state

    public override void _Ready()
    {
        // Visual — plate base
        _plate = new ColorRect
        {
            Size     = PlateSize,
            Position = -PlateSize / 2f,
            Color    = UnpressedColor,
            ZIndex   = 1,
        };
        AddChild(_plate);

        // Indicator dot on top
        _indicator = new ColorRect
        {
            Size     = new Vector2(6, 4),
            Position = new Vector2(-3, -PlateSize.Y / 2f - 4),
            Color    = new Color(1f, 1f, 1f, 0.5f),
            ZIndex   = 2,
        };
        AddChild(_indicator);

        // Detection area (slightly larger than plate to catch players standing near edge)
        var area = new Area2D { CollisionLayer = 0, CollisionMask = 0xFFFFFFFF };
        var areaShape = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = PlateSize + new Vector2(4, 12) },
            Position = new Vector2(0, -PlateSize.Y / 2f - 2),
        };
        area.AddChild(areaShape);
        area.BodyEntered += OnBodyEntered;
        area.BodyExited  += OnBodyExited;
        AddChild(area);
    }

    private void OnBodyEntered(Node2D body)
    {
        if (!IsValidWeight(body)) return;

        _bodyCount++;
        if (!_isPressed)
            SetPressed(true);
    }

    private void OnBodyExited(Node2D body)
    {
        if (!IsValidWeight(body)) return;

        _bodyCount = Mathf.Max(0, _bodyCount - 1);
        if (_isPressed && _bodyCount == 0)
            SetPressed(false);
    }

    private bool IsValidWeight(Node2D body)
    {
        return body.IsInGroup("player") || body.IsInGroup("echo_body");
    }

    private void SetPressed(bool pressed)
    {
        _isPressed = pressed;

        // Visual update
        _plate.Color = pressed ? PressedColor : UnpressedColor;

        // Indicator pulse
        var tween = GetTree().CreateTween();
        tween.TweenProperty(_indicator, "color:a", pressed ? 1.0f : 0.5f, 0.1f);

        // Plate squish animation
        Vector2 squish = pressed
            ? new Vector2(1.1f, 0.7f)
            : new Vector2(1.0f, 1.0f);
        tween.TweenProperty(_plate, "scale", squish, 0.08f)
             .SetTrans(Tween.TransitionType.Back);
        tween.TweenProperty(_plate, "scale", Vector2.One, 0.12f);

        // Notify linked trigger
        if (TriggerPath != null && !TriggerPath.IsEmpty)
        {
            var trigger = GetNodeOrNull<TriggerMechanism>(TriggerPath);
            if (trigger != null)
            {
                if (pressed) trigger.Activate();
                else         trigger.Deactivate();
            }
        }

        // Emit signal for other listeners
        if (pressed) EmitSignal(SignalName.Pressed);
        else         EmitSignal(SignalName.Released);

        GD.Print($"[PressurePlate] {(pressed ? "Pressed" : "Released")} (bodies: {_bodyCount})");
    }

    public bool IsPressed => _isPressed;
}
