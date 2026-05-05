# PHASE-SHIFT IMPLEMENTATION ROADMAP

**Project:** Phase-Shift: The Omni-Protocol
**Design Philosophy:** Minimalist UI, Maximalist Difficulty. No hints. No safety nets.

---

## 📋 PRE-IMPLEMENTATION CHECKLIST

### Codebase Audit
- [ ] Review all existing scripts for compatibility
- [ ] Identify what can be reused vs. what needs complete rewrite
- [ ] Document current input mappings and what needs to change
- [ ] Check existing scene structure for what needs updating

### Project Setup
- [ ] Backup current Echo Realm project
- [ ] Create new branch for Phase-Shift development
- [ ] Update project name in `project.godot`
- [ ] Document any asset dependencies

---

## 🔧 PHASE 1: CORE MECHANICS (Priority 1)

### 1.1 Echo-Body System ⭐ CRITICAL

**Tasks:**
- [ ] Create `EchoBody.cs` script
  - [ ] Spawn at player death position
  - [ ] Copy player collision shape
  - [ ] Make solid/interactive (static body)
  - [ ] Store which realm it was created in
  - [ ] Visual: simple colored box (different color per realm)

- [ ] Implement "One Echo Per Realm" rule
  - [ ] Track existing Echo per realm
  - [ ] Delete previous Echo when new one created in same realm
  - [ ] Store Echo references in `GameManager` or `RealmManager`

- [ ] Echo persistence across realm shifts
  - [ ] Echo stays visible/interactive in its creation realm
  - [ ] Echo behavior in other realms (invisible? intangible? both?)

- [ ] Echo cleanup
  - [ ] Remove Echo when level completes
  - [ ] Remove Echo when player respawns at checkpoint
  - [ ] Clear all Echoes on level restart

**Edge Cases to Handle:**
```
┌─────────────────────────────────────────────────────────────┐
│ ECHO-BODY EDGE CASES                                         │
├─────────────────────────────────────────────────────────────┤
│ 1. Player dies while tethered to object                     │
│    → Echo spawns, tether breaks, object returns to normal   │
│                                                              │
│ 2. Echo created inside a wall/collision                     │
│    → Check for valid spawn position, push out if needed     │
│                                                              │
│ 3. Echo created in hazard (lava, spikes)                    │
│    → Allow it, but show visual warning (flickering)         │
│                                                              │
│ 4. Player tries to shift to realm where Echo doesn't exist  │
│    → Echo becomes invisible/intangible, not destroyed       │
│                                                              │
│ 5. Echo created during forced realm shift (glitch timer)    │
│    → Record realm at moment of death, not current realm     │
│                                                              │
│ 6. Echo on pressure plate, player shifts realm               │
│    → Plate stays pressed if Echo remains in that realm      │
│                                                              │
│ 7. Player dies, creates Echo, then dies again immediately   │
│    → First Echo deleted, second Echo created (same realm)   │
│                                                              │
│ 8. Echo created at level boundary (edge of map)             │
│    → Clamp position to valid world bounds                   │
│                                                              │
│ 9. Multiple deaths in quick succession                      │
│    → Rate limit Echo creation to prevent abuse              │
│                                                              │
│ 10. Echo created while falling into void                    │
│     → Allow Echo at death position, even if "out of bounds" │
└─────────────────────────────────────────────────────────────┘
```

---

### 1.2 Kinetic Tether System ⭐ CRITICAL

**Tasks:**
- [ ] Create `KineticTether.cs` script
  - [ ] Tether input detection (new input action)
  - [ ] Raycast/area detection for tetherable objects
  - [ ] Draw tether line (simple Line2D)
  - [ ] Apply spring/rope physics between player and target
  - [ ] Max tether range
  - [ ] Tether release mechanic

- [ ] Tetherable object interface
  - [ ] Create `ITetherable.cs` interface
  - [ ] Implement on Echo, enemies, objects
  - [ ] Each object defines tether behavior (pull, swing, anchor)

