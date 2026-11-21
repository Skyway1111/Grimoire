# Game Structure — Project Grimoire

## Campaign: 10 Acts × 5 Levels (50 Levels)

Each Act is themed around one House of Magic and unlocks its 5 spells—one per level—so every map teaches a new geometry or reaction through play rather than tutorials.

### Per-Act Cadence
- **X-1 (Foundation):** Introduces the House's foundation spell on a map whose layout or natural tiles immediately trigger its core reaction.
- **X-2 to X-4 (Geometry & Setup):** Each level unlocks one of the House's specialized delivery/setup spells on a map shaped for it (e.g., walled rooms for `Spark`, long lanes for `Sluice Gate`, split roads for `Quarry Effigy`).
- **X-5 (Payoff & Boss):** Unlocks the House's payoff spell (`Tesla Capacitor`, `Backdraft Crucible`, `Absolute Zero`, `Anvil Bell`, etc.) and tests the full Act against a signature boss or wave mix.

### Act Order & Reaction Escalation

Ordered so players trigger real reactions on Level 1-1 and every new Act retroactively multiplies earlier Houses:

| Act | House | Key Reactions Unlocked | Map Landmark / Biome Hook | Enemy / Tactical Focus |
|---|---|---|---|---|
| **I** | **Storm** | `Conduct` | Natural Water Springs (`~`) on rain-soaked causeways | Swarmers (`Hollow`); chaining across natural puddles |
| **II** | **Tide** | Expanded `Conduct` | Dry stretches & straightaways (`Sluice Gate`) | Placing water anywhere; `Tideborn` enemy trails |
| **III** | **Flame** | `Boil` (`Steam`), `Flashfire` | Wide junctions & flammable corridors | `Wisp` (Flying) countered by `Steam` + `Storm`; `Warden` shields stripped by fast fire |
| **IV** | **Frost** | `Flash Freeze`, `Blizzard`, `Brittle`, `Melt`/`Thaw`/`Quench` | Frozen lakes & bends | Crowd stall vs. `Brittle` shatter; 3× `Ice` knockbacks with Tide |
| **V** | **Iron** | `Shatter`, `Red-Hot` | Forge chambers & chokes | `Juggernaut` (Armor + Heavy); Armor shred, `Ironclad` chains, `Shatter` payoffs |
| **VI** | **Blight** | `Detonate`, `Dilute` | Marsh basins & multi-turn bogs | High-Armor packs; volatile Mire vs. Flame timing |
| **VII** | **Force** | `Wall-Slam`, `Magnetize` | Open plazas (`Stone Wall` mazing) & long lanes | Heavy & Flying waves; shoving into walls and moving `Steam`/`Miasma` clouds |
| **VIII** | **Link** | `Mirror` | Split lanes & distant islands | Multi-lane waves; sharing reactions across separated paths |
| **IX** | **Time** | `Echo` | Fast rush lanes & boss gauntlets | Extending statuses (50% dilation), repeating reactions, compressing damage past Armor |
| **X** | **Astral** | `Refract`, `Scatter` | Reflective corridors & glass sanctums | Capstone: `Chromatic Prism` borrows Ice, Ember, Steam, and Iron from Acts I–IX |

---

## Enemy Design

New foes should act as **physics toys** (like `Tideborn`), breaking one default habit while handing clever builds new fuel—never plain HP sponges.

### Current Roster
- **Hollow:** Fast, low-HP swarmer (tests chain/AoE).
- **Juggernaut:** High flat Armor + Heavy (tests Armor shred, `Shatter`, `Overcharge`).
- **Wisp:** Flying—ignores ground tiles (tests `Steam`, grounding, overhead/air spells).
- **Warden:** Recharging 3 s `Ward` (tests fast strip before heavy payoff).
- **Tideborn:** Always `Soaked`, leaves `Wet` tiles behind (free fuel for `Storm`/`Frost`, spoils `Flame`/`Mire`).
- **Hollow King:** High Armor + `Ward` + Very Heavy boss.

### Candidate Archetypes for Later Acts
- **Ember-Walker:** Leaves `Ember` trails—boils `Wet` into `Steam` and triggers `Pitch`/`Mire` early.
- **Iron Colossus:** Permanently `Ironclad` + Armored + Heavy—free lightning conductor, Astral reflector, and 2× `Force` target.
- **Frost-Kin:** Freezes `Wet` tiles it crosses into `Ice`—breaks lightning puddles but enables free `Refract` and 3× `Sluice Gate` slides.
- **Brood / Splitter:** Splits into swarmers on death unless killed `Frozen` or in `Stasis` (or turned into `Spore Pod` / `Martyr's Knot` fuel).
- **Phalanx:** Blocks straight ground-line projectiles (`Kiln Lance`, `Spark`), pushing players toward lobbed, overhead, radial, or `Effigy` setups.
- **Haste-Drummer:** Speeds nearby foes unless isolated with `Force`, `Cryo-Tomb`, or `Rewind Pendulum`.

---

## Map Geometry & Landmarks

With 50 geometry-driven spells, map shape is the primary puzzle lever:
- **Open plazas / chambers:** Showcase `Stone Wall` mazing, `Spark` pinball corridors, and `Wall-Slam`.
- **Tight hairpins & bends:** Reward `Rime Nova`, `Brimstone Brazier`, `Backdraft Crucible`, `Tesla Capacitor`, `Corona Sweeper`.
- **Long straightaways:** Reward `Kiln Lance`, `Sluice Gate`, `Chain Harpoon`, `Orbital Sling`, `Eclipse Monolith`.
- **Split lanes & gaps:** Reward `Fate Tether`, `Quarry Effigy`, `Twin Waystone`, `Heliostat Mirror`.
- **Permanent environmental tiles:** Expand beyond Water Springs (`~`) with Act-specific baked tiles (permanent Ice sheets, Ember grates, Chasms) and one lighting/color palette per Act.

---

## Pre-Content Engineering Checklist

Small foundation items to land before authoring the 50-level campaign:
1. **HUD unlock gating:** Respect `lv.Schools`, `lv.Walls`, and per-spell unlocks in `Play.cs` (hide `Wall` on 1-tile corridor maps where it can't be placed; hide locked schools/spells so Act I starts uncluttered).
2. **Adjacent-road preview (`t.Spot`):** Highlight the road tile targeted by `Icicle Eaves`, `Guillotine Pendulum`, `Ooze Trench`, `Pitch Fuse`, `Spore Pod`, `Sundial Prism`, and `Quarry Effigy` when hovering or selecting them.
3. **Data-driven Acts & biomes:** Replace hardcoded `"Act I"` / `"The Drowned Vale"` in `Title.cs` and `Play.cs` with an Act list (10 Acts × 5 levels) and per-Act visual lighting/terrain palettes.
4. **Tower balance pass via `sim sweep`:**
   - Watch single-pad Hybrid compression (`Blight+Flame`, `Storm+Tide`) vs. 2-tower setups so Hybrids stay a tradeoff rather than a strict upgrade.
   - Audit thinner/niche spells (`Aether Trough`, `Gravity Anchor`, `Metronome Spire`) against real Act maps and buff, merge, or rework any that fail to earn pick share.
