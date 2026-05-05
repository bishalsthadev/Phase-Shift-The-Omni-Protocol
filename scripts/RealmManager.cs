using Godot;
using PhaseShift;
using System;

/// <summary>
/// Phase-Shift — Realm-Shifting System (C#)
/// Core Mechanic: Shift between 8 realms organized in 4 pairs.
///
/// PHYSICS LAYER CONVENTION:
///   Each realm has its own collision layer (1-8)
///   Shared objects use multiple layers
///   Player collision mask updates based on current realm
///
/// EDITOR SETUP (Inspector on RealmManager node):
///   Player       → drag Player node
///   RealmLabel   → drag UI/RealmLabel node
///   CooldownBar  → drag UI/CooldownBar node (optional)
///
/// StaticBody2D platforms added at runtime should call:
///   AddToGroup("realm_growth"), AddToGroup("realm_grid"), etc.
/// </summary>
public partial class RealmManager : Node
{
	[Export] public CharacterBody2D   Player       { get; set; }
	[Export] public Label             RealmLabel   { get; set; }
	[Export] public TextureProgressBar CooldownBar  { get; set; }

	[Signal] public delegate void RealmChangedEventHandler(RealmType newRealm);
	[Signal] public delegate void OverheatStateChangedEventHandler(bool isOverheated);

	// Audio
	private AudioStreamPlayer _shiftSound;
	private AudioStreamPlayer _overheatSound;

	// State
	private RealmType _currentRealm = RealmType.Growth;
	private bool _canShift = true;
	private bool _scanActive = false;

	// Cooldown / Overheat System
	private double _shiftCooldown = 0.0;
	private const double ShiftCooldownMax = 0.15; // Brief cooldown to prevent double-shift

	private double _overheatTimer = 0.0;
	private const double OverheatThreshold = 3.0; // Shifts within this window trigger overheat
	private double _overheatLockTimer = 0.0;
	private const double OverheatLockDuration = 3.0; // Locked for 3 seconds when overheated

	private int _recentShiftCount = 0;
	private double _shiftWindowTimer = 0.0;
	private const double ShiftWindowDuration = 2.0; // Window to count rapid shifts

	// Scan System
	private double _scanCooldown = 0.0;
	private const double ScanCooldownMax = 3.0;
	private Label _scanCooldownLabel;

	// UI
	private Label _overheatWarningLabel;

