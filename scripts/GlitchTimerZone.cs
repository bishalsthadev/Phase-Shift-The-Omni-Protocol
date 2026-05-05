using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Glitch Timer Zone (Sprint 6)
/// An Area2D that forces a realm shift when the player lingers inside it too long.
/// The countdown pauses when the player leaves and resumes on re-entry.
///
/// Editor: attach to Area2D. Set TimerDuration and TargetRealm in the Inspector.
/// The countdown text is drawn in world space above the zone.
///
/// Behaviour:
///   • Player enters  → countdown starts
///   • Player leaves  → countdown pauses
///   • Timer hits 0   → RealmManager.ForceShiftTo(TargetRealm), timer resets
///   • Overheat lock is bypassed by forced shifts
/// </summary>
public partial class GlitchTimerZone : Area2D
{
    [Export] public float     TimerDuration = 5.0f;
    [Export] public RealmType TargetRealm   = RealmType.Grid;
    [Export] public Color     ZoneColor     = new Color(0.5f, 0.0f, 1.0f, 0.12f);

    private bool  _playerInside = false;
    private float _elapsed      = 0f;
    private ColorRect _bg;

    // Cached font for _Draw
    private Font _font;

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
        BodyExited  += OnBodyExited;

        _font = ThemeDB.FallbackFont;

        // Zone background
        _bg = new ColorRect { Color = ZoneColor, ZIndex = -2 };
        var shape = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
        if (shape?.Shape is RectangleShape2D rect)
        {
            _bg.Size     = rect.Size;
            _bg.Position = -rect.Size / 2f;
        }
        AddChild(_bg);
    }

    public override void _Process(double delta)
    {
        if (!_playerInside) return;

        _elapsed += (float)delta;
        QueueRedraw();

        // Pulse zone color as timer progresses
        float danger = _elapsed / TimerDuration;
        _bg.Color = new Color(
            Mathf.Lerp(ZoneColor.R, 1.0f, danger * 0.5f),
            ZoneColor.G,
            Mathf.Lerp(ZoneColor.B, 0.0f, danger * 0.5f),
            Mathf.Lerp(ZoneColor.A, 0.3f, danger)
        );

        if (_elapsed >= TimerDuration)
        {
            TriggerForcedShift();
        }
    }

    public override void _Draw()
    {
        if (!_playerInside || _font == null) return;

        float remaining = Mathf.Max(0f, TimerDuration - _elapsed);
        string text     = $"⚡ {remaining:F1}s";

        // Draw background pill above zone center
        Vector2 textPos = new Vector2(0, -40);
        Color   textCol = remaining < 2f
            ? new Color(1f, 0.3f, 0.3f) // Red when nearly expired
            : new Color(0.9f, 0.8f, 1f);

        DrawString(_font, textPos, text, HorizontalAlignment.Center, -1, 13, textCol);
    }

    private void TriggerForcedShift()
    {
        _elapsed = 0f;
        QueueRedraw();

        // Reset zone color
        _bg.Color = ZoneColor;

        var rm = GetTree().GetFirstNodeInGroup("realm_manager") as RealmManager;
        if (rm == null) return;

        // Don't shift if already in the target realm
        if (rm.CurrentRealm == TargetRealm) return;

        rm.ForceShiftTo(TargetRealm);
        GD.Print($"[GlitchTimerZone] Forced shift to {TargetRealm}");
    }

    private void OnBodyEntered(Node2D body)
    {
        if (!body.IsInGroup("player")) return;
        _playerInside = true;
    }

    private void OnBodyExited(Node2D body)
    {
        if (!body.IsInGroup("player")) return;
        _playerInside = false;
        QueueRedraw(); // Clear drawn timer
        _bg.Color = ZoneColor;
    }
}
