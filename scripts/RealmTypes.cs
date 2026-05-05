using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Phase-Shift — Realm Architecture
/// Defines the 8 realms (4 pairs) and their properties.
/// </summary>

namespace PhaseShift
{
	/// <summary>
	/// The 8 realm types, organized into 4 pairs.
	/// Each pair represents two alternate states of the same reality.
	/// </summary>
	public enum RealmType
	{
		// Pair 1: Growth vs Grid
		Growth,    // Overgrown Jungle (Green)
		Grid,      // Cybernetic City (Neon)

		// Pair 2: Thermal Flux
		Forge,     // Volcanic Forge (Orange)
		Tundra,    // Glacial Tundra (Cyan)

		// Pair 3: Gravity Core
		HighG,     // High-G Industrial (Red)
		ZeroG,     // Zero-G Void (White)

		// Pair 4: The Singularity
		Matter,    // Solid Reality
		Glitch     // The Glitch (Digital/Void)
	}

	/// <summary>
	/// Links two realms as a pair. Shifting between paired realms
	/// is the core mechanic of Phase-Shift.
	/// </summary>
	public class RealmPair
	{
		public RealmType RealmA { get; }
		public RealmType RealmB { get; }
		public string PairName { get; }

		public RealmPair(RealmType a, RealmType b, string name)
		{
			RealmA = a;
			RealmB = b;
			PairName = name;
		}

		/// <summary>
		/// Returns the paired realm for the given realm.
		/// </summary>
		public RealmType GetPairedRealm(RealmType realm)
		{
			if (realm == RealmA) return RealmB;
			if (realm == RealmB) return RealmA;
			return realm; // Not in this pair
		}

		/// <summary>
		/// Checks if the given realm belongs to this pair.
		/// </summary>
		public bool Contains(RealmType realm)
		{
			return realm == RealmA || realm == RealmB;
		}
	}

	/// <summary>
	/// Physics and visual properties for each realm.
	/// </summary>
	public class RealmProperties
	{
		// Physics
		public float GravityScale { get; set; } = 1.0f;
		public float Friction { get; set; } = 1.0f;
		public float JumpMultiplier { get; set; } = 1.0f;
		public float MaxSpeed { get; set; } = 1.0f;

		// Visual
		public Color BackgroundColor { get; set; } = Colors.Black;
		public Color AccentColor { get; set; } = Colors.White;
		public string RealmIcon { get; set; } = "?";
		public string RealmName { get; set; } = "Unknown";

		// Gameplay
		public bool CanJump { get; set; } = true;
		public bool CanStopMoving { get; set; } = true;
		public bool HasFloor { get; set; } = true;
	}

	/// <summary>
	/// Central registry for all realm data.
	/// </summary>
	public static class RealmRegistry
	{
		private static readonly Dictionary<RealmType, RealmProperties> _properties = new();
		private static readonly List<RealmPair> _pairs = new();

		static RealmRegistry()
		{
			InitializeProperties();
			InitializePairs();
		}