	public override void _Ready()
	{
		AddToGroup("realm_manager");

		_shiftSound = GetNodeOrNull<AudioStreamPlayer>("ShiftSound");
		_overheatSound = GetNodeOrNull<AudioStreamPlayer>("OverheatSound");

		// Fallbacks if exports didn't resolve from .tscn
		if (Player == null)
			Player = GetTree().GetFirstNodeInGroup("player") as CharacterBody2D;
		if (RealmLabel == null)
			RealmLabel = GetNodeOrNull<Label>("../UI/RealmLabel");

		// Create UI elements at runtime
		var uiLayer = GetNodeOrNull<CanvasLayer>("../UI");
		if (uiLayer != null)
		{
			// Scan cooldown label
			_scanCooldownLabel = new Label
			{
				Text = "",
				Position = new Vector2(0, 23),
				Modulate = new Color(0.55f, 0.85f, 1.0f, 0.9f),
			};
			LevelBase.SetPixelFont(_scanCooldownLabel, 7);
			uiLayer.AddChild(_scanCooldownLabel);

			// Overheat warning label
			_overheatWarningLabel = new Label
			{
				Text = "",
				Position = new Vector2(0, 35),
				Modulate = new Color(1.0f, 0.3f, 0.3f, 0.9f),
			};
			LevelBase.SetPixelFont(_overheatWarningLabel, 7);
			uiLayer.AddChild(_overheatWarningLabel);

			// Cooldown bar (if not assigned)
			if (CooldownBar == null)
			{
				CooldownBar = new TextureProgressBar
				{
					Position = new Vector2(0, 45),
					Size = new Vector2(100, 8),
					MinValue = 0,
					MaxValue = OverheatThreshold,
					Value = 0,
				};
				uiLayer.AddChild(CooldownBar);
			}
		}

		ApplyRealm(_currentRealm, false);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		// Handle shift cooldown
		if (_shiftCooldown > 0)
		{
			_shiftCooldown -= dt;
			if (_shiftCooldown <= 0)
				_canShift = true;
		}

		// Handle overheat lock
		if (_overheatLockTimer > 0)
		{
			_overheatLockTimer -= dt;
			if (_overheatLockTimer <= 0)
			{
				_overheatLockTimer = 0;
				_recentShiftCount = 0;
				EmitSignal(SignalName.OverheatStateChanged, false);
			}
		}

		// Handle shift window (count rapid shifts)
		if (_shiftWindowTimer > 0)
		{
			_shiftWindowTimer -= dt;
			if (_shiftWindowTimer <= 0)
			{
				_shiftWindowTimer = 0;
				_recentShiftCount = 0;
			}
		}

		// Update cooldown bar
		if (CooldownBar != null)
		{
			CooldownBar.MaxValue = OverheatThreshold;
			CooldownBar.Value = _recentShiftCount;

			// Change color based on overheat risk
			float riskRatio = (float)_recentShiftCount / (float)OverheatThreshold;
			if (_overheatLockTimer > 0)
			{
				CooldownBar.Modulate = new Color(1.0f, 0.0f, 0.0f); // Red when locked
			}
			else if (riskRatio > 0.7f)
			{
				CooldownBar.Modulate = new Color(1.0f, 0.5f, 0.0f); // Orange warning
			}
			else
			{
				CooldownBar.Modulate = Colors.White; // Normal
			}
		}

		// Update overheat warning
		if (_overheatWarningLabel != null)
		{
			if (_overheatLockTimer > 0)
			{
				_overheatWarningLabel.Text = $"⚠ OVERHEATED: {_overheatLockTimer:F1}s";
			}
			else if (_recentShiftCount >= OverheatThreshold - 1)
			{
				_overheatWarningLabel.Text = "⚠ OVERHEAT IMMINENT";
			}
			else
			{
				_overheatWarningLabel.Text = "";
			}
		}

		// Handle scan cooldown
		if (_scanCooldown > 0)
		{
			_scanCooldown -= dt;
			if (_scanCooldownLabel != null)
				_scanCooldownLabel.Text = _scanCooldown > 0
					? $"[Q] scan cooldown {_scanCooldown:F1}s"
					: "";
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsActionPressed("realm_shift") && _canShift)
			ToggleRealm();
	}

	/// <summary>
	/// Toggles to the paired realm of the current realm.
	/// </summary>
	private async void ToggleRealm()
	{
		// Check if overheated
		if (_overheatLockTimer > 0)
		{
			// Play error sound or show feedback
			return;
		}

		_canShift = false;
		_shiftCooldown = ShiftCooldownMax;

		// Count this shift for overheat tracking
		_recentShiftCount++;
		_shiftWindowTimer = ShiftWindowDuration;

		// Check for overheat
		if (_recentShiftCount >= OverheatThreshold)
		{
			TriggerOverheat();
		}

		// Get paired realm
		RealmType pairedRealm = RealmRegistry.GetPairedRealm(_currentRealm);
		_currentRealm = pairedRealm;

		ApplyRealm(_currentRealm, true);
		EmitSignal(SignalName.RealmChanged, Variant.From(_currentRealm));

		// Update all Echoes for the new realm
		EchoManager.Instance?.UpdateAllEchoesForRealm(_currentRealm);

		// Brief cooldown prevents accidental double-shift
		await ToSignal(GetTree().CreateTimer(ShiftCooldownMax), Timer.SignalName.Timeout);
		_canShift = true;
	}

	/// <summary>
	/// Triggers the overheat state, locking realm shifting for a duration.
	/// </summary>
	private void TriggerOverheat()
	{
		_overheatLockTimer = OverheatLockDuration;
		_overheatSound?.Play();
		EmitSignal(SignalName.OverheatStateChanged, true);

		// Visual feedback - flash screen red
		var canvas = GetTree().Root.GetNode<CanvasItem>("Main");
		if (canvas != null)
		{
			var tween = GetTree().CreateTween();
			tween.TweenProperty(canvas, "modulate", new Color(1.0f, 0.0f, 0.0f, 0.3f), 0.1f);
			tween.TweenProperty(canvas, "modulate", Colors.White, 0.3f);
		}
	}

