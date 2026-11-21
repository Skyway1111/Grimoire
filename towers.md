# Tower Catalog & Anti-Loop Laws — Project Grimoire

> Authoritative design spec for expanding each of the 10 Magic Schools from 1 base spell to **5 distinct towers (50 total)**. Builds directly on [GDD.md](GDD.md) and [magic.md](magic.md).

---

## 1. Design Contract

- **No cross-school color swaps:** Every tower across all 50 spells has a unique delivery geometry or physical interaction. No two towers in the game are "red ball vs. blue ball."
- **No "X but bigger" filler:** Numeric scaling stays in Supports (`Rapid`, `Overcharge`, `Amplify`, `Lingering`, `Split`, `Trigger`). Every spell exists because a visible map geometry, enemy trait, or world-state chain makes it the right tool.
- **Shared world laws:** All 5 spells in a school apply that school's Essence and trigger the same Grimoire reactions—expanding build space combinatorially without forcing players to memorize new elemental tables.

### Pedestal Assembly (Multi-Spell Schools)

| Pedestal Slots | Name | Behavior |
|---|---|---|
| `Spell A + Empty` | **Pure Single** | 100% Purity, base cooldown, lean cost. |
| `Spell A + Spell A` | **Spell Mastery** | 100% Purity + unlocks Spell A's qualitative **Mastery** behavior. |
| `Spell A + Spell B` *(same school)* | **School Resonance** | 100% Purity, no hybrid cooldown penalty. Spell A's delivery carries Spell B's secondary geometry/effect at pure strength (e.g., `Ball Lightning` firing wall-bouncing `Sparks` as it glides). |
| `School A + School B` *(cross-school)* | **Hybrid Infusion** | Split Purity (75% potency, 125% cooldown). Uses Carrier A's delivery to apply A's Essence, then B's Essence in order (`A + B ≠ B + A`). |

### HUD & Rollout

- **Bottom bar stays at 10 Schools (`1–0`):** Selecting a school fans open its unlocked spells.
- **Crucible Draft Tiers:** `C` Common · `U` Uncommon · `R` Rare. Every tower must earn meaningful pick share in `sim.cli sweep` (`probe`) across 20,000 boards.

---

## 2. Five Physical Anti-Loop Laws

Infinite loops, recursive triggers, and permanent CC stalls are prevented **structurally through physical world laws**—never via hidden debuff fatigue, CC immunity timers, or arbitrary per-target cooldown bandaids.

