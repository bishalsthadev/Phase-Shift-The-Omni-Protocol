using Godot;

/// <summary>
/// Phase-Shift — Level exit portal.
/// Attach to an Area2D node. Watches shard collection and shows
/// locked/unlocked state. On player entry, loads the next level
/// (or triggers ending if IsFinalLevel is true).
/// </summary>
public partial class LevelExit : Area2D
{
    [Export] public bool IsFinalLevel = false;

    private static readonly Color ColUnlocked = new Color(0.20f, 0.90f, 0.30f, 0.85f);
    private static readonly Color ColLocked   = new Color(0.45f, 0.45f, 0.45f, 0.75f);

    private ColorRect _bg;
    private Label     _label;
    private bool      _entered = false;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask  = 4;
        Monitoring     = true;

        // Collision shape
        var cs = new CollisionShape2D
        {
            Position = new Vector2(0, -16),
            Shape    = new RectangleShape2D { Size = new Vector2(20, 32) },
        };
        AddChild(cs);

        // Background rect (portal visual)
        _bg = new ColorRect
        {
            Size     = new Vector2(20, 32),
            Position = new Vector2(-10, -32),
            Color    = ColLocked,
        };
        AddChild(_bg);

        // Label above portal
        _label = new Label { Position = new Vector2(-14, -44) };
        LevelBase.SetPixelFont(_label, 7);
        AddChild(_label);

        // Subscribe to shard updates
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ShardsUpdated += _ => UpdateVisual();
            GameManager.Instance.CoinsUpdated  += _ => UpdateVisual();
        }

        BodyEntered += OnBodyEntered;
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        var gm = GameManager.Instance;
        if (_bg == null) return;

        if (gm == null)
        {
            _bg.Color    = ColUnlocked;
            _label.Text  = "DATA RELAY";
            return;
        }

        bool unlocked;
        string lockText;

        if (gm.TotalShards > 0)
        {
            unlocked = gm.ShardCount >= gm.TotalShards;
            lockText = $"◈{gm.ShardCount}/{gm.TotalShards} SHARDS";
        }
        else if (gm.TotalCoins > 0)
        {
            unlocked = gm.CoinCount >= gm.TotalCoins;
            lockText = $"◈{gm.CoinCount}/{gm.TotalCoins} SHARDS";
        }
        else
        {
            unlocked = true;
            lockText = "";
        }

        _bg.Color   = unlocked ? ColUnlocked : ColLocked;
        _label.Text = unlocked ? "DATA RELAY" : lockText;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_entered || !body.IsInGroup("player")) return;

        var gm = GameManager.Instance;
        if (gm == null) return;

        // Check lock condition
        if (gm.TotalShards > 0 && gm.ShardCount < gm.TotalShards) return;
        if (gm.TotalShards == 0 && gm.TotalCoins > 0 && gm.CoinCount < gm.TotalCoins) return;

        _entered = true;

        if (IsFinalLevel)
            EndingManager.Instance?.TriggerEnding();
        else
            gm.LoadNextLevel();
    }
}