- [ ] Tether + Realm interaction
  - [ ] What happens when player shifts while tethered?
  - [ ] Tether breaks if target doesn't exist in new realm
  - [ ] Tether persists if target exists in both realms

- [ ] Combat via tether
  - [ ] Tethered enemy follows player movement
  - [ ] Enemy collision with realm-specific geometry
  - [ ] Enemy death on collision

**Edge Cases to Handle:**
```
┌─────────────────────────────────────────────────────────────┐
│ TETHER EDGE CASES                                            │
├─────────────────────────────────────────────────────────────┤
│ 1. Player shifts realm while tethered                       │
│    → Check if target exists in new realm, break if not       │
│                                                              │
│ 2. Tethered object shifts to non-existent realm             │
│    → Tether breaks, object returns to original position     │
│                                                              │
│ 3. Tether max range exceeded                                 │
│    → Apply increasing force, break at threshold             │
│                                                              │
│ 4. Multiple tetherable objects in range                     │
│    → Tether to closest, or use aim direction                │
│                                                              │
│ 5. Player dies while tethered                               │
│    → Tether breaks immediately, Echo spawns                  │
│                                                              │
│ 6. Tether to Echo, then die again (Echo deleted)            │
│    → Tether breaks before Echo deletion                      │
│                                                              │
│ 7. Tether to object that gets destroyed                      │
│    → Tether breaks, player momentum preserved                │
│                                                              │
│ 8. Tether line intersects with walls                         │
│    → Visual only, or physics-based wrapping?                │
│                                                              │
│ 9. Tether in Zero-G realm                                   │
│    → Enhanced swing, no gravity penalty                      │
│                                                              │
│ 10. Tether in High-G realm                                  │
│     → Reduced effectiveness, heavier feel                   │
└─────────────────────────────────────────────────────────────┘
```

---

### 1.3 Omni-Rig Enhancements (Realm Shifting)

**Tasks:**
- [ ] Update `RealmManager.cs`
  - [ ] Add cooldown system
  - [ ] Add overheat mechanic (3-second lock)
  - [ ] Visual feedback (color flash, progress bar)
  - [ ] Zone-based cooldown triggers

- [ ] Create `CooldownZone.cs`
  - [ ] Area2D that triggers cooldown when entered
  - [ ] Configurable cooldown duration
  - [ ] Visual indicator (different floor color, border)

- [ ] Implement 4 realm pairs
  - [ ] Define realm enum: Growth, Grid, Forge, Tundra, HighG, ZeroG, Matter, Glitch
  - [ ] Each pair shares state (Growth↔Grid, Forge↔Tundra, etc.)
  - [ ] Realm-specific properties (gravity, friction, etc.)

**Edge Cases to Handle:**
```
┌─────────────────────────────────────────────────────────────┐
│ REALM SHIFTING EDGE CASES                                    │
├─────────────────────────────────────────────────────────────┤
│ 1. Player shifts while in mid-air over pit                   │
│    → Allow, but warn if no floor in target realm            │
│                                                              │
│ 2. Player shifts while inside wall (collision mismatch)     │
│    → Push player out to nearest valid position              │
│                                                              │
│ 3. Player shifts during cooldown/overheat                   │
│    → Block shift, show overheat visual                       │
│                                                              │
│ 4. Player in glitch timer zone (forced shift)               │
│    → Override cooldown, force shift at timer end            │
│                                                              │
│ 5. Shift puts player in hazard (lava, spikes)               │
│    → Allow, brief invulnerability or warning flash          │
│                                                              │
│ 6. Shift changes gravity while player moving                 │
│    → Preserve momentum, apply new gravity                    │
│                                                              │
│ 7. Rapid shifting (abuse prevention)                         │
│    → Cooldown increases with each rapid shift                │
│                                                              │
│ 8. Shift at exact moment of death                           │
│    → Death takes priority, Echo in realm at death moment     │
│                                                              │
│ 9. Player shifts while on moving platform                    │
│    → Platform may not exist in other realm                   │
│                                                              │
│ 10. Shift while tethered                                     │
│     → Handle tether break/persistence (see tether cases)    │
└─────────────────────────────────────────────────────────────┘
```

