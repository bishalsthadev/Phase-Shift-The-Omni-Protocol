using Godot;
using PhaseShift;
using System;
using System.Collections.Generic;

/// <summary>
/// Phase-Shift — Echo Manager
/// Manages all Echo bodies in the game, enforcing the "one Echo per realm" rule.
///
/// This should be attached to the GameManager or be an autoload singleton.
/// </summary>
public partial class EchoManager : Node
{
	public static EchoManager Instance { get; private set; }

	// Dictionary to track one Echo per realm
	private Dictionary<RealmType, EchoBody> _echoesByRealm = new Dictionary<RealmType, EchoBody>();

	// All Echoes for cleanup
	private List<EchoBody> _allEchoes = new List<EchoBody>();

	// Audio
	private AudioStreamPlayer _echoSpawnSound;
	private AudioStreamPlayer _echoDestroySound;

	public override void _Ready()
	{
		Instance = this;
		AddToGroup("echo_manager");

		// Load sounds
		_echoSpawnSound = GetNodeOrNull<AudioStreamPlayer>("EchoSpawnSound");
		_echoDestroySound = GetNodeOrNull<AudioStreamPlayer>("EchoDestroySound");

		// Initialize dictionary with all realm types
		foreach (RealmType realm in RealmRegistry.GetAllRealms())
		{
			_echoesByRealm[realm] = null;
		}
	}

	/// <summary>
	/// Creates a new Echo at the given position and realm.
	/// If an Echo already exists in that realm, it is destroyed first.
	/// </summary>
	public EchoBody CreateEcho(Vector2 position, RealmType realm, bool inHazard = false)
	{
		// Check if an Echo already exists in this realm
		if (_echoesByRealm.ContainsKey(realm) && _echoesByRealm[realm] != null)
		{
			// Destroy the existing Echo
			DestroyEcho(_echoesByRealm[realm]);
		}

		// Add to scene FIRST so _Ready() runs and creates _visualRect before Initialize() uses it
		var echo = new EchoBody();
		var currentScene = GetTree().CurrentScene;
		if (currentScene != null)
		{
			currentScene.AddChild(echo);
		}
		else
		{
			GD.PrintErr("EchoManager: No current scene found!");
			return null;
		}

		// Initialize AFTER _Ready() has run
		echo.Initialize(realm, position, inHazard);

		// Track it
		_echoesByRealm[realm] = echo;
		_allEchoes.Add(echo);

		// Play sound
		_echoSpawnSound?.Play();

		GD.Print($"EchoManager: Created Echo in realm {realm} at {position}");

		return echo;
	}

	/// <summary>
	/// Destroys the given Echo and removes it from tracking.
	/// </summary>
	public void DestroyEcho(EchoBody echo)
	{
		if (echo == null) return;

		// Remove from realm tracking
		RealmType realm = echo.CreationRealm;
		if (_echoesByRealm.ContainsKey(realm) && _echoesByRealm[realm] == echo)
		{
			_echoesByRealm[realm] = null;
		}

		// Remove from all Echoes list
		_allEchoes.Remove(echo);

		// Play sound and destroy
		_echoDestroySound?.Play();
		echo.DestroyWithEffect();

		GD.Print($"EchoManager: Destroyed Echo in realm {realm}");
	}

	/// <summary>
	/// Gets the Echo for the given realm, or null if none exists.
	/// </summary>
	public EchoBody GetEchoForRealm(RealmType realm)
	{
		return _echoesByRealm.ContainsKey(realm) ? _echoesByRealm[realm] : null;
	}

	/// <summary>
	/// Checks if an Echo exists in the given realm.
	/// </summary>
	public bool HasEchoInRealm(RealmType realm)
	{
		return _echoesByRealm.ContainsKey(realm) && _echoesByRealm[realm] != null;
	}

	/// <summary>
	/// Updates all Echoes for a realm change.
	/// Called when the player shifts realms.
	/// </summary>
	public void UpdateAllEchoesForRealm(RealmType currentRealm)
	{
		foreach (var echo in _allEchoes)
		{
			if (echo != null && IsInstanceValid(echo))
			{
				echo.UpdateForRealm(currentRealm);
			}
		}
	}

	/// <summary>
	/// Clears all Echoes (called on level complete or restart).
	/// </summary>
	public void ClearAllEchoes()
	{
		GD.Print($"EchoManager: Clearing {_allEchoes.Count} Echoes");

		// Create a copy of the list since DestroyEcho modifies it
		var echoesToDestroy = new List<EchoBody>(_allEchoes);

		foreach (var echo in echoesToDestroy)
		{
			if (echo != null && IsInstanceValid(echo))
			{
				DestroyEcho(echo);
			}
		}

		// Clear tracking
		foreach (RealmType realm in RealmRegistry.GetAllRealms())
		{
			_echoesByRealm[realm] = null;
		}

		_allEchoes.Clear();
	}

	/// <summary>
	/// Gets the total count of active Echoes.
	/// </summary>
	public int GetEchoCount()
	{
		return _allEchoes.Count;
	}

	/// <summary>
	/// Gets all active Echoes.
	/// </summary>
	public List<EchoBody> GetAllEchoes()
	{
		return new List<EchoBody>(_allEchoes);
	}

	/// <summary>
	/// Checks if a position is valid for Echo spawning.
	/// Returns false if the position is inside a wall or collision.
	/// </summary>
	public bool IsValidSpawnPosition(Vector2 position)
	{
		// Simple check: use a small area to test for collisions
		var testArea = new Area2D();
		testArea.Position = position;

		var collision = new CollisionShape2D();
		var shape = new RectangleShape2D();
		shape.Size = new Vector2(16, 24);
		collision.Shape = shape;
		testArea.AddChild(collision);

		// Add to scene temporarily
		var currentScene = GetTree().CurrentScene;
		if (currentScene != null)
		{
			currentScene.AddChild(testArea);
		}
		else
		{
			testArea.QueueFree();
			return true; // Assume valid if no scene
		}

		// Check for overlaps
		testArea.CollisionLayer = 0;
		testArea.CollisionMask = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9; // All layers

		bool isValid = true;
		if (testArea.HasOverlappingBodies())
		{
			isValid = false;
		}

		// Clean up
		testArea.QueueFree();

		return isValid;
	}

	/// <summary>
	/// Finds a valid spawn position near the given position.
	/// Used when the player dies inside a wall.
	/// </summary>
	public Vector2 FindValidSpawnPosition(Vector2 position)
	{
		// Try the original position first
		if (IsValidSpawnPosition(position))
		{
			return position;
		}

		// Try positions in a spiral pattern
		Vector2[] offsets = new Vector2[]
		{
			new Vector2(0, -20),    // Up
			new Vector2(20, 0),     // Right
			new Vector2(0, 20),     // Down
			new Vector2(-20, 0),    // Left
			new Vector2(0, -40),    // Up further
			new Vector2(40, 0),     // Right further
			new Vector2(0, 40),     // Down further
			new Vector2(-40, 0),    // Left further
		};

		foreach (var offset in offsets)
		{
			Vector2 testPos = position + offset;
			if (IsValidSpawnPosition(testPos))
			{
				return testPos;
			}
		}

		// If all else fails, return original position
		// (The Echo will be created but may be inside collision)
		return position;
	}
}
