# Game Design Document — Project Grimoire *(Working Title)*

> **High Concept:** An alchemy-engineering Tower Defense inspired by *Opus Magnum*, *Path of Exile*, *Ars Magica / Tyranny*, and *Teamfight Tactics*. Players assemble hot-swappable spell machines on semi-guided maps, discovering emergent world-state reactions and optimizing contraptions across competing metrics.

---

## 1. Core Pillars

1. **Systemic Exploration (Huge Combinatorial Space)**
   - Schools combine freely (both inside a single tower and across the battlefield) so the build space is too vast for naive search, yet intuitive for a human because every reaction follows consistent physical/arcane rules.
2. **Opus Magnum Optimization**
   - Beating a level is accessible via many builds; *mastering* a level means optimizing across competing metrics (**Gold Spent**, **Clear Time**, **Footprint**) and comparing against histograms.
3. **Progressive Handcrafted Difficulty (No Single Dominant Strategy)**
   - Late-game levels demand efficient multi-step interactions, varied objectives, and adaptation to readable physical enemy rules—never "Oil + Fire always wins" and never arbitrary elemental weakness tables.
4. **Fun, Frictionless Iteration**
   - Failure is data, not punishment. Instant wave retries, 100% refunds, tactical pause, and clear reaction diagnostics turn every wipe into a quick lab experiment.

---

## 2. Magic System Tenets (From `magic.md`)

Every school, support gem, and enemy must pass these tests:
- **A spell is a verb:** Defined by what it does to space and state, never damage color. Resistances are predictable physical rules, not lookup tables.
- **Count differences that change decisions:** No filler sidegrades; every option exists because a visible battlefield situation makes it right.
- **Give "X but bigger" one home:** Scaling lives in dedicated outlets (Purity/Resonance and Scaling Supports), never as a catalogue of "Fireball I / II / III".
- **Interactions multiply, items add:** State-driven world reactions scale combinatorially without forcing players to memorize 45 bespoke hybrid pairs.
- **Setup and payoff:** Pure setup spells (0 direct damage) multiply payoff spells; upstream-to-downstream placement is the core spatial puzzle.
- **Every cast leaves a mark:** Spells paint tiles, coat bodies, spawn clouds, or alter geometry that subsequent casts react with.
- **Discovery of rules > items:** Uncovering a new interaction retroactively transforms how you read every spell you already own.

---

## 3. Game Modes & Core Loop (Split Structure)

### Mode A: Campaign / Laboratory (Opus Magnum Mode)
- **Structure:** Handcrafted multi-act campaign with escalating mechanics, curated level landmarks, and varied objectives.
- **Economy:** Deterministic starting Gold + fixed wave income + deterministic access to unlocked spells/supports/apparatus.
- **Iteration:**
  - **100% refund** on selling/moving Pedestals, spells, and apparatus between waves.
  - **Instant "Retry Wave"** button rewinds cleanly to pre-wave prep with your exact board intact.
  - **Multiple Blueprint Slots** per level (e.g., save a "Budget" build alongside a "Speedrun" build).
- **Mastery:** Post-level **Opus Magnum Histograms** for **Gold Spent**, **Clear Time**, and **Footprint**, plus optional constraint medals.

### Mode B: The Crucible (TFT Auto-Battler Draft Mode)
- **Structure:** 12–15 wave escalating runs unlocked once players grasp the fundamentals.
- **Economy:** 5-slot randomized **Shop** between waves (Spells, Supports, Utility Apparatus), **Rerolls**, **Gold Interest**, and **Milestone Augment Drafts**.
- **Duplicate Synergy:** Rolling duplicate spells in the shop naturally feeds the **Resonance (Doubling Down)** system—creating a TFT-like upgrade thrill without reducing spells to bland stat sticks.

---

## 4. Pedestal Architecture (Hot-Swappable PoE Links)

Towers are blank **Pedestals** placed on designated map pads. Spells and supports can be freely hot-swapped between waves.

```text
  [ 1. CARRIER SPELL ]  +  [ 2. INFUSION SPELL (Optional) ]
            |
     +------+------+
     |             |
 [ 3. SUPPORT ] [ 4. SUPPORT ]
```

