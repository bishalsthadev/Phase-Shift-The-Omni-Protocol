using Godot;

/// <summary>
/// Phase-Shift — Drone Companion: Unit 0-R10N (Sprint 7)
/// Follows the player with a hover offset. Displays dialogue text
/// drawn in world space above the drone body.
///
/// Editor: add as a child of the level root (not the player).
/// The drone finds the player automatically via the "player" group.
///
/// API:
///   ShowDialogue(text, duration) — queues a message to display
///   OnPlayerDeath()              — call from GameManager to trigger death quip
///   OnShardCollected()           — call from Shard.cs to trigger shard quip
/// </summary>
public partial class Drone : Node2D
{
    // Follow settings
    [Export] public Vector2 HoverOffset  = new Vector2(28, -24); // Offset from player
    [Export] public float   FollowSpeed  = 4.5f;                 // Lerp speed
    [Export] public float   BobAmplitude = 3.0f;                 // Hover bob height
    [Export] public float   BobSpeed     = 2.5f;                 // Hover bob frequency

    // Dialogue settings
    [Export] public float DefaultDialogueDuration = 4.0f;

    // ── State ────────────────────────────────────────────────────────────────

    private Node2D   _player;
    private float    _bobTime      = 0f;
    private float    _dialogueTimer = 0f;
    private string   _dialogueText = "";
    private Godot.Collections.Array<string> _dialogueQueue = new();

    // Death quips (rotated through)
    private static readonly string[] DeathQuips =
    {
        "UNIT 0-R10N: Biological termination detected.\nSnap Protocol active. You were a perfect\nplatform height, Pilot.",
        "UNIT 0-R10N: [STATIC] ...I told you about\nthe floor gap. Statistically.",
        "UNIT 0-R10N: Death count updated. My\noptimism reserves are at 12%.",
        "UNIT 0-R10N: Don't worry. The Echo\nremembers what you forgot.",
        "UNIT 0-R10N: Initiating respawn sequence.\nYour previous self sends no regards.",
    };
    private int _deathQuipIndex = 0;

    // Shard quips
    private static readonly string[] ShardQuips =
    {
        "UNIT 0-R10N: Fragment detected.\nMy memory banks are... [STATIC]",
        "UNIT 0-R10N: Chronal Shard acquired.\n+1 to survival probability.",
        "UNIT 0-R10N: Interesting. This shard\npulses at the same frequency as regret.",
    };
    private int _shardQuipIndex = 0;

    // Drone body visual
    private ColorRect _body;
    private ColorRect _eye;

    // Cached font
    private Font _font;

    // ────────────────────────────────────────────────────────────────────────

    public override void _Ready()
    {
        AddToGroup("drone");
        _font = ThemeDB.FallbackFont;

        // Simple box body
        _body = new ColorRect
        {
            Size     = new Vector2(14, 10),
            Position = new Vector2(-7, -5),
            Color    = new Color(0.3f, 0.35f, 0.4f),
            ZIndex   = 5,
        };
        AddChild(_body);

        // Eye / sensor light
        _eye = new ColorRect
        {
            Size     = new Vector2(4, 4),
            Position = new Vector2(-2, -2),
            Color    = new Color(0.0f, 1.0f, 0.8f),
            ZIndex   = 6,
        };
        AddChild(_eye);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        // Find player
        if (_player == null || !IsInstanceValid(_player))
            _player = GetTree().GetFirstNodeInGroup("player") as Node2D;

        // Follow player
        if (_player != null)
        {
            _bobTime += dt * BobSpeed;
            float bob = Mathf.Sin(_bobTime) * BobAmplitude;

            Vector2 target = _player.GlobalPosition + HoverOffset + new Vector2(0, bob);
            GlobalPosition = GlobalPosition.Lerp(target, FollowSpeed * dt);
        }

        // Eye pulse
        if (_eye != null)
        {
            float eyePulse = 0.7f + 0.3f * Mathf.Sin(_bobTime * 1.5f);
            _eye.Modulate = new Color(1f, 1f, 1f, eyePulse);
        }

        // Dialogue timer
        if (_dialogueTimer > 0)
        {
            _dialogueTimer -= dt;
            if (_dialogueTimer <= 0)
            {
                _dialogueText = "";
                QueueRedraw();
                // Dequeue next message if any
                if (_dialogueQueue.Count > 0)
                {
                    string next = _dialogueQueue[0];
                    _dialogueQueue.RemoveAt(0);
                    DisplayDialogue(next, DefaultDialogueDuration);
                }
            }
        }
    }

    public override void _Draw()
    {
        if (_dialogueText == "" || _font == null) return;

        // Background panel
        var lines  = _dialogueText.Split('\n');
        float lineH = 14f;
        float w     = 160f;
        float h     = lines.Length * lineH + 10f;
        var   panelRect = new Rect2(-w / 2f, -h - 16f, w, h);

        DrawRect(panelRect, new Color(0f, 0f, 0f, 0.7f));
        DrawRect(panelRect, new Color(0f, 1f, 0.8f, 0.4f), false, 1.5f);

        // Text
        for (int i = 0; i < lines.Length; i++)
        {
            DrawString(_font,
                new Vector2(-w / 2f + 6f, panelRect.Position.Y + (i + 1) * lineH),
                lines[i], HorizontalAlignment.Left, (int)w - 12, 11,
                new Color(0.85f, 1f, 0.95f));
        }
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>Shows dialogue text above the drone for a given duration.</summary>
    public void ShowDialogue(string text, float duration = -1f)
    {
        if (duration < 0) duration = DefaultDialogueDuration;

        if (_dialogueTimer > 0)
        {
            // Something is already showing — queue this
            _dialogueQueue.Add(text);
            return;
        }

        DisplayDialogue(text, duration);
    }

    /// <summary>Call when the player dies to show a death quip.</summary>
    public void OnPlayerDeath()
    {
        string quip = DeathQuips[_deathQuipIndex % DeathQuips.Length];
        _deathQuipIndex++;
        ShowDialogue(quip, 5.0f);
    }

    /// <summary>Call when a shard is collected to show a shard quip.</summary>
    public void OnShardCollected()
    {
        string quip = ShardQuips[_shardQuipIndex % ShardQuips.Length];
        _shardQuipIndex++;
        ShowDialogue(quip, 3.5f);
    }

    // ── Private ──────────────────────────────────────────────────────────────

    private void DisplayDialogue(string text, float duration)
    {
        _dialogueText  = text;
        _dialogueTimer = duration;
        QueueRedraw();
    }
}