---

### 1.4 Realm System Overhaul

**Tasks:**
- [ ] Define realm architecture
  - [ ] `RealmType` enum with 8 realms (4 pairs)
  - [ ] `RealmPair` class to link paired realms
  - [ ] Realm-specific properties (gravity, friction, colors)

- [ ] Implement realm-specific physics
  - [ ] Zero-G: no gravity, preserve momentum
  - [ ] High-G: increased gravity, reduced jump
  - [ ] Normal: standard physics

- [ ] Realm-specific hazards
  - [ ] Vines (Growth) → Power lines (Grid)
  - [ ] Lava (Forge) → Ice (Tundra)
  - [ ] Walls (Matter) → Holes (Glitch)

- [ ] Realm transition system
  - [ ] Smooth visual transitions
  - [ ] Audio cues for each realm
  - [ ] Particle effects during shift

**Edge Cases to Handle:**
```
┌─────────────────────────────────────────────────────────────┐
│ REALM SYSTEM EDGE CASES                                      │
├─────────────────────────────────────────────────────────────┤
│ 1. Object exists in one realm but not paired realm           │
│    → Define visibility/collision rules per object type      │
│                                                              │
│ 2. Player standing on object that disappears in new realm   │
│    → Player falls, object becomes intangible                │
│                                                              │
│ 3. Enemy in realm that player shifts away from              │
│    → Enemy pauses, disappears, or continues AI?             │
│                                                              │
│ 4. Projectile fired, then realm shifts                      │
│    → Projectile disappears or continues in new realm?      │
│                                                              │
│ 5. Physics body mid-animation when realm shifts             │
│    → Preserve velocity, apply new physics                    │
│                                                              │
│ 6. Gravity change while player is falling                    │
│    → Apply new gravity to current velocity                   │
│                                                              │
│ 7. Realm-specific friction changes                          │
│    → Apply immediately, may cause sliding                    │
│                                                              │
│ 8. Multiple realm transitions in quick succession           │
│    → Stack effects or reset each time?                      │
│                                                              │
│ 9. Realm-specific audio (ambient sounds)                    │
│    → Crossfade between realm audio tracks                    │
│                                                              │
│ 10. Visual realm indicators (UI)                            │
│     → Update HUD with current realm icon/color              │
└─────────────────────────────────────────────────────────────┘
```

---

### 1.5 Shard System

**Tasks:**
- [ ] Create `Shard.cs` script
  - [ ] Collectible area/body
  - [ ] Visual: simple glowing crystal (color per realm)
  - [ ] Collection animation
  - [ ] Persist collection state

- [ ] Shard tracking
  - [ ] Count shards per level
  - [ ] Total shard count across game
  - [ ] Save/load shard progress

- [ ] Shard spending system
  - [ ] UI for spending shards
  - [ ] Create permanent platforms
  - [ ] Create safe-zones
  - [ ] Confirm spend dialog

**Edge Cases to Handle:**
```
┌─────────────────────────────────────────────────────────────┐
│ SHARD SYSTEM EDGE CASES                                     │
├─────────────────────────────────────────────────────────────┤
│ 1. Player collects shard, then dies                          │
│    → Shard remains collected, don't respawn                 │
│                                                              │
│ 2. Shard in realm-specific location                          │
│    → Only accessible in that realm                          │
│                                                              │
│ 3. Player spends all shards, can't progress                 │
│    → Minimum shard requirement for progression?            │
│    → Or allow soft-lock (hardcore design)                    │
│                                                              │
│ 4. Shard spent to create platform, then player dies         │
│    → Platform persists (permanent)                          │
│                                                              │
│ 5. Shard behind Echo-required puzzle                         │
│    → Must die to progress, intentional design                │
│                                                              │
│ 6. Shard count affects ending                               │
│    → Track total, show at end game                           │
│                                                              │
│ 7. Shard in glitch timer zone                                │
│    → May need to time realm shift to collect                 │
│                                                              │
│ 8. Shard on pressure plate                                   │
│    → Need weight (Echo) to access                            │
│                                                              │
│ 9. Shard total vs. level total (12 per level)               │
│    → Track both, display in HUD                              │
│                                                              │
│ 10. Shard respawn on level restart                          │
│     → Only uncollected shards respawn                       │
└─────────────────────────────────────────────────────────────┘
```

