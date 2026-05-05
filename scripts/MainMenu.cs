using Godot;

/// <summary>
/// Echo Realm — Main Menu
/// </summary>
public partial class MainMenu : Node
{
    public override void _Ready()
    {
        var play = GetNodeOrNull<Button>("UI/PlayButton");
        if (play != null)
            play.Pressed += OnPlayPressed;

        // Stop persistent music while on menu (GameManager restarts it in game)
        // (Music is handled by GameManager autoload — nothing to do here)
    }

    private void OnPlayPressed()
    {
        // Reset counters for a fresh run
        if (GameManager.Instance != null)
            GameManager.Instance.LoadLevel(0);
        else
            GetTree().ChangeSceneToFile("res://scenes/tutorial.tscn");
    }

    public override void _UnhandledInput(InputEvent ev)
    {
        // Press Enter or Space to start too
        if (ev.IsActionPressed("jump") || ev.IsActionPressed("ui_accept"))
            OnPlayPressed();
    }
}