	/// <summary>
	/// Forces a realm shift (used by glitch timer zones, ignores cooldown).
	/// </summary>
	public void ForceShiftTo(RealmType targetRealm)
	{
		if (_overheatLockTimer > 0 && targetRealm != _currentRealm)
		{
			// Even forced shifts can be blocked by overheat, unless it's the same realm
			return;
		}

		_currentRealm = targetRealm;
		ApplyRealm(_currentRealm, true);
		EmitSignal(SignalName.RealmChanged, Variant.From(_currentRealm));

		// Update all Echoes for the new realm
		EchoManager.Instance?.UpdateAllEchoesForRealm(_currentRealm);
	}

	/// <summary>
	/// Applies the realm state to the game world.
	/// </summary>
	private void ApplyRealm(RealmType realm, bool playEffects)
	{
		var props = RealmRegistry.GetProperties(realm);

		// Update player physics
		UpdatePlayerPhysics(props);

		// Update realm-specific object visibility
		UpdateRealmObjects(realm);

		// Update UI
		UpdateUI(realm, props);

		// Update background
		RenderingServer.SetDefaultClearColor(props.BackgroundColor);

		// Play effects
		if (playEffects)
		{
			_shiftSound?.Play();
			PlayRealmTransitionEffects(realm);
		}
	}

	/// <summary>
	/// Updates player physics based on realm properties.
	/// </summary>
	private void UpdatePlayerPhysics(RealmProperties props)
	{
		if (Player == null) return;

		// Update player collision mask for current realm
		// Each realm has its own collision layer (1-8)
		for (int i = 1; i <= 8; i++)
		{
			Player.SetCollisionMaskValue(i, false);
		}

		// Enable collision for current realm's layer
		int realmLayer = GetRealmCollisionLayer(_currentRealm);
		Player.SetCollisionMaskValue(realmLayer, true);

		// Enable collision for shared objects:
		// layer 9 = new shared convention, layer 3 = legacy shared used by current levels
		Player.SetCollisionMaskValue(9, true);
		Player.SetCollisionMaskValue(3, true);

		// Notify player movement script of realm change
		var playerMovement = Player.GetNodeOrNull<PlayerMovement>(".");
		if (playerMovement != null)
		{
			playerMovement.ApplyRealmProperties(props);
		}
	}

	/// <summary>
	/// Updates visibility and collision of realm-specific objects.
	/// </summary>
	private void UpdateRealmObjects(RealmType currentRealm)
	{
		// Get all realm types
		var allRealms = RealmRegistry.GetAllRealms();

		foreach (var realm in allRealms)
		{
			string groupName = GetRealmGroupName(realm);
			bool isActive = realm == currentRealm;
			uint realmLayerBit = 1u << (GetRealmCollisionLayer(realm) - 1);

			// Update objects in this realm's group
			foreach (Node node in GetTree().GetNodesInGroup(groupName))
			{
				if (node is TileMapLayer tileMapLayer)
				{
					// TileMapLayer: Enabled=false disables both rendering and physics
					tileMapLayer.Enabled = isActive;
					continue;
				}

				if (node is Node2D node2D)
				{
					// Set opacity based on active state
					float targetAlpha = isActive ? 1.0f : 0.2f;
					node2D.Modulate = new Color(1f, 1f, 1f, targetAlpha);
				}

				// Update collision for physics bodies
				if (node is PhysicsBody2D body)
				{
					body.CollisionLayer = isActive ? realmLayerBit : 0;
				}
			}
		}
	}

	/// <summary>
	/// Updates UI elements for the current realm.
	/// </summary>
	private void UpdateUI(RealmType realm, RealmProperties props)
	{
		if (RealmLabel != null)
		{
			RealmLabel.Text = $"{props.RealmIcon} {props.RealmName}";
			RealmLabel.Modulate = props.AccentColor;
		}
	}

