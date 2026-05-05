using Godot;

/// <summary>
/// Phase-Shift — Manual level setup node.
/// Place as a child of the level scene. Sets spawn point, level name,
/// and total shard count for GameManager. Replaces the LevelBase
/// procedural role for hand-crafted scenes.
/// </summary>
public partial class LevelSetup : Node
{
    [Export] public Vector2 SpawnPoint   = new Vector2(24, 140);
    [Export] public int     TotalShards  = 0;
    [Export] public string  LevelName    = "";

    public override void _Ready()
    {
        var gm = GameManager.Instance;
        if (gm != null)
        {
            gm.SpawnPoint = SpawnPoint;
            if (TotalShards > 0)
                gm.SetTotalShards(TotalShards);
        }

        // Set level name label
        if (!string.IsNullOrEmpty(LevelName))
        {
            var lbl = GetTree().Root.GetNodeOrNull<Label>("Main/UI/LevelNameLabel");
            if (lbl != null) lbl.Text = LevelName;
        }
    }
}