		private static void InitializeProperties()
		{
			// Growth Realm - Overgrown Jungle
			_properties[RealmType.Growth] = new RealmProperties
			{
				GravityScale = 1.0f,
				Friction = 1.2f, // Slightly grippy (vines/moss)
				JumpMultiplier = 1.0f,
				MaxSpeed = 1.0f,
				BackgroundColor = new Color(0.1f, 0.4f, 0.15f), // Dark green
				AccentColor = new Color(0.3f, 0.8f, 0.4f), // Bright green
				RealmIcon = "🌿",
				RealmName = "Growth",
				CanJump = true,
				CanStopMoving = true,
				HasFloor = true
			};

			// Grid Realm - Cybernetic City
			_properties[RealmType.Grid] = new RealmProperties
			{
				GravityScale = 1.0f,
				Friction = 0.8f, // Slightly slippery (metal)
				JumpMultiplier = 1.0f,
				MaxSpeed = 1.0f,
				BackgroundColor = new Color(0.05f, 0.05f, 0.2f), // Dark blue
				AccentColor = new Color(0.0f, 1.0f, 1.0f), // Neon cyan
				RealmIcon = "⬡",
				RealmName = "Grid",
				CanJump = true,
				CanStopMoving = true,
				HasFloor = true
			};

			// Forge Realm - Volcanic
			_properties[RealmType.Forge] = new RealmProperties
			{
				GravityScale = 1.0f,
				Friction = 0.6f, // Slippery (ash/rock)
				JumpMultiplier = 1.1f, // Slightly higher jumps (heat updrafts)
				MaxSpeed = 1.0f,
				BackgroundColor = new Color(0.3f, 0.1f, 0.05f), // Dark orange
				AccentColor = new Color(1.0f, 0.5f, 0.0f), // Bright orange
				RealmIcon = "🔥",
				RealmName = "Forge",
				CanJump = true,
				CanStopMoving = true,
				HasFloor = true
			};

			// Tundra Realm - Glacial
			_properties[RealmType.Tundra] = new RealmProperties
			{
				GravityScale = 1.0f,
				Friction = 0.3f, // Very slippery (ice)
				JumpMultiplier = 0.9f, // Lower jumps (stiff movement)
				MaxSpeed = 0.9f, // Slower movement
				BackgroundColor = new Color(0.05f, 0.15f, 0.25f), // Dark cyan
				AccentColor = new Color(0.5f, 0.9f, 1.0f), // Light cyan
				RealmIcon = "❄️",
				RealmName = "Tundra",
				CanJump = true,
				CanStopMoving = false, // Slide on ice
				HasFloor = true
			};

			// High-G Realm - Industrial
			_properties[RealmType.HighG] = new RealmProperties
			{
				GravityScale = 2.5f, // Heavy gravity
				Friction = 1.5f, // Very grippy
				JumpMultiplier = 0.3f, // Very low jumps
				MaxSpeed = 0.7f, // Slower movement
				BackgroundColor = new Color(0.2f, 0.05f, 0.05f), // Dark red
				AccentColor = new Color(1.0f, 0.2f, 0.2f), // Bright red
				RealmIcon = "⚓",
				RealmName = "High-G",
				CanJump = true, // Can jump, but very weak
				CanStopMoving = true,
				HasFloor = true
			};

			// Zero-G Realm - Void
			_properties[RealmType.ZeroG] = new RealmProperties
			{
				GravityScale = 0.0f, // No gravity
				Friction = 0.1f, // Almost no friction
				JumpMultiplier = 0.0f, // No jumping (use momentum)
				MaxSpeed = 1.5f, // Faster movement
				BackgroundColor = new Color(0.02f, 0.02f, 0.05f), // Nearly black
				AccentColor = new Color(0.9f, 0.9f, 1.0f), // White
				RealmIcon = "🌌",
				RealmName = "Zero-G",
				CanJump = false, // No jumping in zero-G
				CanStopMoving = false, // Can't stop once moving
				HasFloor = false // No floor concept
			};

			// Matter Realm - Solid Reality
			_properties[RealmType.Matter] = new RealmProperties
			{
				GravityScale = 1.0f,
				Friction = 1.0f,
				JumpMultiplier = 1.0f,
				MaxSpeed = 1.0f,
				BackgroundColor = new Color(0.15f, 0.15f, 0.2f), // Dark gray
				AccentColor = new Color(0.7f, 0.7f, 0.8f), // Light gray
				RealmIcon = "◼",
				RealmName = "Matter",
				CanJump = true,
				CanStopMoving = true,
				HasFloor = true
			};

			// Glitch Realm - Digital/Void
			_properties[RealmType.Glitch] = new RealmProperties
			{
				GravityScale = 0.5f, // Reduced gravity
				Friction = 0.5f,
				JumpMultiplier = 1.5f, // Higher jumps
				MaxSpeed = 1.2f,
				BackgroundColor = new Color(0.0f, 0.0f, 0.0f), // Pure black
				AccentColor = new Color(0.5f, 0.0f, 1.0f), // Purple
				RealmIcon = "⚡",
				RealmName = "Glitch",
				CanJump = true,
				CanStopMoving = true,
				HasFloor = false // Walls are holes
			};
		}

		private static void InitializePairs()
		{
			_pairs.Add(new RealmPair(RealmType.Growth, RealmType.Grid, "Growth vs Grid"));
			_pairs.Add(new RealmPair(RealmType.Forge, RealmType.Tundra, "Thermal Flux"));
			_pairs.Add(new RealmPair(RealmType.HighG, RealmType.ZeroG, "Gravity Core"));
			_pairs.Add(new RealmPair(RealmType.Matter, RealmType.Glitch, "The Singularity"));
		}

		/// <summary>
		/// Gets the properties for a given realm.
		/// </summary>
		public static RealmProperties GetProperties(RealmType realm)
		{
			return _properties.TryGetValue(realm, out var props) ? props : new RealmProperties();
		}

		/// <summary>
		/// Gets the paired realm for the given realm.
		/// </summary>
		public static RealmType GetPairedRealm(RealmType realm)
		{
			foreach (var pair in _pairs)
			{
				if (pair.Contains(realm))
					return pair.GetPairedRealm(realm);
			}
			return realm;
		}

		/// <summary>
		/// Gets the pair that contains the given realm.
		/// </summary>
		public static RealmPair GetPair(RealmType realm)
		{
			foreach (var pair in _pairs)
			{
				if (pair.Contains(realm))
					return pair;
			}
			return null;
		}

		/// <summary>
		/// Gets all realm pairs.
		/// </summary>
		public static List<RealmPair> GetAllPairs()
		{
			return new List<RealmPair>(_pairs);
		}

		/// <summary>
		/// Gets all available realm types.
		/// </summary>
		public static RealmType[] GetAllRealms()
		{
			return (RealmType[])Enum.GetValues(typeof(RealmType));
		}
	}
}