---

### 1.6 Glitch Timer (Auto-Shifting Zones)

**Tasks:**
- [ ] Create `GlitchTimerZone.cs`
  - [ ] Area2D that triggers auto-shift
  - [ ] Timer display (countdown)
  - [ ] Force realm shift at timer end
  - [ ] Visual warning (pulsing, color shift)

- [ ] Timer UI
  - [ ] Show countdown when in zone
  - [ ] Audio cue for timer
  - [ ] Visual progress bar/circle

**Edge Cases to Handle:**
```
┌─────────────────────────────────────────────────────────────┐
│ GLITCH TIMER EDGE CASES                                      │
├─────────────────────────────────────────────────────────────┤
│ 1. Player enters zone, timer starts, leaves zone             │
│    → Pause timer, resume on re-entry                         │
│                                                              │
│ 2. Timer forces shift during cooldown                        │
│    → Override cooldown, allow forced shift                   │
│                                                              │
│ 3. Timer forces shift while player in hazard                │
│    → Allow, may save or kill player                          │
│                                                              │
│ 4. Player dies during timer countdown                        │
│    → Timer resets on respawn                                 │
│                                                              │
│ 5. Multiple glitch zones overlapping                         │
│    → Use longest timer, or combine?                          │
│                                                              │
│ 6. Timer forces shift while tethered                         │
│    → Handle tether break (see tether cases)                   │
│                                                              │
│ 7. Timer at 0, player shifts, still in zone                  │
│    → Restart timer immediately                               │
│                                                              │
│ 8. Player tries to shift manually during timer              │
│    → Allow, but timer continues to forced shift              │
│                                                              │
│ 9. Timer zone in paired realm                                │
│    → Does it exist in both realms or just one?               │
│                                                              │
│ 10. Timer forces shift to realm with no floor               │
│     → Intentional difficulty, player must time exit         │
└─────────────────────────────────────────────────────────────┘
```

---

## 🎮 PHASE 2: SECONDARY SYSTEMS (Priority 2)

### 2.1 Drone Companion (Unit 0-R10N)

**Tasks:**
- [ ] Create `Drone.cs` script
  - [ ] Simple box/sphere visual placeholder
  - [ ] Follow player behavior (lerp to position)
  - [ ] Hover animation (bob up/down)
  - [ ] Text display system

- [ ] Drone dialogue system
  - [ ] Triggered events (death, shard, etc.)
  - [ ] Random ambient commentary
  - [ ] Story-related dialogue
  - [ ] Click/voice sound effects

**Edge Cases:**
```
┌─────────────────────────────────────────────────────────────┐
│ DRONE EDGE CASES                                             │
├─────────────────────────────────────────────────────────────┤
│ 1. Player dies - does drone respawn?                         │
│    → Yes, drone respawns with player                         │
│                                                              │
│ 2. Drone gets stuck behind wall                               │
│    → Drone can phase through walls to reach player           │
│                                                              │
│ 3. Drone in different realm than player                      │
│    → Drone always visible, realm-agnostic                    │
│                                                              │
│ 4. Multiple dialogue triggers at once                        │
│    → Queue dialogue, play in sequence                        │
│                                                              │
│ 5. Drone dialogue during combat/tense moment                │
│    → May delay or skip for pacing                            │
└─────────────────────────────────────────────────────────────┘
```

---

### 2.2 Pressure Plates & Triggers

**Tasks:**
- [ ] Create `PressurePlate.cs`
  - [ ] Detect player AND Echo weight
  - [ ] Visual feedback (pressed/unpressed state)
  - [ ] Trigger linked mechanism
  - [ ] Realm-specific activation

- [ ] Create `TriggerMechanism.cs`
  - [ ] Doors, platforms, hazards
  - [ ] Link to pressure plates
  - [ ] One-time vs. reusable triggers