### Spell Assembly & Purity Rules
Every Base Spell has two halves: a **Delivery Verb** (geometry/pattern) and an **Essence** (world state/effect).

| Pedestal Configuration | Cost | Behavior & Tradeoff |
|---|---|---|
| **Pure Single (`A + Empty`)** | 1 Spell Card | **100% Purity.** Fast cast speed, full base potency & state application. Lean and cheap. |
| **Hybrid Infusion (`A + B`)** | 2 Spell Cards | **Split Purity** (e.g., ~75% potency each, slightly slower cooldown). Uses **A's Delivery Verb** to apply **A's Essence**, then **B's Essence**. **Order matters (`A + B ≠ B + A`):** e.g., `Tide + Storm` wets *then* immediately zaps the puddle; `Storm + Tide` zaps first, then leaves the target wet for the next shot/pedestal. |
| **Mastery (`A + A`)** | 2 Matching Cards | Doubling down on the same spell keeps full purity and unlocks that spell's **Mastery** (a qualitative behavior upgrade, not just flat damage). Two different spells of one school are **Resonance**; see [towers.md](towers.md). |

*Design tension:* Do you spend 2 Pedestal pads for two Pure high-potency casts, compress `A + B` onto 1 pad to save footprint and self-trigger, or double down `A + A` for a school's Mastery effect?

---

## 5. The 10 Magic Schools (5 Material + 5 Esoteric Laws)

Inspired by *Ars Magica*, *Tyranny*, and *Mage: The Ascension* (combinatorial schools that transform each other) with *Elden Ring*-style mythic flavor.

### Ring I: The 5 Material Schools (Substance & Energy)

| # | School | Carrier Verb (Shape) | Essence / Mark | Doubled-Down Resonance (`A + A`) | Lore Hook |
|---|---|---|---|---|---|
| 1 | **Pyromancy (Flame)** | Close sweeping cone | **Burning** (DoT; spreads on contact) | **Wildfire:** Cone leaves persistent *Ember Ground* and leaps across 1-tile gaps. | *Born in siege kilns; fire remembers everything it consumes.* |
| 2 | **Hydromancy (Tide)** | Lobbed splash / flood | **Wet** (ground puddle + soaked; 0 direct dmg) | **Deluge:** Floods a cross-pattern of tiles and gently washes foes backward. | *Tide-callers never strike a foe; they drown the ground beneath them.* |
| 3 | **Tempest (Storm)** | Instant hitscan bolt | **Charged** (auto-chains across *Wet* & *Iron*) | **Superconductor:** Arcs leap dry 1-tile gaps and leave residual static on conduits. | *Stolen by lightning-catchers who nailed copper into mountain peaks.* |
| 4 | **Cryomancy (Frost)** | Radial pulse / nova | **Chilled → Frozen** (immobile + *Brittle*; freezes *Wet* → *Ice*) | **Permafrost:** Instant freeze without needing *Wet*; Ice Sheets never melt naturally. | *The art of stopping motion until stone itself shatters like glass.* |
| 5 | **Ferromancy (Iron)** | Slow heavy tectonic spike | **Ironclad / Sundered** (shreds flat armor; embeds conductive iron) | **Crucible Spike:** Pierces armor completely and leaves a standing *Iron Spike* on the lane. | *Forge-wrights who realized metal obeys lightning, heat, and gravity alike.* |

### Ring II: The 5 Esoteric Laws (Reality Multipliers)