1. **One-Way Causality (`Direct` vs. `Derived` Provenance)**
   - Every cast/event carries a provenance flag rendered visually: **Direct** (vivid elemental color — fired by a Pedestal's cooldown) vs. **Derived** (translucent/silvered — spawned by `Mirror`, `Echo`, `Sympathetic Chime`, `Sundial Prism`, or death triggers).
   - **Law:** *"A reflection cannot cast a second reflection."* Only `Direct` casts trigger relays, recordings, mirrors, echoes, or split-on-bounce effects.
   - Graph propagations (`Conduct`, `Mirror`, `Twin Waystone`, `Heliostat`, `Anvil Bell`) execute as single-pass waves stamped with a monotonic `stamp`—each node fires at most once per pulse.
   - **Optical Loop Exception (`Heliostat A ↔ B`):** Closing a mirror loop terminates recursion at the closing mirror and forms a **Resonant Cavity** that adds `+1 Illuminated` heat along the closed segments once per tick.

2. **Half-Speed Time, Never Zero-Speed Time**
   - `Dilated` slows time to **50%** (movement at half speed; status timers decrement every *other* tick—never paused to 0). Every status lasts cleanly 2× longer while remaining guaranteed to resolve, eliminating `Dilated + Frozen` infinite locks.

3. **Brittle Fracture (Physical Anti-Perma-Freeze)**
   - `Frozen` ice has physical structural integrity: **3 direct hits (or 1 heavy/Iron hit) shatter the ice early**, ending `Frozen` in a **+50% Brittle Crack** (or 300% `Shatter` for `Iron`).
   - Eliminates infinite freeze-lock without immunity bars while creating real tactical tension: freeze away from rapid-fire towers to stall, or hold a `Trigger` Iron shot so the *first* hit gets full `Shatter`.

4. **Single-Slot Anchors, Center-Bound Pulls & Braced Footing**
   - **Temporal Anchors (`Rewind Pendulum`):** Like `Bond`, each enemy has strictly **one Anchor slot**. A second Rewind tagging an anchored enemy **overwrites the anchor with the newer position**, making Rewind-spam self-defeating instead of an infinite juggle.
   - **Bounded Pulls, Braced Footing & Consuming Slides:** Grouping pulls (`Singularity Well`) drag strictly toward their center (never backward past it). Any backward knockback (`Wash`, `Gale Bellows`, `Orbital Sling`, backward `Chain Harpoon`) leaves the enemy **`Braced`** until it advances **2 tiles past** the point it was pushed from (monotonically guaranteeing progress—no infinite pushback loops even when stacking knockback with `Freeze` or `Rapid`). Sliding across `Ice` cracks that `Ice` tile back to `Wet`, and knockback scales with `Potency` (`Rapid` cannot double knockback/sec).

5. **Conservation of Fuel & Single-Pass Tick Order**
   - Heavy payoffs consume their setup state (`Backdraft` snuffs `Burning`/`Ember`, `Maelstrom` dries `Wet`, `Flash Freeze` converts `Wet` → dry `Ice`, `Absolute Zero` converts `Steam` → blizzard), enforcing an oscillating *Opus Magnum* cycle (`Setup → Transform → Consume → Re-Setup`).
   - Deterministic tick pipeline: `Spawn → Surfaces/Clouds → Enemies → Persistent Fields/Projectiles → Direct Casts → Derived Relays/Echoes → Death Triggers (Derived) & Cleanup`. Guaranteed `O(1)` passes per tick.

---

## 3. Ring I — The 5 Material Schools

### 1. Flame *(Pyromancy — Heat, Combustion, Spread, Fuel)*
*Essence: `Burning`, `Ember` ground · Reactions: `Boil`, `Detonate`, `Red-Hot`, `Melt`, `Thaw`*

| # | Tower | Unlock | Delivery Verb | Mechanic & Role | Mastery (`A + A`) | 3D Crest / Silhouette |
|---|---|---|---|---|---|---|
| 1 | **Dragon's Breath** | Act 1 · `C` | Sweeping cone | Close wide flame wash; lights packs, strips `Wards`, boils puddles into `Steam`. | **Wildfire:** Cone leaves persistent `Ember` ground and leaps 1-tile dry gaps. | Wide fan of seven S-licking flame tongues bursting from the white-hot throat of a charred iron maw-ring. |
| 2 | **Kiln Lance** | Act 1 · `U` | Piercing corridor jet | Narrow straight-line white-hot jet cutting through flat `Armor` and heating `Ironclad` lines `Red-Hot`. Demands straight `Stone Wall` lanes. | **White-Hot Core:** Penetrates `Stone Walls`, superheating them to ignite adjacent tiles into `Ember`. | White-hot spindle of flame piercing a slotted charred-iron vent ring between twin heat vanes. |
| 3 | **Brimstone Brazier** | Act 2 · `U` | Passive thermal aura | Zero direct hit damage (never trips `Wards`). Continuously refreshes and amplifies all `Burning`, `Ember`, and `Red-Hot` in radius. | **Furnace Heart:** `Burning` foes inside radius ignite `Ember` footprints wherever they walk. | Fire in a black iron hearth, ringed by live coals inside a wavy heat-shimmer ring set with faceted embers. |
| 4 | **Pitch Fuse** | Act 2 · `R` | Ignitable powder trail | Slowly paints a dry pitch line along nearby road tiles; when *any* flame or `Burning` foe touches one end, flash-fire races down the entire fuse instantaneously. | **Brimstone Trail:** Branches at road junctions and leaves persistent `Ember` after flashing. | S-wound rope of pitch beads, burnt black where it began, glowing hotter bead by bead to the blaze at its head. |
| 5 | **Backdraft Crucible** | Act 3 · `R` | Heat-consuming implosion *(Payoff)* | Snuffs out every `Burning` stack and `Ember` tile in range to unleash one colossal Armor-piercing detonation scaled by heat consumed. | **Supernova Draft:** Sucks `Burning` foes 1 tile inward on intake before detonating. | Six crescent tongues hooked inward in a pinwheel, white-hot where they are drawn into a black heart. |

---

### 2. Tide *(Hydromancy — Flow, Saturation, Elevation, Pressure)*
*Essence: `Wet` ground, `Soaked` bodies (setup-first) · Reactions: `Conduct`, `Flash Freeze`, `Boil`, `Dilute`*

| # | Tower | Unlock | Delivery Verb | Mechanic & Role | Mastery (`A + A`) | 3D Crest / Silhouette |
|---|---|---|---|---|---|---|
| 1 | **Tide Basin** | Act 1 · `C` | Lobbed arcing splash | The game's only lobbed orb; floods a cross of tiles (`Wet` + `Soaked`, 0 dmg). Surgical setup anywhere in range. | **Deluge:** Cross twice as long; washes foes 1 tile back (3 across `Ice`). | Crescent of water rearing into a breaking curl, foam claws over a bronze-bezelled pearl, droplets flung off its lip. |
| 2 | **Sluice Gate** | Act 1 · `U` | Directional lane surge | Fires a surging wave straight down a lane, washing foes back (3× across `Ice`) and **physically carrying existing `Wet`/`Mire` tiles downstream**. | **Undertow Surge:** Leaves a continuous wet channel and soaks `Flyers` overhead via sea-spray. | Bronze-bound arch, its raised black portcullis over a falling torrent that bursts into two outward-breaking waves. |
| 3 | **Monsoon Spire** | Act 2 · `U` | Overhead drifting raincloud | Conjures a hovering rain squall that **soaks `Flying` Wisps directly** and steadily converts `Ember` below into `Steam` clouds. | **Eye of the Squall:** Squall slowly tracks the densest cluster and leaves `Wet` beneath. | Crown of scrolling cloud on a studded bronze band, a squall of slanted rain spears driven out of it. |
| 4 | **Dew Bell** | Act 2 · `R` | Dry-floor atomizing mist | Rapid micro-mist keeping nearby bodies `Soaked` and stripping `Wards` **without wetting tiles** (never quenches `Ember` or dilutes `Mire`). | **Resonant Mist:** Humidity bridges adjacent `Copper Conduits` and `Iron Spikes` across 1 dry gap. | Great teardrop of water holding a pierced bell of light hung from two curling crests, ripple rings beneath. |
| 5 | **Maelstrom Siphon** | Act 3 · `R` | Puddle-draining cutter *(Payoff)* | Drinks nearby `Wet` tiles dry to fire a razor-thin, Armor-shearing hydraulic jet (creates puddle competition with Storm/Frost). | **Abyssal Jet:** Also drains `Steam` clouds in range to pierce straight down a full lane. | Whirlpool wound into a white-hot eye, foam claws on its outer lip, a razor jet fired back out through the whorls. |

---

### 3. Storm *(Tempest — Networks, Ricochet, Capacitance, Circuits)*
*Essence: `Charged`, conducts across `Wet`/`Steam`/`Iron`/`Conduits` · Reaction: `Conduct`*

| # | Tower | Unlock | Delivery Verb | Mechanic & Role | Mastery (`A + A`) | 3D Crest / Silhouette |
|---|---|---|---|---|---|---|
| 1 | **Lightning Bolt** | Act 1 · `C` | Instant hitscan flood | Strikes one target and floods every connected `Wet`/`Steam`/`Iron`/`Conduit` graph in a single stamped pass. | **Superconductor:** Arcs reach twice as far and leap one dry tile. | Copper-studded iron storm-eye split top to bottom by one great violet bolt. |
| 2 | **Spark** | Act 1 · `U` | Wall-ricocheting ground bolts | Rapidly fires erratic ground-skittering sparks that **bounce off `Stone Walls` and cliffs**. Weak in open fields; lethal in walled pinball chambers. | **Forking Pinball:** Each `Stone Wall` bounce splits the spark once (`Derived`, cannot re-split). | Iron diamond chamber; a spark ricochets wall to wall and bursts from its peak. |
| 3 | **Ball Lightning** | Act 2 · `U` | Slow terrain-piercing sphere | Glides slowly along a straight vector through enemies and walls alike, pulsing `Conduct` and stripping `Wards` every 0.25s. | **Ion Wake:** Leaves temporary `Charged` static on crossed tiles (2s) acting as `Copper Conduits`. | Copper-girdled plasma orb gliding out of a crackling wake. |
| 4 | **Static Cage** | Act 2 · `R` | Conductive tripwire fence | Stretches a live electric wire to the nearest `Copper Conduit`, `Iron Spike`, or sister `Static Cage`; zaps every enemy crossing the wire (traffic-scaled). | **Tri-Grid:** Links to two anchors simultaneously to form a live triangle that jolts foes inward. | Three copper insulator knobs strung into a live zigzag triangle. |
| 5 | **Tesla Capacitor** | Act 3 · `R` | Passive network charge bank *(Payoff)* | Never attacks alone; absorbs charge whenever connected `Conduits` or nearby foes become `Charged`, then unleashes a network-wide Armor-piercing Overload. | **Arc Dynamo:** Discharge also yanks `Ironclad` foes toward the nearest `Copper Conduit`. | Copper-wound coil banded dim to white-hot under a toroid throwing forked streamers. |

---

### 4. Frost *(Cryomancy — Crystallization, Phase-Change, Fragility)*
*Essence: `Chilled` → `Frozen`, `Ice` ground · Reactions: `Flash Freeze`, `Shatter`, `Refract`, `Quench`*

| # | Tower | Unlock | Delivery Verb | Mechanic & Role | Mastery (`A + A`) | 3D Crest / Silhouette |
|---|---|---|---|---|---|---|
| 1 | **Rime Nova** | Act 1 · `C` | 360° radial freeze pulse | Only radial nova in the game; excels in central bends surrounded by road tiles. | **Permafrost:** Leaves permanent `Ice` on `Wet` tiles and applies 2 `Chill` stacks per pulse. | Six-armed crystal snowflake, each arm cut lit and shaded round a white-hot spine, a frost seal at its hub. |
| 2 | **Glacier Shelf** | Act 1 · `U` | Creeping terrain growth | No projectiles; steadily freezes dry road tiles outward tile-by-tile from its base into slick `Ice Sheets` (enables `Refract` & 3× `Tide` slide without Tide). | **Rime Ridge:** Creeps onto adjacent `Wet` branches and periodically chills foes crossing its ice. | Frozen wave of faceted shards on a sheet of ice, each leaning further forward, the front ones toppling. |
| 3 | **Icicle Eaves** | Act 2 · `U` | Proximity overhead drop-trap | Forms hanging icicles above an adjacent tile that snap vertically downward when foes step beneath—skewering `Flyers` and triggering Brittle cracks on `Frozen` foes. | **Hoarfrost Curtain:** Fallen shards remain upright as reflective `Ice` prisms (`Refract`) until melted. | Pointed gothic arch of ice round a dark window with a frost-seal rose, a fringe of icicles hanging from its sill. |
| 4 | **Cryo-Tomb** | Act 2 · `R` | Living-obstacle encasement | Freezes one target solid into a temporary **walkable-blocking Ice monolith** (2s): allies pile up behind it, `Force` can `Wall-Slam` into it, `Astral` `Refracts` off it. | **Mirror Sarcophagus:** Breaking/thawing sprays radial `Chill` shards and turns its tile to `Ice`. | Tall hexagonal coffin of gem-cut ice, a dark figure frozen inside, two silver bands binding it. |
| 5 | **Absolute Zero** | Act 3 · `R` | Cloud phase-converter *(Payoff)* | Snaps every `Chilled` foe in range to `Frozen` AND turns every nearby `Steam` cloud into a **Blizzard** that flash-freezes Flyers and ices the road below. | **Whiteout:** Converts `Wet` ground beneath the blizzard into permanent `Ice` (+1 tile radius). | Six ice blades closing like an iris on a black hexagonal void, in a silver-studded iron ring. |

---

### 5. Iron *(Ferromancy — Mass, Forging, Penetration, Resonance)*
*Essence: `Sundered` (permanent armor strip), `Ironclad`, `Iron Spike` · Reactions: `Shatter`, `Red-Hot`, `Magnetize`, `Conduct`, `Refract`*

| # | Tower | Unlock | Delivery Verb | Mechanic & Role | Mastery (`A + A`) | 3D Crest / Silhouette |
|---|---|---|---|---|---|---|
| 1 | **Crucible Spike** | Act 1 · `C` | Upward ground impaler | Slow heavy tile strike; strips flat `Armor` permanently, embeds `Ironclad`, triggers 300% `Shatter`. | **Crucible:** Ignores flat `Armor` and leaves a standing conductive/reflective `Iron Spike`. | Crown of five honed steel lances thrust through a pointed riveted collar of black iron, white-hot where they break through. |
| 2 | **Caltrop Forge** | Act 2 · `C` | Road-hazard scatter | Blankets nearby road tiles in tiny iron caltrops (near-zero dmg) so whole waves walk away `Ironclad`—priming swarms for `Storm`, `Magnetize`, `Red-Hot`, `Refract`. | **Barbed Field:** Caltrops also slow foes slightly, strip 1 `Armor` on entry, and persist 2× longer. | Great four-point caltrop of honed steel, riveted at its heart, set across a toothed black gear. |
| 3 | **Chain Harpoon** | Act 2 · `U` | Line-skewer retracting pull | Fires a heavy tethered bolt straight down a corridor, impaling the first foe (including `Flyers`) and hauling them **to the tower's edge** while embedding `Ironclad`. | **Anchor Drag:** Skewers up to 2 foes in line and pins the primary target `Grounded` for 1s. | Barbed steel harpoon flung corner to corner through a hoop of heavy chain round a black heart. |
| 4 | **Guillotine Pendulum** | Act 2 · `R` | Single-tile cranking executioner *(Payoff)* | Suspends an enormous forged blade over *one single adjacent tile*; cranks up slowly, drops for colossal Armor-ignoring `Shatter` burst. | **Headsman's Weight:** Permanently cracks `Armor` on the tile and ripples a shockwave forward on `Shatter`. | Pointed gallows arch of riveted black iron, a steel crescent blade swinging from its peak. |
| 5 | **Anvil Bell** | Act 3 · `R` | Embedded-metal resonator *(Payoff)* | Rings a heavy gong causing every `Ironclad` foe and standing `Iron Spike` in range to **violently vibrate**, blasting neighbors with shrapnel and shattering adjacent `Frozen` foes. | **Harmonic Fracture:** Standing `Iron Spikes` hit by the gong echo the ring 1 tile further (single-pass `stamp`). | Fluted mirror-steel bell hung under a black anvil, its note rolling off both sides in white arcs. |

---

## 4. Ring II — The 5 Esoteric Laws

### 6. Blight *(Entropy — Seepage, Biology, Corrosion, Rot)*
*Essence: `Mire` ground, `Blighted` (armor-ignoring DoT + corrosion) · Reactions: `Detonate`, `Dilute`*

| # | Tower | Unlock | Delivery Verb | Mechanic & Role | Mastery (`A + A`) | 3D Crest / Silhouette |
|---|---|---|---|---|---|---|
| 1 | **Ooze Trench** | Act 1 · `C` | Flow-crawling seepage | Pours thick `Mire` onto the nearest road tile and **creeps downhill along enemy flow** tile-by-tile—viscous and directional, completely distinct from Tide's thrown splash. | **Ruin Mire:** Its `Mire` never dries naturally, creeps 2 tiles further, and strips 1 permanent `Armor`. | Thorned bough of glowing rot arching like a crook, weeping ooze strands that bead into drops and fall. |
| 2 | **Plague Censer** | Act 2 · `C` | Drifting airborne miasma | Emits a toxic fog cloud (movable by `Force`) that corrodes `Flyers` and turns into a **fuel-air `Detonate` bomb** when touched by `Flame`. | **Spore Front:** Swells wider over `Wet` tiles and drips `Mire` droplets below as it drifts. | Pierced bone orb on a thorned bone stem, hung before a billowing plague cloud that rains drops. |
| 3 | **Spore Pod** | Act 2 · `U` | Death-fed growing bulb | Plants a fleshy bulb beside the road that swells each time a foe dies nearby; at full bloom, bursts outward in a 5-tile corrosive `Mire` shower (`Derived`). | **Mycelial Chain:** Burst coats `Flyers` overhead and immediately regrows at 30% fullness. | Glowing onion bulb of seamed gores crowned in bone thorns, flinging an arc of spores over bone roots. |
| 4 | **Vitriol Vat** | Act 2 · `R` | Single-target acid drip | Slowly drips concentrated acid onto the **highest-Armor** foe in range, permanently stripping huge flat `Armor` **without painting flammable `Mire`** (safe beside Flame). | **Fuming Acid:** Against 0-Armor targets, drips deal bonus corrosion damage that melts `Wards`. | Dark-glass retort brimming with acid in a thorned bone grip, leaning its neck to let fall one burning drop. |
| 5 | **Putrefaction Needle** | Act 3 · `R` | Biological decay accelerator *(Payoff)* | Fires a thin spine that **triples DoT tick speed** (`Blighted` + `Burning`) on a target—compressing attrition into rapid burst—and strips `Wards`. | **Septic Cascade:** If an accelerated foe dies `Blighted`, its remaining `Blighted` jumps once (`Derived`) to a neighbor. | Green needle with an open eye driven down through a bone ribcage, rot glowing inside. |

---

### 7. Force *(Gravitation — Vectors, Momentum, Mass, Collisions)*
*Essence: `Displaced`, `Grounded` (slams Flyers), density `Impact` & `Wall-Slam` · Reaction: `Magnetize`*

| # | Tower | Unlock | Delivery Verb | Mechanic & Role | Mastery (`A + A`) | 3D Crest / Silhouette |
|---|---|---|---|---|---|---|
| 1 | **Singularity Well** | Act 1 · `C` | Centripetal implosion | Pulls foes inward toward well center (never past center), grounds `Flyers`, density-scales collapse `Impact`. | **Event Horizon:** Well is 1 tile wider and crushes twice as hard on collapse. | Black void with magenta arms winding into a white-hot horizon, twin crossing halos and four arrowheads driving in. |
| 2 | **Gale Bellows** | Act 2 · `C` | Directional kinetic gust | Shoves foes sideways/back into `Stone Walls` (**Wall-Slam** + `Shatter`) and **blows `Steam`/`Miasma` clouds** downrange. | **Shear Squall:** Pushes foes twice as far across `Ice` and shoves two cloud layers cleanly down-lane. | Void vent with three obsidian vanes firing widening pressure crescents downrange between two flaring arrows. |
| 3 | **Gravity Anchor** | Act 2 · `U` | Sustained high-G pad | Permanent heavy-gravity zone pinning `Flyers` `Grounded` and **multiplying vertical/impact hits** (`Icicle Eaves`, `Guillotine`, `Crucible Spike`, `Tide Basin`) inside it. | **Crushing Well:** `Heavy` foes inside lose half their Mass against pulls and pushes. | Void-eyed anchor, its shank bearing white-hot chevrons down through two rune rings to barbed flukes. |
| 4 | **Orbital Sling** | Act 2 · `R` | Enemy-as-projectile catapult | Snatches the lightest (or `Ironclad`) foe and **bowls them backward through their own wave**, damaging every enemy hit and shattering `Frozen` targets on collision. | **Ricochet Throw:** Hurled foes bounce off `Stone Walls` back into the lane for a second `Wall-Slam`. | Three sickle arms spun out from an amethyst hub, orbit lines trailing, one flinging a white-hot foe off its tip. |
| 5 | **Aether Trough** | Act 3 · `R` | Cloud & gas vacuum rail | Ignores enemies; **siphons scattered `Steam` and `Miasma` clouds** along a directed channel into one hyper-dense reaction tile. | **Compressed Vortex:** Merges overlapping `Steam` + `Miasma` into dense **Scalding Miasma** (soaks + corrodes Flyers). | V channel whose rims curl into cloud scrolls, mist drawn down it in tightening rings into a white-hot knot. |

---

### 8. Link *(Sympathy — Topology, Proxies, Shared Fate, Logic Wiring)*
*Essence: `Bound` (0 dmg) · Reaction: `Mirror` (replicates hits, essences & reactions across bound targets)*

| # | Tower | Unlock | Delivery Verb | Mechanic & Role | Mastery (`A + A`) | 3D Crest / Silhouette |
|---|---|---|---|---|---|---|
| 1 | **Fate Tether** | Act 1 · `C` | Multi-body chain bond | Ties 3–5 nearby foes together so any `Direct` spell touching one `Mirrors` across all of them (single-pass `stamp`). | **Web of Fate:** Binds 5 foes at once for twice as long. | Crimson-cord cinquefoil knot woven over and under five glowing petals; threads of light run out to five bound beads. |
| 2 | **Quarry Effigy** | Act 2 · `U` | Targetable voodoo proxy | Conjures a stationary stone doll beside the tower bound to the toughest foe in range; **your short-range cones, blades, and beams shoot the stationary doll** to strike a distant, fast, or Flying boss. | **Twin Idol:** Summons a second linked effigy on the opposite side, letting two kill-boxes strike the boss. | Faceless poppet knotted from crimson cord, a heart of light on its breast, pierced by bronze pins. |
| 3 | **Twin Waystone** | Act 2 · `R` | Cross-map surface portal | Links two Waystones (or a target tile): **ground states (`Wet`, `Ice`, `Ember`, `Mire`) painted on Tile A simultaneously appear on distant Tile B** (`Derived`). | **Cloud Conduit:** Mirrors airborne clouds (`Steam`, `Miasma`) between paired tiles as well. | Two crimson cord loops linked on a slant, each binding a mirrored lozenge of light, a spark where they cross. |
| 4 | **Sympathetic Chime** | Act 3 · `U` | Pedestal-to-Pedestal logic relay | Wires two friendly Pedestals; whenever Pedestal A triggers a reaction via a `Direct` cast, Pedestal B fires a free `Derived` cast. | **Harmonic Triad:** Links 1 trigger Pedestal to 2 receiving Pedestals simultaneously. | Glowing tuning-fork lyre strung with threads of light from a crimson yoke lashed across its horned tips. |
| 5 | **Martyr's Knot** | Act 3 · `R` | Swarmer-to-Boss overkill link *(Payoff)* | Binds the weakest foe in range to the highest-HP foe; when the weak foe dies, **100% of overkill damage** snaps down the chain into the boss (`Derived`, ignores `Armor`). | **Blood Tithe:** Copies `Sundered` armor shred from the killing blow straight onto the bound boss. | Crimson hangman's noose taking a glowing balance by the beam, blood in both pans, a trefoil knot slung beneath. |

---

### 9. Time *(Chronomancy — Rate, Recording, Deferral, Compression)*
*Essence: `Dilated` (50% speed + 50% slower status decay), `Echoed` (repeats next reaction) · Reaction: `Echo`*

| # | Tower | Unlock | Delivery Verb | Mechanic & Role | Mastery (`A + A`) | 3D Crest / Silhouette |
|---|---|---|---|---|---|---|
| 1 | **Hourglass Sigil** | Act 1 · `C` | Delayed ground clockface | Telegraphed burst applying `Dilated` (50% time flow) and `Echoed` (repeats next `Direct` reaction). | **Temporal Loop:** Grants 2 `Echo` charges and dilates twice as long. | Black-glass hourglass of burning amber sand between smoked-brass caps, in a laurel rising from a clockwork wheel. |
| 2 | **Rewind Pendulum** | Act 2 · `U` | Single-slot temporal tether | Drops a visible anchor when a foe enters and snaps them back 2s later. **1 Anchor slot per body** (a second Rewind overwrites with the *newer* spot—immune to spam exploits). | **Split Second:** Pulls any `Steam`/`Miasma` cloud dragged by the foe back to the anchor too. | Smoked-brass pendulum swung out over a graduated amber crescent, under a counter-clockwise arrow round its pivot. |
| 3 | **Metronome Spire** | Act 2 · `U` | Board-targeting clockwork aura | Never targets enemies; speeds up cast cooldowns of adjacent Pedestals and halves decay rates on adjacent ground states (`Wet`/`Ice`/`Ember`/`Mire`). | **Chrono Harmony:** Further accelerates cooldown recovery of `Trigger`-supported towers in range. | Tall triangle framed in a graduated amber band, its needle swung out past the spire, on a meshed gear train. |
| 4 | **Stasis Dial** | Act 3 · `R` | Damage-compression ring *(Payoff)* | Locks one foe in golden stasis for 2s; **all small hits & reactions during stasis sum into ONE combined megahit** on release—punching straight through flat `Armor`. | **Singularity Fuse:** Reactions stored inside stasis also trigger a free `Derived` `Echo` on release. | Toothed brass wheel round a graduated amber dial, a white spark held still at the pivot of its stopped hands. |
| 5 | **Sundial Prism** | Act 3 · `R` | Tile spell-tape loop | Records the **last `Direct` spell cast** that struck its target tile and replays a ghostly `Derived` echo of that cast every 3 seconds. | **Dual Reel:** Replays the recorded cast onto both the target tile and the next downstream tile. | Black half-dial in a graduated amber rim, a faceted gnomon whose shadow is replayed in light three times, fading. |

---

### 10. Astral *(Light — Optics, Reflection, Sweep, Spectrum)*
*Essence: `Illuminated` (ramps potency up to 3×) · Reactions: `Refract` (off Ice/Iron/Prisms), `Scatter` (in Steam)*

| # | Tower | Unlock | Delivery Verb | Mechanic & Role | Mastery (`A + A`) | 3D Crest / Silhouette |
|---|---|---|---|---|---|---|
| 1 | **Solar Lens** | Act 1 · `C` | Continuous ramping laser | Single-target beam ramping `Illuminated` up to 3×; bounces via `Refract` (`Ice`/`Iron`) and sprays via `Scatter` (`Steam`). | **Solar Lance:** Pierces every foe along the beam while keeping `Refract` and `Scatter`. | Eight-rayed gilded sun encircling an obsidian eclipse core. |
| 2 | **Corona Sweeper** | Act 2 · `C` | Rotating lighthouse ray | Continuously sweeps a golden light-bar around the tower at fixed RPM, tagging whole swarms with `Illuminated` and flashing every `Steam`/`Ice` tile it crosses. | **Twin Arms:** Sweeps two opposing beams (180° apart), doubling sweep cadence and flash rate. | Crowned eclipse lantern throwing one great swallowtail beam to the side, after-rays fanned beneath it. |
| 3 | **Heliostat Mirror** | Act 2 · `U` | Optical beam splitter & relay | Weak alone; catches any incoming `Astral` beam, keeps its `Illuminated` ramp, **splits it in two**, and redirects it around corners (closed loops form *Resonant Cavities*). | **Tri-Prism:** Splits incoming beams into three branches without resetting `Illuminated`. | Black-glass octagon in a burning frame on steel gimbal pins; one ray strikes it and leaves as two. |
| 4 | **Eclipse Monolith** | Act 3 · `R` | Player-aimed fixed railgun | Charges from nearby spell light, then fires a **map-wide piercing starlight lance down a manually rotated fixed angle** (pairs with `Stone Wall` corridors). | **Totality:** Passing through `Ice` or `Iron Spikes` along its axis fires lateral `Refract` flashes. | Dark-marble obelisk outlined in gold, split by a blazing slit that runs up through an eclipse at its brow. |
| 5 | **Chromatic Prism** | Act 3 · `R` | Essence-borrowing spectrum fan *(Payoff)* | Splits into a 3-ray fan on hitting `Ice`, `Ironclad`, `Ember`, or `Steam`—and **inherits that state's element** (`Ice` → Chill, `Ember` → Burn, `Steam` → Soak) down all 3 rays. | **Full Spectrum:** Refracted rays carry both the borrowed terrain essence and full `Illuminated` ramp. | Faceted gold pyramid struck by an angled white ray, spreading wings of ember and ice light. |
