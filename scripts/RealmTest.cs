using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Realm Test Helper
/// Use this script to test realm mechanics during development.
/// Attach to any node in a test scene.
///
/// Controls (when testing):
///   P: Print current realm info
///   O: Trigger overheat manually
///   R: Reset realm to Growth
/// </summary>
public partial class RealmTest : Node
{
	public override void _UnhandledInput(InputEvent @event)
	{
		// P to print realm info
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && keyEvent.Keycode == Key.P)
		{
			PrintRealmInfo();
		}

		// O to trigger overheat
		if (@event is InputEventKey keyEventO && keyEventO.Pressed && keyEventO.Keycode == Key.O)
		{
			TriggerOverheat();
		}

		// R to reset realm
		if (@event is InputEventKey keyEventR && keyEventR.Pressed && keyEventR.Keycode == Key.R)
		{
			ResetRealm();
		}
	}

	private void PrintRealmInfo()
	{
		var rm = GetTree().GetFirstNodeInGroup("realm_manager") as RealmManager;
		if (rm == null)
		{
			GD.Print("RealmManager not found!");
			return;
		}

		RealmType current = rm.CurrentRealm;
		var props = RealmRegistry.GetProperties(current);

		GD.Print("=== REALM INFO ===");
		GD.Print($"Current Realm: {current} ({props.RealmName})");
		GD.Print($"Icon: {props.RealmIcon}");
		GD.Print($"Gravity Scale: {props.GravityScale}");
		GD.Print($"Friction: {props.Friction}");
		GD.Print($"Jump Multiplier: {props.JumpMultiplier}");
		GD.Print($"Max Speed: {props.MaxSpeed}");
		GD.Print($"Can Jump: {props.CanJump}");
		GD.Print($"Can Stop Moving: {props.CanStopMoving}");
		GD.Print($"Has Floor: {props.HasFloor}");
		GD.Print($"Background Color: {props.BackgroundColor}");
		GD.Print($"Accent Color: {props.AccentColor}");
		GD.Print($"Paired Realm: {RealmRegistry.GetPairedRealm(current)}");
		GD.Print($"Is Overheated: {rm.IsOverheated}");
		GD.Print($"Can Shift: {rm.CanShift}");
		GD.Print("==================");
	}

	private void TriggerOverheat()
	{
		var rm = GetTree().GetFirstNodeInGroup("realm_manager") as RealmManager;
		if (rm == null)
		{
			GD.Print("RealmManager not found!");
			return;
		}

		GD.Print("Triggering overheat manually...");
		// This would need to be exposed as a public method in RealmManager
		// For now, just shift rapidly to trigger it
		for (int i = 0; i < 4; i++)
		{
			rm.Call("ToggleRealm");
		}
	}

	private void ResetRealm()
	{
		var rm = GetTree().GetFirstNodeInGroup("realm_manager") as RealmManager;
		if (rm == null)
		{
			GD.Print("RealmManager not found!");
			return;
		}

		GD.Print("Resetting realm to Growth...");
		rm.Call("ResetRealm");
	}

	/// <summary>
	/// Creates a test platform for a specific realm.
	/// Call this from _Ready() to set up test platforms.
	/// </summary>
	public StaticBody2D CreateTestPlatform(RealmType realm, Vector2 position, Vector2 size)
	{
		var platform = new StaticBody2D();
		platform.Position = position;
		platform.AddToGroup($"realm_{realm.ToString().ToLower()}");

		// Collision shape
		var collision = new CollisionShape2D();
		var shape = new RectangleShape2D();
		shape.Size = size;
		collision.Shape = shape;
		platform.AddChild(collision);

		// Visual
		var sprite = new ColorRect();
		sprite.Size = size;
		sprite.Position = -size / 2;
		var props = RealmRegistry.GetProperties(realm);
		sprite.Color = props.AccentColor;
		platform.AddChild(sprite);

		// Add to scene
		GetTree().Root.AddChild(platform);

		return platform;
	}

	/// <summary>
	/// Creates a test shard collectible.
	/// </summary>
	public Area2D CreateTestShard(Vector2 position)
	{
		var shard = new Area2D();
		shard.Position = position;

		// Collision
		var collision = new CollisionShape2D();
		var shape = new CircleShape2D();
		shape.Radius = 8;
		collision.Shape = shape;
		shard.AddChild(collision);

		// Visual
		var sprite = new ColorRect();
		sprite.Size = new Vector2(16, 16);
		sprite.Position = new Vector2(-8, -8);
		sprite.Color = new Color(1.0f, 0.8f, 0.3f); // Gold color
		shard.AddChild(sprite);

		// Add to scene
		GetTree().Root.AddChild(shard);

		return shard;
	}
}