| # | School | Carrier Verb (Shape) | Essence / Mark | Doubled-Down Resonance (`A + A`) | Lore Hook |
|---|---|---|---|---|---|
| 6 | **Entropy (Blight)** | Seeping vial / miasma trail | **Blighted / Volatile** (heavy slow, corrodes flat armor, flammable) | **Ruin Mire:** Corrosion strips armor permanently and leaves a lingering toxic cloud. | *Alchemists who bottled the slow rot of fallen empires.* |
| 7 | **Gravitation (Force)** | Singularity pull well | **Weighted / Displaced** (pulls foes/clouds inward; grounds Flyers) | **Event Horizon:** Massive pull radius + crushes grouped foes together for bonus *Impact*. | *Stargazers who learned weight is just a suggestion.* |
| 8 | **Sympathy (Link)** | Chaining tether beam | **Bound** (0 dmg; mirrors states & reactions across linked targets/walls) | **Web of Fate:** Links up to 4 targets/tiles simultaneously and persists across waves' spacing. | *Two stones cut from one quarry still bleed when the other is struck.* |
| 9 | **Chronomancy (Time)** | Delayed sigil / stasis field | **Dilated / Echoed** (freezes state timers; repeats next reaction after 1.5s) | **Temporal Loop:** Echo triggers *twice* (at reduced decay) and halts enemy cooldowns/wards. | *Clockmakers who pinned seconds to the floor like insects.* |
| 10 | **Astral (Light)** | Continuous channeled beam | **Illuminated** (ramps potency over time; bounces off *Ice / Iron / Prisms*) | **Solar Lance:** Pierces targets while continuing to bounce off reflective surfaces. | *Prism-monks who bent starlight down narrow stone corridors.* |

---

## 6. World-State Reaction System (Output Feeds Input)

World reactions trigger automatically—no augment required—whenever essences meet compatible tile, body, or cloud states.

### Key State Layers
- **Tile States:** `Wet`, `Ice Sheet`, `Blight Mire`, `Ember / Scorched`, `Iron Spikes`
- **Body States:** `Soaked`, `Burning`, `Charged`, `Chilled / Frozen`, `Ironclad`, `Blighted`, `Bound`, `Echoed`, `Illuminated`
- **Air / Cloud States:** `Steam Cloud`, `Miasma Cloud` *(affects Flyers too; pushed/pulled by Force and Wind Tunnels!)*

Exact rules (timings, who consumes what) live in `sim/World.cs`; this section is intent. Act 1 also has the minor reactions **Melt** (Flame on Ice → Wet), **Thaw** (Flame on Frozen → Soaked), and **Quench** (Frost on Burning/Ember).

### Flagship Reaction Chains
- **Conduct** (`Wet` / `Iron` + `Storm`): Auto-chains across all connected wet tiles, soaked bodies, iron-spiked enemies, and Copper Conduits.
- **Flash Freeze** (`Wet` + `Frost`): Instantly freezes soaked foes and converts wet tiles into low-friction **Ice Sheets** (3x slide distance).
- **Shatter** (`Frozen` + heavy `Iron` slam *or* high-speed **Wall-Slam**): Massive armor-piercing AoE shrapnel burst. Consumes `Frozen`.
- **Steam Cloud** (`Wet` + `Flame`): Spawns a drifting **Steam Cloud** (blinds/slows + applies `Wet` to both ground and Flyers).
  - *Chain forward:* **Force** drags the Steam Cloud into a choke → **Storm** chains through airborne flyers inside it, **OR** **Astral Beam** hits the Steam and **scatters** into a wide searing cone!
- **Detonate** (`Blight Mire` + `Flame`): High-potency explosion that breaks Flat Armor. Consumes Mire, leaves Scorched ground.
- **Dilute & Spread** (`Blight Mire` + `Tide`): Washes Mire across adjacent tiles, multiplying coverage.
- **Red-Hot Iron** (`Ironclad / Iron Spike` + `Flame` or `Astral`): Heats embedded iron to deal amplified armor-ignoring burn and boil nearby puddles.
- **Magnetic Yank** (`Ironclad` + `Force`): Pulls/pushes metal-coated enemies at 2x force—even **Heavies** and **Flyers**—slamming them into Walls.
- **Optical Refraction** (`Astral Beam` + `Ice Sheet`, `Iron Spike`, or `Prism Pillar`): Redirects or splits the continuous beam around corners without resetting its potency ramp.
- **Mirror Fate** (`Bound` + *any state/reaction*): Applies the reaction simultaneously to every tethered target (even across split lanes or onto Flyers).
- **Temporal Acceleration / Cascade** (`Echoed` + *any reaction*): Re-triggers the reaction 1.5s later without re-applying setup; `Chrono` on `Blight` or `Burning` snaps remaining DoT into an instant burst.

