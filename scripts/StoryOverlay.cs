using Godot;
using System;

/// <summary>
/// Echo Realm — Story / Log overlay with typewriter effect.
/// Instantiated at runtime by ArchitectLog and LevelBase.
/// A CanvasLayer (layer 20) that:
///  - Dims the screen with a semi-transparent background
///  - Reveals body text character-by-character (typewriter, 40 chars/s)
///  - Waits for Space / Joypad South to dismiss
///  - Calls the onDismiss callback then queues itself for deletion
/// </summary>
public partial class StoryOverlay : CanvasLayer
{
    /// <summary>True while an overlay is visible — PlayerMovement checks this to block input.</summary>
    public static bool Active { get; set; } = false;

    private const float CharsPerSec = 40f;

    private Label  _titleLabel;
    private Label  _bodyLabel;
    private Label  _footerLabel;
    private string _fullText    = "";
    private float  _charTimer   = 0f;
    private float  _charsShown  = 0f;
    private bool   _textDone    = false;
    private bool   _dismissed   = false;
    private Action _onDismiss;

    public override void _Ready()
    {
        Layer = 20;

        // Dark background
        var bg = new ColorRect
        {
            Color    = new Color(0f, 0f, 0f, 0.78f),
            Size     = new Vector2(320, 180),
            Position = Vector2.Zero,
        };
        AddChild(bg);

        // Title
        _titleLabel = new Label
        {
            Position             = new Vector2(20, 30),
            AutowrapMode         = TextServer.AutowrapMode.WordSmart,
        };
        LevelBase.SetPixelFont(_titleLabel, 10);
        _titleLabel.Modulate = new Color(0.55f, 0.85f, 1.0f);
        AddChild(_titleLabel);

        // Body
        _bodyLabel = new Label
        {
            Position             = new Vector2(20, 55),
            Size                 = new Vector2(280, 90),
            AutowrapMode         = TextServer.AutowrapMode.WordSmart,
        };
        LevelBase.SetPixelFont(_bodyLabel, 8);
        _bodyLabel.Modulate = new Color(0.9f, 0.9f, 0.9f);
        AddChild(_bodyLabel);

        // Footer
        _footerLabel = new Label
        {
            Text     = "[ SPACE ]  Continue",
            Position = new Vector2(100, 155),
            Modulate = new Color(0.7f, 0.7f, 0.7f, 0f),  // hidden until text done
        };
        LevelBase.SetPixelFont(_footerLabel, 7);
        AddChild(_footerLabel);
    }

    /// <summary>
    /// Begin showing the overlay. Calls onDismiss when the player dismisses it.
    /// </summary>
    public void ShowLog(string title, string body, Action onDismiss)
    {
        _titleLabel.Text = title;
        _fullText        = body;
        _bodyLabel.Text  = "";
        _charsShown      = 0f;
        _charTimer       = 0f;
        _textDone        = false;
        _dismissed       = false;
        _onDismiss       = onDismiss;
        Active           = true;
    }

    public override void _Process(double delta)
    {
        if (_dismissed) return;

        // Typewriter
        if (!_textDone)
        {
            _charsShown += CharsPerSec * (float)delta;
            int shown = Mathf.Min((int)_charsShown, _fullText.Length);
            _bodyLabel.Text = _fullText.Substring(0, shown);

            if (shown >= _fullText.Length)
            {
                _textDone = true;
                // Fade in footer hint
                var tween = CreateTween();
                tween.TweenProperty(_footerLabel, "modulate:a", 1.0f, 0.3f);
            }
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_dismissed) return;

        if (@event.IsActionPressed("jump"))   // Space / Joypad South
        {
            if (!_textDone)
            {
                // Skip typewriter — show all text immediately
                _charsShown     = _fullText.Length;
                _bodyLabel.Text = _fullText;
                _textDone       = true;
                _footerLabel.Modulate = new Color(0.7f, 0.7f, 0.7f, 1f);
                GetViewport().SetInputAsHandled();
                return;
            }

            // Dismiss
            _dismissed = true;
            Active     = false;
            _onDismiss?.Invoke();
            QueueFree();
            GetViewport().SetInputAsHandled();
        }
    }
}
