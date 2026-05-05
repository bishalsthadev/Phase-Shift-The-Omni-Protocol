using Godot;

/// <summary>
/// Phase-Shift — Ending Manager
/// Autoload singleton. Tracks lifetime stats (shards + logs across all levels)
/// and shows the appropriate ending screen when the player finishes Chamber 3.
///
/// Add to project.godot as an autoload named "EndingManager".
///
/// Three endings (per GDD):
///   1. The Stabilizer   — standard completion
///   2. The Sacrifice    — all shards collected across all levels
///   3. Architect's Legacy — all shards + all architect logs (100%)
/// </summary>
public partial class EndingManager : Node
{
    public static EndingManager Instance { get; private set; }

    // Accumulated across level loads (not reset per level)
    public int LifetimeShardsCollected { get; private set; } = 0;
    public int LifetimeShardsTotal     { get; private set; } = 0;
    public int LifetimeLogsCollected   { get; private set; } = 0;
    public int LifetimeLogsTotal       { get; private set; } = 0;

    // Ending overlay state
    private CanvasLayer _overlay;
    private Label       _titleLabel;
    private Label       _bodyLabel;
    private Label       _promptLabel;
    private bool        _shown = false;

    public override void _Ready()
    {
        Instance = this;
    }

    // ── Called by GameManager when a level completes ──────────────────────────

    /// <summary>
    /// Call at the END of each level (before loading next scene) to accumulate stats.
    /// </summary>
    public void RecordLevelStats(int shardsGot, int shardsTotal, int logsGot, int logsTotal)
    {
        LifetimeShardsCollected += shardsGot;
        LifetimeShardsTotal     += shardsTotal;
        LifetimeLogsCollected   += logsGot;
        LifetimeLogsTotal       += logsTotal;
    }

    /// <summary>
    /// Call when the player exits Chamber 3 (the final level).
    /// Determines which ending to show based on lifetime stats.
    /// </summary>
    public void TriggerEnding()
    {
        if (_shown) return;
        _shown = true;

        bool allShards = LifetimeShardsTotal > 0
            && LifetimeShardsCollected >= LifetimeShardsTotal;
        bool allLogs = LifetimeLogsTotal > 0
            && LifetimeLogsCollected >= LifetimeLogsTotal;

        string title, body;

        if (allShards && allLogs)
        {
            // Ending 3: Architect's Legacy (hidden)
            title = "THE ARCHITECT'S LEGACY";
            body  =
                "You understand now.\n\n" +
                "The Architect is you — a future echo,\n" +
                "looping back to warn yourself.\n\n" +
                "You destroy the Anchor.\n" +
                "Not to save one world.\n" +
                "To let both of them breathe.\n\n" +
                "The Fringe drifts apart — gently, finally.\n\n" +
                "UNIT 0-R10N: \"Loop terminated.\n" +
                "You are the first version of yourself\n" +
                "to make it out. I am... glad, Pilot.\"";
        }
        else if (allShards)
        {
            // Ending 2: The Sacrifice (hard)
            title = "THE SACRIFICE";
            body  =
                "The Anchor needs one final fragment.\n\n" +
                "You remove your Phase-Rig.\n" +
                "The last Chronal Shard — yourself.\n\n" +
                "Kaelen becomes a permanent Echo.\n" +
                "A bridge between both worlds.\n" +
                "Neither alive. Neither gone.\n\n" +
                "The planet is saved.\n" +
                "You are the floor others stand on.\n\n" +
                "UNIT 0-R10N: \"...I will remember\n" +
                "the shape of you, Pilot.\"";
        }
        else
        {
            // Ending 1: The Stabilizer (standard)
            title = "THE STABILIZER";
            body  =
                "The Anchor holds.\n\n" +
                "You chose one world to save.\n" +
                "The other fades — slowly, quietly.\n\n" +
                "The credits roll over a silent planet.\n" +
                "One sun. One sky.\n" +
                "No echoes.\n\n" +
                "UNIT 0-R10N: \"Mission complete.\n" +
                "Shard recovery: " + LifetimeShardsCollected + "/" + LifetimeShardsTotal + ".\n" +
                "You could have saved more, Pilot.\"";
        }

        ShowEndingScreen(title, body);
    }

    // ── Screen construction ───────────────────────────────────────────────────

    private void ShowEndingScreen(string title, string body)
    {
        _overlay = new CanvasLayer { Layer = 30 };
        AddChild(_overlay);

        // Full black background
        var bg = new ColorRect
        {
            Color           = Colors.Black,
            AnchorRight     = 1,
            AnchorBottom    = 1,
            OffsetRight     = 0,
            OffsetBottom    = 0,
            GrowHorizontal  = Control.GrowDirection.Both,
            GrowVertical    = Control.GrowDirection.Both,
        };
        _overlay.AddChild(bg);

        // Title
        _titleLabel = new Label
        {
            Text                = title,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate            = new Color(0.9f, 0.7f, 0.2f),
            AnchorLeft          = 0.1f,
            AnchorRight         = 0.9f,
            AnchorTop           = 0.15f,
            AnchorBottom        = 0.3f,
        };
        LevelBase.SetPixelFont(_titleLabel, 14);
        _overlay.AddChild(_titleLabel);

        // Body
        _bodyLabel = new Label
        {
            Text                = body,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode        = TextServer.AutowrapMode.Word,
            Modulate            = new Color(0.85f, 0.9f, 0.85f),
            AnchorLeft          = 0.1f,
            AnchorRight         = 0.9f,
            AnchorTop           = 0.32f,
            AnchorBottom        = 0.85f,
        };
        LevelBase.SetPixelFont(_bodyLabel, 9);
        _overlay.AddChild(_bodyLabel);

        // Prompt
        _promptLabel = new Label
        {
            Text                = "[ SPACE — Return to Main Menu ]",
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate            = new Color(0.5f, 0.5f, 0.5f, 0f),
            AnchorLeft          = 0.1f,
            AnchorRight         = 0.9f,
            AnchorTop           = 0.88f,
            AnchorBottom        = 0.95f,
        };
        LevelBase.SetPixelFont(_promptLabel, 8);
        _overlay.AddChild(_promptLabel);

        // Fade in title, then body, then prompt
        var tween = GetTree().CreateTween();
        tween.TweenProperty(_titleLabel, "modulate:a", 0f, 0f); // start invisible
        tween.TweenProperty(_bodyLabel,  "modulate:a", 0f, 0f);
        tween.TweenInterval(0.5f);
        tween.TweenProperty(_titleLabel, "modulate:a", 1f, 1.5f);
        tween.TweenInterval(0.5f);
        tween.TweenProperty(_bodyLabel,  "modulate:a", 1f, 2.0f);
        tween.TweenInterval(1.0f);
        tween.TweenProperty(_promptLabel, "modulate:a", 1f, 1.0f);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!_shown) return;
        if (@event.IsActionPressed("jump") || @event.IsActionPressed("ui_accept"))
        {
            // Reset lifetime stats for new run
            LifetimeShardsCollected = 0;
            LifetimeShardsTotal     = 0;
            LifetimeLogsCollected   = 0;
            LifetimeLogsTotal       = 0;
            _shown = false;

            _overlay?.QueueFree();
            GetTree().ChangeSceneToFile("res://scenes/main_menu.tscn");
        }
    }
}