---

## 7. PoE-Style Support Gems & Utility Apparatus

### Support Gems (2 Slots per Pedestal — Zero "+10% Dmg" Filler)
1. **Scaling Supports** (*One home for "X but bigger"*):
   - **Overcharge:** 2.5x potency & state-stacking, 0.5x cast speed *(breaks Flat Armor)*.
   - **Rapid:** 2x cast speed, 0.5x potency *(rapidly stacks Chill/Burn/Wet or strips Wards)*.
   - **Amplify Area:** Larger cone/nova/puddle radius, longer cooldown.
2. **Geometry Supports:**
   - **Split (+2 Projectiles):** Fires multiple deliveries at a spread.
   - **Pierce / Fork:** Alters line and bolt trajectories.
   - **Lingering:** Ground/cloud marks persist 2x longer.
   - **Reverse Polarity:** Flips directional verbs (e.g., *Force* Singularity Pull → Directional Gust Push!).
3. **Logic & Trigger Supports** (*Opus Magnum wiring*):
   - **Condition — Only if `[State]`:** Holds cooldown until target is `Frozen` / `Wet` / `Blighted` / `Echoed`.
   - **Trigger — On Adjacent Reaction:** Fires automatically when a reaction occurs within 2 tiles.
   - **Priority — `[Rule]`:** Target Densest Cluster / Highest Flat Armor / First / Furthest.

### Utility Apparatus (Placed Directly on Walkable Chamber Tiles)
Players edit the interior of handcrafted level skeletons using interactive apparatus (as long as a valid enemy path remains open):
- **Stone Wall:** Shapes pathing + inflicts mass-based **Wall-Slam** damage when *Force* shoves enemies into it (triggers **Shatter**!).
- **Copper Conduit:** Conducts **Storm** across dry gaps and stores charge until discharged.
- **Basin / Dam:** Traps **Tide** and **Blight** fluids permanently, creating persistent reaction vats.
- **Prism Pillar:** Reflects or splits **Astral Beams** and ricochets projectiles around corners.

---

## 8. Semi-Guided Level Architecture & Progression

### Map Skeleton Grammar
Each handcrafted level consists of:
1. **Runic Pedestal Pads:** Designated high-ground or socket tiles for Pedestals. Later levels feature puzzle pads (e.g., *Echo Pad* with +1 Support slot, *Twin-Link Pads* wired with permanent *Sympathy*).
2. **Editable Chambers:** Open corridors and arenas where players place Utility Apparatus to build reaction chambers and control flow.
3. **Environmental Landmarks:** Free *Water Springs*, directional *Wind Tunnels*, *Chasms* (knockback kills / Flyer shortcuts), and *Split Lanes*.

### Campaign & Discovery Progression
- **Act 1 (Foundations):** The vertical slice opens all ten schools and six supports for exploration across four levels (*First Rain, Kiln Road, Glass Lake, The Sunken Causeway*). In the full campaign it introduces *Tide, Storm, Flame, Frost* + basic walls/conduits, and the rest arrive in Acts 2–3.
- **Act 2 (Matter & Force):** Introduces *Iron, Entropy, Force* + Dams & Flat-Armor enemies. Unlocks Shatter, Detonate, Wall-Slam, and Red-Hot Iron.
- **Act 3 (Arcane Laws):** Introduces *Sympathy, Chrono, Astral* + Prism Pillars & complex multi-lane puzzles. Every prior Act's spells retroactively explode in possibility.
- **The Discovery Grimoire:** Starts mostly obscured (`[Wet] + [???] = ???`). Triggering a new reaction live in combat logs it into the Grimoire with a micro-diagram and flavor line.
- **Objective Variety:** Standard Clear, **Endurance** (survive X minutes), **Blitz** (clear in under X seconds), **Minimalist** (max N Pedestals), and **Alchemist** (reaction kills only).

---

## 9. Combat Math & Enemy Archetypes (Readable Physical Rules)