	/// <summary>
	/// Plays visual and audio effects for realm transitions.
	/// </summary>
	private void PlayRealmTransitionEffects(RealmType realm)
	{
		// Create a flash effect
		var canvas = GetTree().Root.GetNode<CanvasItem>("Main");
		if (canvas != null)
		{
			var props = RealmRegistry.GetProperties(realm);
			var tween = GetTree().CreateTween();
			tween.TweenProperty(canvas, "modulate", props.AccentColor, 0.05f);
			tween.TweenProperty(canvas, "modulate", Colors.White, 0.2f);
		}
	}

	/// <summary>
	/// Gets the collision layer for a given realm (1-8).
	/// </summary>
	private int GetRealmCollisionLayer(RealmType realm)
	{
		return (int)realm + 1; // Growth=1, Grid=2, Forge=3, etc.
	}

	/// <summary>
	/// Gets the group name for realm-specific objects.
	/// </summary>
	private string GetRealmGroupName(RealmType realm)
	{
		return $"realm_{realm.ToString().ToLower()}";
	}

	/// <summary>
	/// Pulse-Scanner: temporarily reveals opposite-realm platforms.
	/// Call with on=true when Q is held, on=false when released.
	/// </summary>
	public void ScanActive(bool on)
	{
		if (on && _scanCooldown > 0) return;
		if (_scanActive == on) return;
		_scanActive = on;

		RealmType oppositeRealm = RealmRegistry.GetPairedRealm(_currentRealm);
		string targetGroup = GetRealmGroupName(oppositeRealm);
		float targetAlpha = on ? 0.65f : 0.0f;
		float tweenTime = on ? 0.15f : 0.40f;

		var tween = GetTree().CreateTween();
		foreach (Node node in GetTree().GetNodesInGroup(targetGroup))
		{
			if (node is TileMapLayer tileMapLayer)
			{
				// Show ghost tiles during scan (Enabled=true briefly, but collision
				// is from TileSet physics layers — scan is visual-only hint)
				tileMapLayer.Enabled = on;
				if (on)
				{
					tileMapLayer.Modulate = new Color(1f, 1f, 1f, 0f);
					tween.TweenProperty(tileMapLayer, "modulate:a", 0.65f, tweenTime)
						 .SetTrans(Tween.TransitionType.Sine);
				}
				else
				{
					tween.TweenProperty(tileMapLayer, "modulate:a", 0.0f, tweenTime)
						 .SetTrans(Tween.TransitionType.Sine);
					var hideTimer = GetTree().CreateTimer(tweenTime);
					hideTimer.Timeout += () => { tileMapLayer.Enabled = false; tileMapLayer.Modulate = Colors.White; };
				}
				continue;
			}

			if (node is Node2D node2D)
			{
				tween.TweenProperty(node2D, "modulate:a", on ? 0.65f : 0.2f, tweenTime)
					 .SetTrans(Tween.TransitionType.Sine);
			}
		}

		if (!on)
			_scanCooldown = ScanCooldownMax;
	}

	/// <summary>
	/// Called by GameManager on player respawn to reset realm.
	/// </summary>
	public void ResetRealm()
	{
		_currentRealm = RealmType.Growth; // Default starting realm
		_recentShiftCount = 0;
		_overheatLockTimer = 0;
		ApplyRealm(_currentRealm, false);
	}

	/// <summary>
	/// Called by CooldownZone to clear the overheat lock mid-level.
	/// </summary>
	public void ResetOverheat()
	{
		_overheatLockTimer = 0;
		_recentShiftCount  = 0;
		_canShift          = true;
		EmitSignal(SignalName.OverheatStateChanged, false);
	}

	// Public getters

	public RealmType CurrentRealm => _currentRealm;
	public bool IsOverheated => _overheatLockTimer > 0;
	public bool CanShift => _canShift && _overheatLockTimer == 0;

	// Convenience methods for checking current realm

	public bool IsGrowth() => _currentRealm == RealmType.Growth;
	public bool IsGrid() => _currentRealm == RealmType.Grid;
	public bool IsForge() => _currentRealm == RealmType.Forge;
	public bool IsTundra() => _currentRealm == RealmType.Tundra;
	public bool IsHighG() => _currentRealm == RealmType.HighG;
	public bool IsZeroG() => _currentRealm == RealmType.ZeroG;
	public bool IsMatter() => _currentRealm == RealmType.Matter;
	public bool IsGlitch() => _currentRealm == RealmType.Glitch;
}
