using Godot;
using PhaseShift;
using System;

/// <summary>
/// Phase-Shift — Echo-Body System
/// When the player dies, their body becomes a solid, interactive "Echo"
/// that can be used as a platform, weight, or blocker.
///
/// Only ONE Echo can exist per realm. Creating a new Echo in the same realm
/// deletes the previous one.
/// </summary>
public partial class EchoBody : StaticBody2D, ITetherable
{
	// The realm this Echo was created in
	public RealmType CreationRealm { get; private set; }

	// Visual components
	private ColorRect _visualRect;
	private CollisionShape2D _collisionShape;

	// Animation
	private float _spawnAnimationTime = 0.0f;
	private const float SpawnAnimationDuration = 0.3f;

	// Warning for Echoes created in hazards
	private bool _isInHazard = false;
	private float _hazardFlickerTimer = 0.0f;

	// Unique ID for tracking
	public Guid EchoId { get; private set; } = Guid.NewGuid();

	public override void _Ready()
	{
		AddToGroup("echo_body");

		// Create visual representation (simple colored box)
		_visualRect = new ColorRect
		{
			Size = new Vector2(16, 24), // Same size as player
			Position = new Vector2(-8, -12),
			ZIndex = -1 // Behind other objects
		};
		AddChild(_visualRect);

		// Create collision shape
		_collisionShape = new CollisionShape2D();
		var shape = new RectangleShape2D();
		shape.Size = new Vector2(16, 24);
		_collisionShape.Shape = shape;
		AddChild(_collisionShape);

		// Set up collision layer based on creation realm
		UpdateCollisionLayer();

		// Start spawn animation
		_spawnAnimationTime = 0.0f;
		_visualRect.Modulate = new Color(1f, 1f, 1f, 0f); // Start invisible
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		// Spawn animation
		if (_spawnAnimationTime < SpawnAnimationDuration)
		{
			_spawnAnimationTime += dt;
			float progress = _spawnAnimationTime / SpawnAnimationDuration;
			float alpha = Mathf.Lerp(0f, 1f, progress);
			_visualRect.Modulate = new Color(1f, 1f, 1f, alpha);

			// Scale effect
			float scale = Mathf.Lerp(0.5f, 1.0f, progress);
			_visualRect.Scale = new Vector2(scale, scale);
		}

		// Hazard warning flicker
		if (_isInHazard)
		{
			_hazardFlickerTimer += dt;
			if (_hazardFlickerTimer > 0.1f)
			{
				_hazardFlickerTimer = 0f;
				bool visible = (Time.GetTicksMsec() % 200 < 100);
				_visualRect.Modulate = new Color(1f, 1f, 1f, visible ? 0.8f : 0.3f);
			}
		}
	}

	/// <summary>
	/// Initializes the Echo with the given realm and position.
	/// </summary>
	public void Initialize(RealmType realm, Vector2 position, bool inHazard = false)
	{
		CreationRealm = realm;
		GlobalPosition = position;
		_isInHazard = inHazard;

		// Set visual color based on realm
		var props = RealmRegistry.GetProperties(realm);
		_visualRect.Color = props.AccentColor;

		// Update collision layer
		UpdateCollisionLayer();

		GD.Print($"Echo created at {position} in realm {realm}");
	}

	/// <summary>
	/// Updates the collision layer based on the creation realm.
	/// </summary>
	private void UpdateCollisionLayer()
	{
		// Echo uses the same collision layer as its creation realm
		uint realmLayer = 1u << (GetRealmCollisionLayer(CreationRealm) - 1);
		CollisionLayer = realmLayer;

		// Echo can be stood on by player (player is on bitmask layer 4)
		CollisionMask = 4u;
	}

	/// <summary>
	/// Gets the collision layer for a given realm (1-8).
	/// </summary>
	private int GetRealmCollisionLayer(RealmType realm)
	{
		return (int)realm + 1; // Growth=1, Grid=2, Forge=3, etc.
	}

	/// <summary>
	/// Updates visibility and collision based on the current realm.
	/// Call this when the player shifts realms.
	/// </summary>
	public void UpdateForRealm(RealmType currentRealm)
	{
		bool isActive = currentRealm == CreationRealm;

		// Update visibility
		float targetAlpha = isActive ? 1.0f : 0.2f;
		_visualRect.Modulate = new Color(1f, 1f, 1f, targetAlpha);

		// Update collision - Echo is only solid in its creation realm
		if (isActive)
		{
			CollisionLayer = 1u << (GetRealmCollisionLayer(CreationRealm) - 1);
			CollisionMask = 4u; // Player layer bitmask
		}
		else
		{
			CollisionLayer = 0; // Intangible in other realms
			CollisionMask = 0;
		}
	}

	/// <summary>
	/// Plays a destruction effect before removing the Echo.
	/// </summary>
	public async void DestroyWithEffect()
	{
		// Shrink and fade out
		var tween = GetTree().CreateTween();
		tween.TweenProperty(_visualRect, "scale", new Vector2(0.1f, 0.1f), 0.2f);
		tween.TweenProperty(_visualRect, "modulate:a", 0f, 0.2f);

		await ToSignal(GetTree().CreateTimer(0.2f), Timer.SignalName.Timeout);
		QueueFree();
	}

	/// <summary>
	/// Checks if this Echo can be stood on (used by pressure plates).
	/// </summary>
	public bool CanProvideWeight()
	{
		return _visualRect.Modulate.A > 0.5f;
	}

	// ── ITetherable ──────────────────────────────────────────────────────────

	private bool _isTethered = false;

	public Vector2 GetTetherPoint()    => GlobalPosition;
	public bool    CanTether()         => CanProvideWeight(); // Only solid in creation realm
	public RealmType? TetherRealm      => CreationRealm;
	public bool    IsDynamicTarget     => false;
	public void    OnTetherImpactKill() { } // Echoes are indestructible via tether

	public void OnTetherAttached(Node2D source)
	{
		_isTethered = true;
		// Bright outline tint to show it's tethered
		if (_visualRect != null)
			_visualRect.Color = _visualRect.Color.Lightened(0.4f);
	}

	public void OnTetherDetached()
	{
		_isTethered = false;
		// Restore realm-accurate color
		var props = RealmRegistry.GetProperties(CreationRealm);
		if (_visualRect != null)
			_visualRect.Color = props.AccentColor;
	}
}