- **Flat Armor:** `Damage = max(1, Hit - FlatArmor)` — makes nonlinear scaling (*Overcharge*, *Iron*, *Shatter*, *Detonate*) mathematically distinct from rapid-tick damage (*Burning*, *Storm*, *Rapid*).
- **Density Scaling:** Grouping enemies via *Force*, *Walls*, or *Blight* multiplies contact spread, AoE shatter, and chain arcs.

Act 1 fields Hollows (swarmers), Juggernauts, Wisps (flyers), Wardens (spell-wards), Tideborn (water-bearers), and the Hollow King.

| Archetype | Physical Rule | Systemic Counters (Multiple Viable Paths) |
|---|---|---|
| **Swarmers** | Low HP, huge numbers, fast | *Wet+Storm*, *Flame* spread, *Force+AoE*, *Blight* trails |
| **Juggernauts** | High Flat Armor, slow | *Iron* sunder, *Frozen+Shatter*, *Blight* corrosion, *Overcharge*, ramped *Astral* |
| **Heavies** | High Mass (resists knockback/pull) | Lubricate with *Ice* or *Blight*, or coat in *Iron* for Magnetic Yank |
| **Flyers** | Ignore ground puddles & chasms | Ground with *Force*, hit via *Steam Clouds*, link via *Sympathy*, *Storm* / *Astral* |
| **Element-Bearers** | Shrug off own element **and** leave its mark behind | Exploit their trail (zap a Hydro-Bearer's path!) or avoid premature detonation (Pyro-Bearer on Blight) |
| **Spell-Wards** | Negate 1 hit every 3s | Rapid ticks (*Flame*, *Astral* beam, *Rapid* support) to strip ward before heavy payoff |

---

## 10. Failure, Iteration & Optimization Metrics

- **Lives:** 20 per level. A leak costs the enemy's weight (Hollow 1, Juggernaut 3, Hollow King 10); a wave that empties them falls and rewinds with lives restored.
- **Zero-Punishment Loop:** If a wave leaks, players see a concise **Lab Diagnostic** (*"3x Juggernauts blocked 82% of Burning ticks with 15 Flat Armor"*) alongside a 1-click **Retry Wave (Edit Board)** button.
- **Playback Controls:** Tactical Pause, `0.5x / 1x / 2x` speed, and tile/enemy hover inspection showing active states and timers.
- **Opus Magnum Report (Post-Level):**
  - Histograms for **Gold Spent**, **Clear Time**, and **Tile/Pedestal Footprint**.
  - **Reaction Breakdown Chart:** Shows % of total damage/kills by reaction vs. direct hits.
  - **New Discoveries Banner:** Celebrates any Grimoire interactions unlocked during the run.

---

## 11. Next Steps (Upcoming Design Phases)
- [ ] **UI/UX Paper Screens:** Map/Prep HUD, Pedestal Socket Inspector (Carrier + Infusion + Supports), Discovery Grimoire, Crucible TFT Shop overlay, and Post-Level Alchemist Report.
- [x] **Numerical Prototype / First 3 Levels:** Act 1 schools, stats, and reactions in `sim/`; levels 1-1 to 1-3. Tune with `sim sweep`.
- [x] **Playable Prototype:** Godot front end in `game/` (socketing, apparatus, retry, speed, hover inspection, Grimoire).
- [x] **Act 1 vertical slice:** all ten schools, supports (Rapid, Overcharge, Amplify, Lingering, Split, Trigger), fifteen reactions, six enemy archetypes, lives, pixel-art world, HUD, Grimoire, Opus Magnum report, procedural audio.
- [x] **Fifty spells** ([towers.md](towers.md)): five per school with Mastery, Resonance and hybrids, the five anti-loop laws, a spell fan on the HUD and a crest for each.
- [ ] **Act 1 polish:** difficulty curve from sweep histograms, Copper Conduit charge storage, Wildfire gap-leaping, Wall-Slam, Prism Pillars.
- [ ] **Act 2:** Iron, Entropy, Force; Shatter, Detonate, Wall-Slam, Red-Hot Iron; Juggernaut counters beyond freezing.