**Edge Cases:**
```
┌─────────────────────────────────────────────────────────────┐
│ PRESSURE PLATE EDGE CASES                                    │
├─────────────────────────────────────────────────────────────┤
│ 1. Echo holds plate, player shifts realm                      │
│    → Plate stays pressed if Echo remains in that realm       │
│                                                              │
│ 2. Multiple objects on plate                                 │
│    → Plate stays pressed until all removed                   │
│                                                              │
│ 3. Plate is realm-specific                                   │
│    → Only exists/active in one realm                         │
│                                                              │
│ 4. Player on plate, dies, Echo spawns elsewhere              │
│    → Plate releases, mechanism resets                        │
│                                                              │
│ 5. Plate triggers one-time event (door opens)                │
│    → Door stays open, plate can release                       │
└─────────────────────────────────────────────────────────────┘
```

---

### 2.3 Projectiles & Hazards

**Tasks:**
- [ ] Create `Projectile.cs`
  - [ ] Realm-specific behavior
  - [ ] Can be blocked by Echo
  - [ ] Collision detection
  - [ ] Visual: simple colored circle

- [ ] Create `Hazard.cs`
  - [ ] Spikes, lava, lasers
  - [ ] Realm-specific (lava→ice, etc.)
  - [ ] Instant kill vs. damage

**Edge Cases:**
```
┌─────────────────────────────────────────────────────────────┐
│ PROJECTILE/HAZARD EDGE CASES                                 │
├─────────────────────────────────────────────────────────────┤
│ 1. Projectile fired, realm shifts                            │
│    → Projectile disappears or continues?                      │
│                                                              │
│ 2. Echo blocks projectile                                    │
│    → Projectile destroyed, Echo takes no damage              │
│                                                              │
│ 3. Hazard in one realm, safe in other                        │
│    → Lava (Forge) → Ice (Tundra)                             │
│                                                              │
│ 4. Player in hazard when realm shifts                        │
│    → May save or kill player                                 │
│                                                              │
│ 5. Projectile hits Echo, then player dies                   │
│    → Echo deleted, projectile gone                           │
└─────────────────────────────────────────────────────────────┘
```

---

### 2.4 Enemy System

**Tasks:**
- [ ] Update `Enemy.cs`
  - [ ] Make tetherable
  - [ ] Realm-specific behavior
  - [ ] Death via realm collision
  - [ ] Simple AI (patrol, chase)

**Edge Cases:**
```
┌─────────────────────────────────────────────────────────────┐
│ ENEMY EDGE CASES                                             │
├─────────────────────────────────────────────────────────────┤
│ 1. Enemy tethered, realm shifts                              │
│    → Enemy may disappear if not in new realm                 │
│                                                              │
│ 2. Enemy killed via realm collision                         │
│    → Check collision with realm-specific geometry            │
│                                                              │
│ 3. Enemy in realm that player shifts from                    │
│    → Enemy pauses or continues?                             │
│                                                              │
│ 4. Multiple enemies, tether one                              │
│    → Other enemies continue normal behavior                  │
└─────────────────────────────────────────────────────────────┘
```

---

### 2.5 Cipher System (Deferred - Can Add Later)

**Tasks:**
- [ ] Create cipher symbol system
- [ ] Place symbols in world
- [ ] Encode Architect logs with cipher
- [ ] Player decoding mechanism

---

## 🗺️ PHASE 3: LEVEL DESIGN (Priority 3)

### 3.1 Level Rebuild

**Tasks:**
- [ ] Tutorial level
  - [ ] Basic movement
  - [ ] Realm shifting
  - [ ] Echo creation
  - [ ] Simple puzzle

- [ ] Chamber 1
  - [ ] Growth vs Grid realm pair
  - [ ] Echo puzzles
  - [ ] Shard placement (12 total)
  - [ ] First Architect log

- [ ] Chamber 2
  - [ ] Thermal Flux (Forge vs Tundra)
  - [ ] Tether mechanics
  - [ ] Glitch timer zones
  - [ ] Drone introduction

