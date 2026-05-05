using Godot;
using PhaseShift;

/// <summary>
/// Echo Realm — Game Manager (Autoload Singleton)
/// Tracks coins, deaths, logs, level index and handles respawn + scene transitions.
/// </summary>
public partial class GameManager : Node
{
    public static GameManager Instance { get; private set; }

    private static readonly string[] Levels = new[]
    {
        "res://scenes/tutorial.tscn",
        "res://scenes/chamber_1.tscn",
        "res://scenes/chamber_2.tscn",
        "res://scenes/chamber_3.tscn",
    };

    public int     LevelIndex   { get; private set; } = 0;
    public int     CoinCount    { get; private set; } = 0;
    public int     TotalCoins   { get; private set; } = 0;
    public int     ShardCount   { get; private set; } = 0;
    public int     TotalShards  { get; private set; } = 0;
    public int     DeathCount   { get; private set; } = 0;
    public int     LogCount     { get; private set; } = 0;
    public int     TotalLogs    { get; private set; } = 0;
    public Vector2 SpawnPoint   { get; set; }         = new Vector2(24, 128);
    public bool    IsInvincible => _invincibilityTimer > 0;

    private double _invincibilityTimer = 0;

    [Signal] public delegate void CoinsUpdatedEventHandler(int total);
    [Signal] public delegate void ShardsUpdatedEventHandler(int total);
    [Signal] public delegate void DeathsUpdatedEventHandler(int total);
    [Signal] public delegate void LogsUpdatedEventHandler(int total);

    private AudioStreamPlayer _music;

    public override void _Ready()
    {
        Instance = this;

        // Persistent background music across scene changes
        _music = new AudioStreamPlayer();
        _music.Stream   = GD.Load<AudioStream>("res://assets/music/time_for_adventure.mp3");
        _music.VolumeDb = -12.0f;
        _music.Autoplay = true;
        AddChild(_music);
    }

    public override void _Process(double delta)
    {
        if (_invincibilityTimer > 0) _invincibilityTimer -= delta;
    }

    // ── Coins ─────────────────────────────────────────────────────────────────

    public void SetTotalCoins(int total)
    {
        TotalCoins = total;
        UpdateHUD();
    }

    public void AddCoin()
    {
        CoinCount++;
        EmitSignal(SignalName.CoinsUpdated, CoinCount);
        UpdateHUD();
    }

    // ── Chronal Shards ────────────────────────────────────────────────────────

    public void SetTotalShards(int total)
    {
        TotalShards = total;
        UpdateHUD();
    }

    public void AddShard()
    {
        ShardCount++;
        EmitSignal(SignalName.ShardsUpdated, ShardCount);
        UpdateHUD();

        // Notify drone companion
        var drone = GetTree().GetFirstNodeInGroup("drone") as Drone;
        drone?.OnShardCollected();
    }

    // ── Architect's Logs ──────────────────────────────────────────────────────

    public void SetTotalLogs(int total)
    {
        TotalLogs = total;
        UpdateHUD();
    }

    public void AddLog(int index)
    {
        LogCount++;
        EmitSignal(SignalName.LogsUpdated, LogCount);
        UpdateHUD();
    }

    // ── Deaths / Respawn ──────────────────────────────────────────────────────

    public void RegisterDeath()
    {
        if (IsInvincible) return;

        GD.Print("RegisterDeath: Starting death registration");

        // Get player position and current realm before respawning
        var player = GetTree().GetFirstNodeInGroup("player") as CharacterBody2D;
        Vector2 deathPosition = player?.GlobalPosition ?? SpawnPoint;

        var rm = GetTree().GetFirstNodeInGroup("realm_manager") as RealmManager;
        RealmType deathRealm = rm?.CurrentRealm ?? PhaseShift.RealmType.Growth;

        GD.Print($"RegisterDeath: Player at {deathPosition}, realm {deathRealm}");

        // Break any active Kinetic Tether before respawning
        if (player is PlayerMovement pm) pm.BreakTether();

        // Notify drone companion
        var drone = GetTree().GetFirstNodeInGroup("drone") as Drone;
        drone?.OnPlayerDeath();

        // Respawn and set invincibility FIRST — Echo creation must not block this
        _invincibilityTimer = 1.5;   // 1.5 s grace period after each death
        DeathCount++;
        EmitSignal(SignalName.DeathsUpdated, DeathCount);
        UpdateHUD();
        RespawnPlayer();

        // Create Echo at death position (after respawn so player is already safe)
        if (EchoManager.Instance != null)
        {
            GD.Print("RegisterDeath: Creating Echo");
            bool inHazard = IsPositionInHazard(deathPosition);
            EchoManager.Instance.CreateEcho(deathPosition, deathRealm, inHazard);
        }
        else
        {
            GD.PrintErr("RegisterDeath: EchoManager.Instance is null!");
        }
    }

