# Phase-Shift: The Omni-Protocol

**Minimalist UI, Maximalist Difficulty**

A 2D puzzle-platformer built in Godot 4.6 with C# (.NET 8.0), where you shift between 8 interconnected realms to solve environmental puzzles, using death itself as a tool.

---

## Story

You play as **Kaelen**, a Surveyor mapping the "Dead Zones" of the Andromeda Fringe. Armed with the Phase-Rig (Omni-Protocol), you can shift between paired realms—each with unique physics and hazards. Your only companion is **Unit 0-R10N**, a drone whose mechanical dialogue hints at a larger mystery: **The Architect**, who built the Anchor, is watching your every move.

---

## Core Mechanics

### Realm Shifting

Shift between 4 pairs of realms (8 total), each with distinct physics, visuals, and hazards:

| Realm Pair | Visual Aesthetic | Key Physics/Hazard |
|------------|------------------|--------------------|
| **Growth Grid** | Overgrown Jungle (Green) Neon Cybernetic City | Vines High-voltage power lines |
| **Forge Tundra** | Volcanic Forge (Orange) Glacial Tundra (Cyan) | Rising lava Slippery ice |
| **High-G Zero-G** | Industrial Red Void White | High gravity (can't jump) Zero gravity (can't stop) |
| **Matter Glitch** | Solid Reality (Gray) Digital Void (Purple) | Solid walls Walkable holes |

### Echo-Body System

When you die, an **Echo** spawns at your death position:
- One Echo per realm, solid only in its creation realm
- Use Echoes as platforms, weights for pressure plates, or blockers
- Ghosted (intangible) when viewing from other realms

### Kinetic Tether

Press **R** (Right Bumper) to tether to Echoes or enemies:
- Tether to Echoes to pull yourself toward them (spring physics)
- Tether to enemies to drag them into walls for instant kills
- Tether breaks automatically on realm mismatch or over-stretch

### Secondary Systems

- **Shard Collection**: Collect 12 shards per level to unlock permanent platforms/safe-zones
- **Drone Companion (Unit 0-R10N)**: Provides narrative quips on death, shard collection, and story beats
- **Glitch Timer Zones**: Force realm shifts after a countdown—plan your exit!
- **Pressure Plates & Triggers**: Use Echoes or player weight to open doors/activate mechanisms

---

## Controls

| Action | Keyboard | Controller |
|--------|----------|------------|
| Move | A/D or Arrow Keys | Left Stick |
| Jump | Space / W | A Button |
| Realm Shift | E | Y Button |
| Pulse Scan | Q | Left Bumper |
| Anchor Use | F | X Button |
| **Tether** | **R** | **Right Bumper** |

---

## Endings

1. **The Stabilizer (Standard)**: Repair the Anchor, choose one world to save.
2. **The Sacrifice (Hard)**: Use your Phase-Rig as the final Shard—Kaelen becomes a permanent Echo bridging all worlds.
3. **The Architect's Legacy (Hidden)**: Collect 100% Shards + decode all Ciphers to break the time loop.

---

## Technical Details

- **Engine**: Godot 4.6 (Forward Plus, C#)
- **.NET Version**: 8.0
- **Viewport**: 320x180 (canvas_items stretch, scaled to 1280x720)
- **Autoloads**: GameManager, EchoManager, EndingManager

---

## Development Status

**Overall Progress: 78% (7/9 Sprints Complete)**

| Sprint | Focus | Status |
|--------|-------|--------|
| 1 | Foundation (Realm Architecture, Physics) | Complete |
| 2 | Echo-Body System | Complete |
| 3 | Kinetic Tether | Complete |
| 4 | Omni-Rig Enhancements (Cooldown/Overheat) | Complete |
| 5 | Shard System | Complete |
| 6 | Glitch Timer Zones | Complete |
| 7 | Drone & Secondary Systems (Pressure Plates, Triggers) | Complete |
| 8 | Level Rebuild (Tutorial + 3 Chambers) | Editor Work |
| 9 | Integration & Polish | Not Started |

---

## How to Run

1. Install [Godot 4.6+ with .NET support](https://godotengine.org/download)
2. Clone/open this project folder in Godot
3. Set `scenes/main_menu.tscn` as the main scene (already configured)
4. Press **Play** (F5) to launch

---

*Last Updated: May 4, 2026*