- [ ] Chamber 3
  - [ ] Gravity Core (High-G vs Zero-G)
  - [ ] Triple-phase lock puzzles
  - [ ] Complex Echo + Tether combos

**Level Design Edge Cases:**
```
┌─────────────────────────────────────────────────────────────┐
│ LEVEL DESIGN EDGE CASES                                      │
├─────────────────────────────────────────────────────────────┤
│ 1. Puzzle requires Echo, but player has no deaths left      │
│    → Ensure multiple solutions or restart point             │
│                                                              │
│ 2. Shard behind impossible-seeming barrier                   │
│    → Barrier is realm-specific                              │
│                                                              │
│ 3. Checkpoint placement                                      │
│    → Don't make player replay too much                       │
│                                                              │
│ 4. Realm mismatch at puzzle solution                         │
│    → Clear visual cues for correct realm                    │
│                                                              │
│ 5. Soft-lock prevention                                      │
│    → Always have forward progress option                    │
└─────────────────────────────────────────────────────────────┘
```

---

### 3.2 Ending System

**Tasks:**
- [ ] Track shard total
- [ ] Track cipher completion
- [ ] Implement 3 endings
- [ ] Ending conditions check

---

## 🎨 PHASE 4: POLISH (Deferred)

### 4.1 Visual Design
- [ ] Replace placeholder colors with actual art
- [ ] Character design (Kaelen)
- [ ] Drone design (Unit 0-R10N)
- [ ] Realm-specific aesthetics
- [ ] Particle effects

### 4.2 Audio
- [ ] Realm-specific ambient sounds
- [ ] Sound effects
- [ ] Music
- [ ] Drone voice sounds

### 4.3 UI/UX
- [ ] Minimalist HUD
- [ ] Cipher decoding interface
- [ ] Shard spending UI
- [ ] Ending screens

---

## 📝 IMPLEMENTATION ORDER (Step-by-Step)

### Sprint 1: Foundation (Week 1-2)
1. Update project structure and backup
2. Create realm architecture (enum, pairs, properties)
3. Update `RealmManager.cs` with new realm system
4. Implement basic realm-specific physics (gravity)
5. Test realm shifting with new system

### Sprint 2: Echo-Body (Week 2-3)
6. Create `EchoBody.cs` with basic spawning
7. Implement "one Echo per realm" rule
8. Add Echo persistence across realm shifts
9. Handle all Echo edge cases
10. Test Echo as platform, weight, blocker

### Sprint 3: Kinetic Tether (Week 3-4)
11. Create `KineticTether.cs` with basic tethering
12. Implement `ITetherable` interface
13. Add tether physics (spring/rope)
14. Handle tether + realm interaction
15. Test tether combat (enemy collision)

### Sprint 4: Omni-Rig Enhancements (Week 4)
16. Add cooldown system to `RealmManager`
17. Implement overheat mechanic
18. Create `CooldownZone.cs`
19. Add visual feedback for cooldown/overheat
20. Test cooldown in gameplay

### Sprint 5: Shard System (Week 5)
21. Create `Shard.cs` collectible
22. Implement shard tracking
23. Add shard spending system
24. Create test level with shards
25. Test shard economy

### Sprint 6: Glitch Timer (Week 5-6)
26. Create `GlitchTimerZone.cs`
27. Add timer UI
28. Implement forced realm shift
29. Test timer in gameplay scenarios
30. Handle timer edge cases

### Sprint 7: Drone & Secondary Systems (Week 6-7)
31. Create `Drone.cs` with follow behavior
32. Implement dialogue system
33. Create `PressurePlate.cs`
34. Create `TriggerMechanism.cs`
35. Test drone + pressure plate combos

### Sprint 8: Level Rebuild (Week 7-9)
36. Rebuild Tutorial level
37. Rebuild Chamber 1 (Growth vs Grid)
38. Rebuild Chamber 2 (Thermal Flux)
39. Rebuild Chamber 3 (Gravity Core)
40. Playtest and iterate