    /// <summary>
    /// Checks if a position is in a hazard (lava, spikes, etc.).
    /// Simple implementation - can be expanded with actual hazard detection.
    /// </summary>
    private bool IsPositionInHazard(Vector2 position)
    {
        // For now, check if position is below a certain Y threshold (void)
        if (position.Y > 200f)
            return true;

        // TODO: Add actual hazard detection (Area2D with hazard group)
        // This would check for overlapping hazard areas

        return false;
    }

    public void RespawnPlayer()
    {
        GD.Print("RespawnPlayer: Starting respawn");

        var player = GetTree().GetFirstNodeInGroup("player") as CharacterBody2D;
        if (player == null)
        {
            GD.PrintErr("RespawnPlayer: Player not found!");
            return;
        }

        GD.Print($"RespawnPlayer: Moving player from {player.GlobalPosition} to {SpawnPoint}");

        // Reset player position and velocity
        player.GlobalPosition = SpawnPoint;
        player.Velocity = Vector2.Zero;

        // Force the player to stop moving immediately
        // Call MoveAndSlide to update physics state
        player.MoveAndSlide();

        // Reset realm to Growth on respawn
        var rm = GetTree().GetFirstNodeInGroup("realm_manager") as Node;
        if (rm != null && rm.HasMethod("ResetRealm"))
        {
            rm.Call("ResetRealm");
            GD.Print("RespawnPlayer: Realm reset to Growth");
        }
        else
        {
            GD.PrintErr("RespawnPlayer: RealmManager not found or ResetRealm method missing");
        }

        GD.Print($"RespawnPlayer: Player respawned at {SpawnPoint}");
    }

    // ── Level Progression ─────────────────────────────────────────────────────

    public void LoadLevel(int index)
    {
        LevelIndex  = index;
        CoinCount   = 0;
        TotalCoins  = 0;
        ShardCount  = 0;
        TotalShards = 0;
        LogCount    = 0;
        TotalLogs   = 0;
        UpdateHUD();

        // Clear all Echoes when loading a new level
        EchoManager.Instance?.ClearAllEchoes();

        GetTree().ChangeSceneToFile(Levels[index]);
    }

    public void LoadNextLevel()
    {
        int next = LevelIndex + 1;
        if (next >= Levels.Length)
        {
            // All levels done — back to main menu
            GetTree().ChangeSceneToFile("res://scenes/main_menu.tscn");
            return;
        }
        LoadLevel(next);
    }

    // ── HUD Update ────────────────────────────────────────────────────────────

    private void UpdateHUD()
    {
        var root  = GetTree().Root;
        var coin  = root.GetNodeOrNull<Label>("Main/UI/CoinLabel");
        var death = root.GetNodeOrNull<Label>("Main/UI/DeathLabel");
        var log   = root.GetNodeOrNull<Label>("Main/UI/LogLabel");

        // Shard display takes priority over coins if shards are tracked
        if (coin != null)
        {
            if (TotalShards > 0)
                coin.Text = $"◈ {ShardCount}/{TotalShards}";
            else if (TotalCoins > 0)
                coin.Text = $"◈ {CoinCount}/{TotalCoins}";
            else
                coin.Text = $"◈ {CoinCount}";
        }

        if (death != null) death.Text = $"⚡ {DeathCount}";
        if (log   != null) log.Text   = TotalLogs > 0 ? $"📡 Logs: {LogCount}/{TotalLogs}" : "";
    }
}
