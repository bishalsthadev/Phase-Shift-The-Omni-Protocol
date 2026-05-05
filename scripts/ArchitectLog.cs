using Godot;

/// <summary>
/// Echo Realm — Architect's Log collectible.
/// An Area2D that displays a typewriter StoryOverlay when the player touches it,
/// then increments the log counter in GameManager.
/// </summary>
public partial class ArchitectLog : Area2D
{
    private static readonly PackedScene OverlayScene =
        GD.Load<PackedScene>("res://scenes/story_overlay.tscn");

    // Set these in the Inspector when placing the node manually in a scene.
    [Export] public int    LogIndex = 0;
    [Export(PropertyHint.MultilineText)] public string LogText = "";

    private int    _index;
    private string _logText;
    private bool   _collected = false;

    public void Init(int index, string logText)
    {
        _index   = index;
        _logText = logText;
    }

    public override void _Ready()
    {
        // Use exported properties if Init() was not called (manual scene placement)
        if (_index == 0 && LogIndex != 0)              _index   = LogIndex;
        if (string.IsNullOrEmpty(_logText) && !string.IsNullOrEmpty(LogText)) _logText = LogText;

        CollisionLayer = 0;
        CollisionMask  = 4;   // player layer
        Monitoring     = true;

        // Collision circle
        var cs = new CollisionShape2D();
        cs.Shape = new CircleShape2D { Radius = 8f };
        AddChild(cs);

        // Visual: coin.png tinted cyan-purple (log colour)
        var frames = new SpriteFrames();
        frames.AddAnimation("spin");
        var tex = GD.Load<Texture2D>("res://assets/sprites/coin.png");
        for (int i = 0; i < 12; i++)
            frames.AddFrame("spin", new AtlasTexture
            {
                Atlas  = tex,
                Region = new Rect2(i * 16, 0, 16, 16),
            });
        frames.SetAnimationSpeed("spin", 8f);

        var anim = new AnimatedSprite2D
        {
            Name         = "Visual",
            SpriteFrames = frames,
            Animation    = "spin",
            Modulate     = new Color(0.55f, 0.85f, 1.0f),   // cyan tint = log
        };
        anim.Play();
        AddChild(anim);

        // "📡" label above the sprite so players know it's a log
        var lbl = new Label { Text = "📡", Position = new Vector2(-6, -20) };
        LevelBase.SetPixelFont(lbl, 8);
        AddChild(lbl);

        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_collected || !body.IsInGroup("player")) return;
        _collected = true;

        GetNodeOrNull<AnimatedSprite2D>("Visual")?.Hide();
        GetNodeOrNull<CollisionShape2D>("%CollisionShape2D")?.SetDeferred("disabled", true);

        // Block player input while overlay is shown
        StoryOverlay.Active = true;

        var overlay = OverlayScene?.Instantiate<StoryOverlay>();
        if (overlay == null)
        {
            // Fallback: just count the log without showing overlay
            GameManager.Instance?.AddLog(_index);
            QueueFree();
            return;
        }

        GetTree().Root.AddChild(overlay);
        overlay.ShowLog($"ARCHITECT'S LOG #{_index}", _logText, () =>
        {
            StoryOverlay.Active = false;
            GameManager.Instance?.AddLog(_index);
            QueueFree();
        });
    }
}