### Sprint 9: Integration & Polish (Week 9-10)
41. Integrate all systems
42. Handle cross-system edge cases
43. Performance optimization
44. Bug fixing
45. Prepare for visual polish phase

---

## ⚠️ CRITICAL INTEGRATION POINTS

These are where systems interact and need special attention:

1. **Death + Realm + Tether**: Player dies while tethered in specific realm
2. **Echo + Pressure Plate + Realm**: Echo holds plate across realm shift
3. **Glitch Timer + Cooldown + Tether**: Forced shift during cooldown while tethered
4. **Shard + Echo + Realm**: Shard requires Echo in specific realm
5. **Enemy + Tether + Realm**: Enemy collision with realm-specific geometry

---

## 🧪 TESTING CHECKLIST

For each system, test:
- [ ] Normal operation
- [ ] Edge cases
- [ ] Cross-system interaction
- [ ] Performance impact
- [ ] Save/load persistence
- [ ] Player frustration factor (is it fun or just hard?)

---

## 📊 REALM PAIRINGS REFERENCE

| Realm Pair | Visual Aesthetic | Environmental Hazard |
| :--- | :--- | :--- |
| **Growth vs. Grid** | Overgrown Jungle (Green) vs. Cybernetic City (Neon) | Vines in the Jungle are static; in the City, they are high-voltage power lines. |
| **Thermal Flux** | Volcanic Forge (Orange) vs. Glacial Tundra (Cyan) | Rising lava in the Forge becomes solid (but slippery) ice in the Tundra. |
| **Gravity Core** | High-G Industrial (Red) vs. Zero-G Void (White) | In High-G, you can't jump. In Zero-G, you can't stop moving once you start. |
| **The Singularity** | Solid Reality (Matter) vs. The Glitch (Digital/Void) | Walls in Reality are walkable; in the Glitch, they are "holes" you fall through. |

---

## 🎮 INPUT CONTROLS REFERENCE

| Action | Keys | Controller |
|--------|------|------------|
| Move Left | A / Left Arrow | Left Stick |
| Move Right | D / Right Arrow | Left Stick |
| Jump | Space / W | A Button |
| Realm Shift | E | Y Button |
| Pulse Scan | Q | Left Bumper |
| Anchor Use | F | X Button |
| **Tether** | **R** | **Right Bumper** *(NEW)* |

---

## 📚 NARRATIVE REFERENCE

### The Protagonist
**Kaelen** - A Surveyor on a solo mission to map the "Dead Zones" of the Andromeda Fringe. His story is told through his exhaustion—the way he limps after a long fall, or how his breath fogs up his visor in the Ice Realm.

### The Antagonist: The Architect
The man who built the Anchor. He isn't a villain in the traditional sense; he is a warning. He failed to balance the worlds, and his voice becomes increasingly frantic as you progress, eventually revealing that **you** are his final attempt at a solution.

### The Drone (Unit 0-R10N)
The Drone is your only companion. Its voice is a series of mechanical clicks translated into text on your visor.

**Sample Dialogue:**
- *On First Death:* `UNIT 0-R10N: Biological termination detected. Initiating Snapshot Protocol. Don't worry, Pilot... the previous you was a perfect height for a stepping stone.`
- *On Finding a Shard:* `UNIT 0-R10N: Fragment detected. My memory banks are... [STATIC] ...remembering a forest that hasn't grown yet.`

### The Endings

1. **The Stabilizer (Standard):** You repair the Anchor. You choose one world to save. The credits roll over a silent, empty planet.
2. **The Sacrifice (Hard):** You use your own Phase-Rig as the final Shard. Kaelen becomes a permanent "Echo," a bridge that connects all worlds. The planet is saved, but you are a ghost.
3. **The Architect's Legacy (Hidden - 100% Shards + All Ciphers):** You realize the Architect is **you** from a future loop. You break the cycle, destroying the Anchor and letting the worlds drift naturally.

---

## 🔄 VERSION HISTORY

- **v1.0** - Initial roadmap created (April 12, 2026)

---

*This roadmap is a living document. Update as implementation progresses and new requirements emerge.*
