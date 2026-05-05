using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Player Movement Controller (C#)
/// Core Mechanics: Realm-specific physics, coyote time, jump buffer, variable jump height.
///
/// Controls: A/D or Arrow Keys to move, Space/W to jump.
/// </summary>
public partial class PlayerMovement : CharacterBody2D
{
	// Base physics values (multiplied by realm modifiers)
	private const float BaseSpeed         = 160.0f;
	private const float BaseJumpVelocity  = -360.0f;
	private const float BaseGravity       = 980.0f;
	private const float CoyoteTime        = 0.12f;  // seconds to still jump after leaving ledge
	private const float JumpBuffer        = 0.10f;  // seconds early jump input is remembered

	// Current physics values (modified by realm)
	private float _currentSpeed         = BaseSpeed;
	private float _currentJumpVelocity  = BaseJumpVelocity;
	private float _currentGravity       = BaseGravity;
	private float _currentFriction      = 1.0f;

	// State
	private float _coyoteTimer      = 0.0f;
	private float _jumpBufferTimer  = 0.0f;
	private bool  _wasOnFloor       = false;
	private bool  _canJump          = true;
	private bool  _canStopMoving    = true;
	private bool  _isDying          = false; // Prevent multiple death registrations

	// Components
	private AnimatedSprite2D  _animatedSprite;
	private AudioStreamPlayer _jumpSound;
	private KineticTether     _kineticTether;

	public override void _Ready()
	{
		AddToGroup("player");
		_animatedSprite = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		_jumpSound      = GetNodeOrNull<AudioStreamPlayer>("JumpSound");

		if (_animatedSprite != null)
			SetupSpriteFrames();

		// Attach Kinetic Tether as a child component
		_kineticTether = new KineticTether();
		AddChild(_kineticTether);
	}

	/// <summary>Breaks the Kinetic Tether — call on player death from external systems.</summary>
	public void BreakTether() => _kineticTether?.BreakTether();

	// knight.png: 256×256, 32×32 px frames (8 cols × 8 rows)
	// Row 0 (y=0)   → IDLE  cols 0–3 (4 frames); cols 4–5 = "IDLE" label text
	// Row 1 (y=32)  → "RUN" label text only — skip
	// Row 2 (y=64)  → RUN   cols 0–7 (8 frames)
	// Row 3 (y=96)  → RUN continued (8 more)
	// Row 4 (y=128) → "ROLL" label text only — skip
	// Row 5 (y=160) → ROLL  cols 0–7  (repurposed as Jump / Fall)
	// Row 6 (y=192) → HIT   cols 0–5
	// Row 7 (y=224) → DEATH cols 0–6
	private void SetupSpriteFrames()
	{
		var tex = GD.Load<Texture2D>("res://assets/sprites/knight.png");
		if (tex == null) return;

		int fw = 32, fh = 32;
		var sf = new SpriteFrames();

		// idle — row 0, cols 0–3 (4 frames)
		sf.AddAnimation("idle");
		sf.SetAnimationSpeed("idle", 8.0);
		sf.SetAnimationLoop("idle", true);
		for (int i = 0; i < 4; i++)
			sf.AddFrame("idle", Frame(tex, i, 0, fw, fh));

		// run — row 2, cols 0–7 (8 frames)
		sf.AddAnimation("run");
		sf.SetAnimationSpeed("run", 12.0);
		sf.SetAnimationLoop("run", true);
		for (int i = 0; i < 8; i++)
			sf.AddFrame("run", Frame(tex, i, 2, fw, fh));

		// jump — row 5, col 0 (roll start = launch pose)
		sf.AddAnimation("jump");
		sf.SetAnimationSpeed("jump", 8.0);
		sf.SetAnimationLoop("jump", false);
		sf.AddFrame("jump", Frame(tex, 0, 5, fw, fh));

		// fall — row 5, col 4 (mid-roll = falling pose)
		sf.AddAnimation("fall");
		sf.SetAnimationSpeed("fall", 8.0);
		sf.SetAnimationLoop("fall", true);
		sf.AddFrame("fall", Frame(tex, 4, 5, fw, fh));

		_animatedSprite.SpriteFrames = sf;
		_animatedSprite.Play("idle");
	}

	private static AtlasTexture Frame(Texture2D tex, int col, int row, int fw, int fh)
	{
		return new AtlasTexture
		{
			Atlas  = tex,
			Region = new Rect2(col * fw, row * fh, fw, fh)
		};
	}

	/// <summary>
	/// Applies realm-specific physics properties.
	/// Called by RealmManager when the realm changes.
	/// </summary>
	public void ApplyRealmProperties(RealmProperties props)
	{
		_currentSpeed = BaseSpeed * props.MaxSpeed;
		_currentJumpVelocity = BaseJumpVelocity * props.JumpMultiplier;
		_currentGravity = BaseGravity * props.GravityScale;
		_currentFriction = props.Friction;
		_canJump = props.CanJump;
		_canStopMoving = props.CanStopMoving;

		// Preserve current velocity direction but adjust magnitude
		if (Velocity.LengthSquared() > 0)
		{
			Vector2 newVel = Velocity.Normalized();
			newVel.X *= _currentSpeed;
			newVel.Y = Velocity.Y; // Preserve Y velocity
			Velocity = newVel;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		// Skip physics if player is dying (waiting for respawn)
		if (_isDying)
		{
			Velocity = Vector2.Zero;
			MoveAndSlide();
			return;
		}

		// Block movement while story overlay is active
		if (StoryOverlay.Active)
		{
			Velocity = Vector2.Zero;
			MoveAndSlide();
			return;
		}

		float dt = (float)delta;
		Vector2 vel = Velocity;

		// --- Pulse-Scanner ---
		var rm = GetTree().GetFirstNodeInGroup("realm_manager") as RealmManager;
		if (rm != null)
		{
			if (Input.IsActionJustPressed("pulse_scan"))  rm.ScanActive(true);
			if (Input.IsActionJustReleased("pulse_scan")) rm.ScanActive(false);
		}

		// --- Gravity (realm-specific) ---
		if (!IsOnFloor())
			vel.Y += _currentGravity * dt;

		// --- Coyote time ---
		if (_wasOnFloor && !IsOnFloor())
			_coyoteTimer = CoyoteTime;
		else if (IsOnFloor())
			_coyoteTimer = 0.0f;
		else
			_coyoteTimer -= dt;
		_wasOnFloor = IsOnFloor();

		// --- Jump buffer ---
		if (Input.IsActionJustPressed("jump"))
			_jumpBufferTimer = JumpBuffer;
		else
			_jumpBufferTimer = Mathf.Max(_jumpBufferTimer - dt, 0.0f);

		// --- Execute jump (if allowed by realm) ---
		if (_canJump && _jumpBufferTimer > 0.0f && (IsOnFloor() || _coyoteTimer > 0.0f))
		{
			vel.Y = _currentJumpVelocity;
			_jumpBufferTimer = 0.0f;
			_coyoteTimer = 0.0f;
			_jumpSound?.Play();
		}

		// --- Variable jump height (release early = lower arc) ---
		if (Input.IsActionJustReleased("jump") && vel.Y < 0.0f)
			vel.Y *= 0.5f;

		// --- Horizontal movement (realm-specific) ---
		float direction = Input.GetAxis("move_left", "move_right");

		if (direction != 0.0f)
		{
			// Accelerate in input direction
			vel.X = direction * _currentSpeed;
		}
		else if (_canStopMoving)
		{
			// Decelerate to stop (friction-based)
			vel.X = Mathf.MoveToward(vel.X, 0.0f, _currentSpeed * _currentFriction * dt * 5.0f);
		}
		// If can't stop moving (e.g., ice), preserve momentum

		Velocity = vel;
		UpdateAnimation(direction);
		MoveAndSlide();

		// Fallout safety: if player falls below the level floor, trigger death
		if (GlobalPosition.Y > 220f && !_isDying)
		{
			_isDying = true;
			_kineticTether?.BreakTether();
			GD.Print($"Player death triggered at Y={GlobalPosition.Y}");
			Velocity = Vector2.Zero;

			// If already invincible (e.g. DeathPit already fired), skip Echo creation
			// but still respawn so the player doesn't stay frozen below the map.
			if (GameManager.Instance?.IsInvincible ?? false)
				GameManager.Instance?.RespawnPlayer();
			else
				GameManager.Instance?.RegisterDeath();

			GetTree().CreateTimer(0.5f).Timeout += () => _isDying = false;
		}

		// Blink sprite during post-death invincibility (100 ms on/off at 5 Hz)
		if (_animatedSprite != null)
		{
			bool inv = GameManager.Instance?.IsInvincible ?? false;
			float alpha = (!inv || (Time.GetTicksMsec() % 200 < 100)) ? 1.0f : 0.15f;
			_animatedSprite.Modulate = new Color(1f, 1f, 1f, alpha);
		}
	}

	private void UpdateAnimation(float direction)
	{
		if (_animatedSprite?.SpriteFrames == null) return;

		if (direction != 0.0f)
			_animatedSprite.FlipH = direction < 0.0f;

		string anim = !IsOnFloor()
			? (Velocity.Y < 0.0f ? "jump" : "fall")
			: (Mathf.Abs(Velocity.X) > 10.0f ? "run" : "idle");

		if (_animatedSprite.SpriteFrames.HasAnimation(anim) &&
			_animatedSprite.Animation != anim)
		{
			_animatedSprite.Play(anim);
		}
	}
}
