namespace Grimoire;

public enum School { Flame, Tide, Storm, Frost, Iron, Blight, Force, Link, Time, Astral }
/// Five per school, in school order: (int)spell / 5 is its school. The first of each is the school's foundation.
public enum Spell
{
    DragonsBreath, KilnLance, BrimstoneBrazier, PitchFuse, BackdraftCrucible,
    TideBasin, SluiceGate, MonsoonSpire, DewBell, MaelstromSiphon,
    LightningBolt, Spark, BallLightning, StaticCage, TeslaCapacitor,
    RimeNova, GlacierShelf, IcicleEaves, CryoTomb, AbsoluteZero,
    CrucibleSpike, CaltropForge, ChainHarpoon, GuillotinePendulum, AnvilBell,
    OozeTrench, PlagueCenser, SporePod, VitriolVat, PutrefactionNeedle,
    SingularityWell, GaleBellows, GravityAnchor, OrbitalSling, AetherTrough,
    FateTether, QuarryEffigy, TwinWaystone, SympatheticChime, MartyrsKnot,
    HourglassSigil, RewindPendulum, MetronomeSpire, StasisDial, SundialPrism,
    SolarLens, CoronaSweeper, HeliostatMirror, EclipseMonolith, ChromaticPrism,
}
public enum Support { Rapid, Overcharge, Amplify, Lingering, Split, Trigger }
public enum Reaction { Conduct, Boil, FlashFreeze, Melt, Thaw, Quench, Shatter, RedHot, Detonate, Dilute, Magnetize, Refract, Scatter, Mirror, Echo, Flashfire, Blizzard, Brittle, WallSlam }
public enum Kind { Law, School, Spell, State, Support, Foe, Rule }

public sealed record SchoolDef(string Name, string Art, string Summary, string Essence, string Lore);
/// Aimed: casts at chosen foes, so Split can add two more. Radial: its reach is its area, so Amplify widens it. Passive: works with no foe in range.
public sealed record SpellDef(string Name, int Range, int Cooldown, int Damage, int Cost, bool Aimed, bool Radial, bool Passive,
    string Verb, string Text, string Mastery, string MasteryText, string Rider);
public sealed record SupportDef(string Name, int Cost, string Text);
/// B is null when the second half of the recipe is anything at all.
public sealed record ReactionDef(string Name, School A, School? B, string Recipe, string Text);
public sealed record EnemyDef(string Key, string Name, int Hp, int Speed, int Armor, int Mass, int Lives, bool Flying, bool Ward, bool Tidebearer, string Rule);
/// One glossary entry: Sub is its one-line caption. Index is its place in the array its Kind comes from; Tint is the school it belongs to.
public sealed record Term(Kind Kind, string Name, string Sub, string Text, int Index = 0, School? Tint = null);

/// Every tuning number and every line of game text. Distances in milli-tiles, durations in ticks, speeds in milli-tiles per tick.
/// A capitalised game word in any text is a glossary Term: the front end links it wherever it appears.
public static class Content
{
    public const int Tps = 20, Tile = 1000;

    public const int PedestalCost = 40, WallCost = 10, Lives = 20;
    public const int HybridPotency = 75, HybridCooldownPct = 125;
    public const int WetTicks = 160, CondenseTicks = 60, IceTicks = 160, EmberTicks = 100, SteamTicks = 60, SoakTicks = 60;
    public const int BurnTicks = 60, BurnEvery = 10, BurnDamage = 3, BurnSpread = 700, BurnCap = 8;
    public const int ChargedTicks = 30, ArcReach = 1000;
    public const int ChillTicks = 60, ChillSlowPct = 20, ChillToFreeze = 3, FreezeTicks = 30, BrittleHits = 3, BrittlePct = 150;
    public const int SteamSlowPct = 30, LobTicks = 10, ConeCosSqPct = 60, LineWidth = 350;
    public const int SunderPerHit = 2, IroncladTicks = 120, ShatterPct = 300, ShrapnelReach = 1200;
    public const int MireTicks = 200, MireSlowPct = 35, BlightTicks = 80, BlightEvery = 10, BlightCorrode = 2, DetonateDamage = 18, DetonateReach = 1300;
    public const int WellPull = 100, WellRadius = 1500, WellLifePct = 60, ImpactPer = 4, ImpactMax = 5, ImpactReach = 800, GroundTicks = 60, Fling = 600, BraceStride = 2 * Tile;
    public const int BondTicks = 100, BondReach = 2000, BondLinks = 3;
    public const int SigilTicks = 16, SigilRadius = 1500, DilateTicks = 60, DilateSlowPct = 50, EchoTicks = 30;
    public const int LumMax = 16, LumTicks = 30, LumRampPct = 200, RefractReach = 2500, ScatterReach = 1500, LanceWidth = 450;
    public const int WardTicks = 60, TriggerReach = 2500, TriggerCdPct = 60, AmplifyCdPct = 125, SpikeTicks = 240;
    // The fifty spells' own numbers.
    public const int FlashDamage = 10, BackdraftPerHeat = 2, SluiceReach = 2, SquallRadius = 1500, SquallTicks = 80, SquallEvery = 20, SiphonPerTile = 3, SiphonMax = 8;
    public const int SparkSpeed = 160, SparkTicks = 28, SparkReach = 300, BallSpeed = 50, BallTicks = 90, BallEvery = 5, BallReach = 700, StaticTicks = 40, TeslaMin = 6, TeslaPerCharge = 4;
    public const int Icicles = 3, IcicleWait = 12, VerticalPct = 150, TombTicks = 40, TombGap = 700, CaltropTicks = 120, CaltropSlowPct = 15, PinTicks = 20, BellReach = 1000;
    public const int OozeCreep = 3, MiasmaTicks = 100, PodBloom = 4, PodReach = 2, VitriolSunder = 3, FumingDamage = 8, RotTicks = 60, RotRate = 3;
    public const int GaleShove = 2000, SlamDamage = 10, SlingThrow = 3000, SlingHit = 16, EffigyTicks = 100, AnchorTicks = 40, StasisTicks = 40, HasteEvery = 3;
    public const int SweepStep = 60, RelaySplit = 2, LightPerCast = 5, FanRays = 3;
    public const int MaxTicks = Tps * 60 * 10;

    /// Each act's land, in campaign order.
    public static readonly string[] Acts = ["The Drowned Vale"];
    public static string Roman(int n) => n <= 0 ? "" : Numerals.First(d => d.V <= n) is var d ? d.S + Roman(n - d.V) : "";
    static readonly (int V, string S)[] Numerals = [(10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")];

    public static string Sec(int ticks) => $"{ticks / (double)Tps:0.#} s";
    public static string Tiles(int milli) => $"{milli / (double)Tile:0.#}";

    public static readonly SchoolDef[] Schools =
    [
        new("Flame", "Pyromancy", "Applies Burning; boils Wet, melts Ice",
            $"Applies Burning ({BurnDamage} damage every {Sec(BurnEvery)} for {Sec(BurnTicks)}, spreading to dry foes within {Tiles(BurnSpread)} tiles); Ember ground ignites foes crossing it",
            "Born in siege kilns; fire remembers everything it consumes."),
        new("Tide", "Hydromancy", "Wets hit tiles & leaves foes Soaked",
            $"Coats hit tiles Wet for {Sec(WetTicks)} and leaves foes Soaked for {Sec(SoakTicks)}. Deals no direct damage",
            "Tide-callers never strike a foe; they drown the ground beneath them."),
        new("Storm", "Tempest", "Applies Charged & chains through water/iron",
            $"Applies Charged and chains through Wet ground, Steam, and iron, arcing between Soaked and Ironclad foes within {Tiles(ArcReach)} tile",
            "Stolen by lightning-catchers who nailed copper into mountain peaks."),
        new("Frost", "Cryomancy", "Applies Chilled; freezes Soaked foes & Wet tiles",
            $"Applies Chilled (-{ChillSlowPct}% speed per stack; {ChillToFreeze} stacks turn Frozen for {Sec(FreezeTicks)}). Freezes Soaked foes immediately and turns Wet ground to Ice",
            "The art of stopping motion until stone itself shatters like glass."),
        new("Iron", "Ferromancy", $"Strips {SunderPerHit} Armor permanently & embeds Ironclad",
            $"Applies Sundered (permanently strips {SunderPerHit} Armor) and embeds Ironclad for {Sec(IroncladTicks)}",
            "Forge-wrights who realized metal obeys lightning, heat, and gravity alike."),
        new("Blight", "Entropy", $"Coats Mire (-{MireSlowPct}% speed) & Blighted (-{BlightCorrode} Armor)",
            $"Coats hit tiles in Mire for {Sec(MireTicks)} (-{MireSlowPct}% speed) and leaves foes Blighted for {Sec(BlightTicks)} (damage over time, -{BlightCorrode} Armor). Explodes with fire",
            "Alchemists who bottled the slow rot of fallen empires."),
        new("Force", "Gravitation", $"Pulls foes in, Grounds Flyers (+{ImpactPer}/nearby)",
            $"Pulls foes toward the impact, leaves Flying foes Grounded, and deals +{ImpactPer} bonus damage per nearby foe (up to {ImpactMax})",
            "Stargazers who learned weight is just a suggestion."),
        new("Link", "Sympathy", "Binds hit foes to share future casts",
            $"Applies Bound for {Sec(BondTicks)}: Direct spells hitting one Bound foe hit every foe linked to it. Deals no direct damage",
            "Two stones cut from one quarry still bleed when the other is struck."),
        new("Time", "Chronomancy", "Slows 50% (Dilated) & echoes next Reaction",
            $"Applies Dilated (half speed, statuses last twice as long) and Echoed (repeats the next Reaction after {Sec(EchoTicks)}). Deals no direct damage",
            "Clockmakers who pinned seconds to the floor like insects."),
        new("Astral", "Astral Light", "Stacks Illuminated (ramps up to 3×)",
            $"Stacks Illuminated: consecutive beam hits on the same foe ramp up to triple damage at {LumMax} stacks",
            "Prism-monks who bent starlight down narrow stone corridors."),
    ];

    // Name, range, cooldown, damage, cost, aimed, radial, passive; role, what it does, Mastery name and text, what it adds as a same-school infusion.
    public static readonly SpellDef[] Spells =
    [
        // Flame
        new("Dragon's Breath", 2000, 14, 5, 30, false, true, false, "Flame cone",
            "Sweeps a close cone of fire: ignites packs, strips Wards, and boils Wet ground into Steam.",
            "Wildfire", $"Leaves Ember ground for {Sec(EmberTicks)}", "Ignites dry hit tiles into Ember"),
        new("Kiln Lance", 4500, 24, 9, 35, true, false, false, "Piercing line",
            "Fires a straight jet that pierces all foes, ignores Armor, and overheats Ironclad foes for double burn. Stops at walls or bends.",
            "White-Hot Core", "Pierces walls and bends; crossing a Stone Wall sets adjacent dry tiles to Ember", "Overheats Ironclad foes (2× burn) and deals +4 Armor-piercing damage"),
        new("Brimstone Brazier", 2500, 10, 0, 35, false, true, false, "Burn aura",
            $"Passive aura that never triggers Wards. Refreshes Burning on foes in range, adds +1 burn damage each pulse (up to {BurnCap}), and keeps Ember lit.",
            "Furnace Heart", "Burning foes in range leave Ember footprints wherever they walk", "Adds +1 Burning damage to hit foes"),
        new("Pitch Fuse", 3000, 16, 0, 35, false, false, true, "Flammable trail",
            "Paints Pitch along the road one tile at a time. When fire or a Burning foe touches it, flames race down the entire trail at once.",
            "Brimstone Trail", "Branches at road junctions and leaves Ember behind after burning", "Coats dry hit tiles in Pitch"),
        new("Backdraft Crucible", 3000, 50, 10, 45, false, true, false, "Burn detonator",
            $"Extinguishes all Burning foes and Ember tiles in range, blasting through Armor for +{BackdraftPerHeat} damage per point of burn consumed. Waits for heat.",
            "Supernova Draft", "Pulls Burning foes 1 tile inward before blasting", "Consumes Burning on hit foes for an Armor-piercing burst"),
        // Tide
        new("Tide Basin", 4000, 30, 0, 20, true, false, false, "Water splash",
            "Lobs a water orb that floods a cross of tiles Wet and leaves foes Soaked.",
            "Deluge", "Doubles the cross length and pushes foes 1 tile back (3 across Ice)", "Floods hit tiles Wet"),
        new("Sluice Gate", 3500, 50, 0, 30, true, false, false, "Knockback wave",
            $"Surges down {2 * SluiceReach + 1} road tiles: pushes foes on Wet ground or Ice 1 tile back (3 across Ice) and carries Wet and Mire 1 tile downstream.",
            "Undertow Surge", "Leaves the lane Wet behind it and soaks Flying foes", "Pushes hit foes on Wet ground or Ice 1 tile back"),
        new("Monsoon Spire", 4000, 80, 0, 30, true, false, false, "Rain cloud",
            $"Summons a rain cloud ({Tiles(SquallRadius)}-tile radius, {Sec(SquallTicks)}) that soaks foes beneath—including Flying—and turns Ember into Steam.",
            "Eye of the Squall", "Drifts toward the thickest crowd and wets the road beneath", "Soaks Flying foes it hits"),
        new("Dew Bell", 2500, 8, 0, 25, false, true, false, "Soaking mist",
            "Pulses a fine mist that keeps nearby foes Soaked and strips Wards without wetting the ground (leaves Ember and Mire intact).",
            "Resonant Mist", "Humid air bridges lightning 1 tile across dry ground beside Wet tiles and Iron Spikes", "Strips Wards on hit"),
        new("Maelstrom Siphon", 4000, 40, 4, 40, true, false, false, "Water jet",
            $"Drains all Wet tiles in range, then fires an Armor-piercing jet: +{SiphonPerTile} damage per tile drained (up to {SiphonMax}). Waits until water is available.",
            "Abyssal Jet", "Also drains Steam clouds and triples the jet's reach", "Drains hit Wet tiles for bonus Armor-piercing damage"),
        // Storm
        new("Lightning Bolt", 4500, 18, 12, 35, true, false, false, "Chain bolt",
            $"Strikes one foe and chains through connected Wet ground, Steam, and iron, arcing between Soaked and Ironclad foes within {Tiles(ArcReach)} tile.",
            "Superconductor", "Arcs reach twice as far and leap across 1 dry tile", "Arcs to 1 additional nearby foe"),
        new("Spark", 3500, 10, 5, 35, true, false, false, "Bouncing spark",
            "Fires fast ground sparks that bounce off walls and road edges, hitting again after every bounce. Chains through ground tiles only.",
            "Forking Pinball", "Each wall bounce splits the spark in two", "Spawns a bouncing spark from each hit foe"),
        new("Ball Lightning", 4000, 60, 6, 40, true, false, false, "Moving orb",
            $"Launches a slow orb through foes and walls alike, stripping Wards and pulsing ground lightning every {Sec(BallEvery)}.",
            "Ion Wake", $"Electrifies crossed tiles for {Sec(StaticTicks)} so they conduct lightning", "Strips Wards on hit"),
        new("Static Cage", 4000, 10, 14, 35, false, false, true, "Shock tripwire",
            "Strings a live wire to the nearest Iron Spike or tower in range, zapping every foe that crosses it.",
            "Tri-Grid", "Connects to two anchors at once; the triangle between them pulls foes inward", "Electrifies hit tiles so they conduct lightning"),
        new("Tesla Capacitor", 4000, 20, 6, 40, false, true, true, "Charge burst",
            $"Never attacks alone. Banks a charge whenever another tower leaves a nearby foe Charged; at {TeslaMin}+ charges, blasts every Charged or conductive foe and tile in range through Armor ({TeslaPerCharge} dmg/charge).",
            "Arc Dynamo", "Discharge also pulls Ironclad foes toward the capacitor or nearest Iron Spike", "Deals double damage (ignoring Armor) to Charged foes"),
        // Frost
        new("Rime Nova", 2000, 32, 3, 30, false, true, false, "Frost nova",
            "Pulses a ring of frost all around the tower, applying Chilled to foes and freezing Wet ground into Ice.",
            "Permafrost", "Its Ice never melts, and each pulse applies 2 stacks of Chilled", "Applies an extra stack of Chilled"),
        new("Glacier Shelf", 3000, 12, 0, 25, false, false, true, "Ice spreader",
            "Freezes dry road tiles outward from its base into Ice, enabling beam bounces and 3× longer Tide knockbacks.",
            "Rime Ridge", "Spreads across Wet ground too and periodically chills foes on its Ice", "Freezes dry hit tiles into Ice"),
        new("Icicle Eaves", 1500, 30, 14, 35, false, false, true, "Icicle trap",
            $"Grows up to {Icicles} icicles over the adjacent road tile; each drops on passing foes, including Flying.",
            "Hoarfrost Curtain", "Fallen shards remain as Prisms that bounce Astral beams", "Drops a bonus frost shard on hit foes (hits Flying)"),
        new("Cryo-Tomb", 3500, 70, 4, 35, true, false, false, "Ice blocker",
            $"Freezes the lead foe into an ice block for {Sec(TombTicks)} that foes behind cannot walk past.",
            "Mirror Sarcophagus", "When the block breaks, chills nearby foes and turns its tile to Ice", "Briefly entombs the first hit foe, blocking foes behind it"),
        new("Absolute Zero", 3500, 70, 6, 45, false, true, false, "Mass freeze",
            "Instantly freezes every Chilled or Soaked foe in range, and turns Steam clouds into freezing blasts that freeze Flying foes and ice the road below.",
            "Whiteout", "Freezes Wet ground under the blast permanently, 1 tile wider", "Instantly freezes Chilled foes it hits"),
        // Iron
        new("Crucible Spike", 3500, 44, 26, 40, true, false, false, "Heavy spike",
            $"Slow, heavy strike up through the target tile: hits all foes on it, permanently strips {SunderPerHit} Armor, and embeds Ironclad.",
            "Crucible", $"Ignores Armor and leaves a standing Iron Spike for {Sec(SpikeTicks)}", "Leaves a temporary Iron Spike where it lands"),
        new("Caltrop Forge", 2500, 20, 1, 35, false, false, true, "Road caltrops",
            $"Scatters Caltrops across nearby road tiles for {Sec(CaltropTicks)}, turning whole waves Ironclad to prime them for lightning, fire, and pull effects.",
            "Barbed Field", $"Caltrops slow by {CaltropSlowPct}%, permanently strip 1 Armor on entry, and last twice as long", "Scatters Caltrops on hit tiles"),
        new("Chain Harpoon", 4000, 50, 10, 35, true, false, false, "Pull harpoon",
            "Impales a foe (including Flying), embeds Ironclad, and hauls it back along the road to the tower's side.",
            "Anchor Drag", $"Pierces a second foe in line and pins the first in place for {Sec(PinTicks)}", "Pulls hit foes 1 tile back toward the tower"),
        new("Guillotine Pendulum", 1500, 90, 60, 45, false, false, true, "Heavy blade trap",
            "Hangs a great blade over the adjacent road tile. Slowly cranks up, then drops for massive Armor-piercing damage that shatters Frozen foes.",
            "Headsman's Weight", "Strips all Armor from hit foes, and shatters ripple further down the road", "Shatters Frozen foes it hits"),
        new("Anvil Bell", 3000, 50, 8, 40, false, true, false, "Shrapnel pulse",
            $"Rings every Ironclad foe and Iron Spike in range: each blasts foes within {Tiles(BellReach)} tile with shrapnel and shatters Frozen foes. Waits for iron in range.",
            "Harmonic Fracture", "Iron Spikes blast 1 tile farther", "Ironclad foes hit blast nearby enemies with shrapnel"),
        // Blight
        new("Ooze Trench", 2500, 30, 0, 25, false, false, true, "Mire trail",
            $"Pours Mire onto the adjacent road and creeps downstream 1 tile per cast (up to {OozeCreep} tiles). Slows foes and leaves them Blighted.",
            "Ruin Mire", "Mire never dries, creeps 2 tiles farther, and permanently strips 1 Armor", "Coats hit tiles in Mire"),
        new("Plague Censer", 4000, 40, 0, 35, true, false, false, "Toxic cloud",
            $"Summons a Miasma cloud for {Sec(MiasmaTicks)} that applies Blighted (including Flying). Wind pushes it, and fire detonates it.",
            "Spore Front", "Expands wider over Wet ground and drips Mire onto the road", "Leaves a Miasma cloud over hit tiles"),
        new("Spore Pod", 3000, 20, 0, 30, false, false, true, "Death-burst pod",
            $"Plants a pod that charges each time a foe dies in range; after {PodBloom} deaths it bursts, coating {2 * PodReach + 1} road tiles in Mire.",
            "Mycelial Chain", "Burst hits Flying foes too, and the pod regrows a quarter charged", "Marked foes charge the nearest Spore Pod when they die"),
        new("Vitriol Vat", 4000, 30, 3, 30, true, false, false, "Armor-shred acid",
            $"Targets the highest-Armor foe in range, permanently stripping {VitriolSunder} Armor and applying Blighted without creating flammable Mire.",
            "Fuming Acid", $"Deals +{FumingDamage} bonus damage through Wards to foes with 0 Armor", "Permanently strips 2 extra Armor on hit"),
        new("Putrefaction Needle", 4000, 36, 2, 40, true, false, false, "Rot accelerator",
            $"Strips Wards and makes Burning and Blighted tick {RotRate}× faster for {Sec(RotTicks)}, compressing damage over time into a burst.",
            "Septic Cascade", "If a foe dies while Blighted, its rot spreads to the nearest neighbor", $"Makes Burning and Blighted tick {RotRate}× faster on hit foes"),
        // Force
        new("Singularity Well", 3500, 55, 8, 35, true, false, false, "Gravity pull",
            $"Creates a {Tiles(WellRadius)}-tile well that pulls foes to its center, Grounds Flying foes, then collapses for +{ImpactPer} bonus damage per nearby foe.",
            "Event Horizon", "+1 tile radius and double collapse damage", "Pulls hit foes 1 tile toward the impact"),
        new("Gale Bellows", 3000, 40, 4, 35, false, true, false, "Knockback cone",
            $"Blasts a cone of wind that shoves foes {Tiles(GaleShove)} tiles back—slamming them into Stone Walls for mass-based damage—and blows Steam and Miasma down the lane.",
            "Shear Squall", "Shoves twice as far across Ice and blows clouds 2 tiles", "Shoves hit foes 1 tile back"),
        new("Gravity Anchor", 2000, 40, 0, 35, false, true, true, "Gravity field",
            $"Heavy gravity aura: keeps Flying foes Grounded and boosts falling strikes (Icicle Eaves, Guillotine Pendulum, Crucible Spike) to {VerticalPct}% damage.",
            "Crushing Well", "Halves enemy weight inside the field against pulls and knockbacks", "Grounds Flying foes it hits"),
        new("Orbital Sling", 3000, 45, 8, 40, true, false, false, "Enemy catapult",
            $"Grabs the lightest (or Ironclad) foe in range and hurls it {Tiles(SlingThrow)} tiles back through its own wave, damaging foes it hits and shattering Frozen ones.",
            "Ricochet Throw", "Foes hurled into a Stone Wall rebound for a second wall slam", "Hurls the lightest hit foe back through nearby enemies"),
        new("Aether Trough", 3500, 20, 0, 30, false, false, true, "Cloud puller",
            "Pulls all Steam and Miasma clouds in range onto the adjacent road tile, concentrating them into one dense cloud.",
            "Compressed Vortex", "Combining Steam and Miasma creates a scalding cloud that soaks, rots, and burns", "Pulls nearby clouds onto hit tiles"),
        // Link
        new("Fate Tether", 3500, 40, 0, 25, true, false, false, "Damage link",
            $"Links {BondLinks} foes (each within {Tiles(BondReach)} tiles of the last) as Bound: any Direct spell hitting one hits all of them.",
            "Web of Fate", "Links 5 foes for twice as long", "Binds hit foes together"),
        new("Quarry Effigy", 4000, 80, 0, 35, true, false, false, "Target dummy",
            $"Raises a stone Effigy by the road linked to the highest-HP foe in range for {Sec(EffigyTicks)}: every spell hitting the Effigy hits that foe instead.",
            "Twin Idol", "Raises a second Effigy on another stretch of road", "Deals half its damage again to the highest-HP foe in range"),
        new("Twin Waystone", 4000, 40, 0, 25, false, false, true, "Tile portal",
            "Links the road beside it to another Twin Waystone (or the farthest upstream tile in range): Wet, Ice, Ember, Mire, and Pitch painted on one appear on the other.",
            "Cloud Conduit", "Copies Steam and Miasma clouds across too", "Copies hit ground surfaces 2 tiles downstream"),
        new("Sympathetic Chime", 5000, 40, 0, 35, false, false, true, "Cast relay",
            "Links the nearest tower in range to the second nearest: whenever the first triggers a reaction with a Direct cast, the second casts immediately for free.",
            "Harmonic Triad", "Triggers two linked towers instead of one", "When this cast triggers a reaction, the nearest tower casts free"),
        new("Martyr's Knot", 4000, 40, 0, 30, true, false, false, "Overkill link",
            "Links the lowest-HP foe in range to the highest-HP foe: when the weak one dies, all overkill damage transfers to the strong one through Armor.",
            "Blood Tithe", "Armor-shredding killing blows strip Armor from the linked foe too", "Links the weakest hit foe to the strongest for overkill transfer"),
        // Time
        new("Hourglass Sigil", 4000, 48, 0, 30, true, false, false, "Time bomb",
            $"Places a delayed sigil that bursts after {Sec(SigilTicks)} across {Tiles(SigilRadius)} tiles, applying Dilated and Echoed.",
            "Temporal Loop", "Repeats two reactions and Dilated lasts twice as long", "Applies an extra Echoed charge"),
        new("Rewind Pendulum", 3000, 30, 0, 30, true, false, false, "Time rewind",
            $"Drops an Anchor on a foe and snaps it back there {Sec(AnchorTicks)} later. Each foe holds one Anchor (a newer one replaces the old).",
            "Split Second", "Steam and Miasma clouds on the foe snap back with it", "Anchors hit foes to snap back after 2 s"),
        new("Metronome Spire", 3000, 40, 0, 30, false, true, true, "Haste aura",
            $"Passive aura: towers in range cast {100 / HasteEvery}% faster, and ground surfaces in range fade at half speed.",
            "Chrono Harmony", "Towers in range with Trigger recover even faster", "Shortens this tower's cooldown by 25%"),
        new("Stasis Dial", 3500, 60, 0, 40, true, false, false, "Stasis trap",
            $"Locks the lead foe in Stasis for {Sec(StasisTicks)}: all damage taken is stored and delivered as one combined blow at the end, so Armor applies only once.",
            "Singularity Fuse", "If a reaction hit during Stasis, the release hits a second time", "Briefly locks the first hit foe in Stasis"),
        new("Sundial Prism", 3500, 40, 0, 35, false, false, true, "Spell repeater",
            "Records the last Direct spell to hit the road beside it and replays a Derived copy there every few seconds.",
            "Dual Reel", "Replays onto the next road tile downstream as well", "Records this cast onto the nearest Sundial Prism"),
        // Astral
        new("Solar Lens", 4000, 8, 4, 45, true, false, false, "Ramping beam",
            "Continuous beam whose Illuminated stacks ramp damage up to 3×; glances off Ice and iron onto another foe, and sprays through Steam.",
            "Solar Lance", "Pierces every foe along the beam", "Glances into the nearest other foe"),
        new("Corona Sweeper", 3000, 2, 3, 40, false, true, false, "Spinning beam",
            "A rotating beam of light that sweeps around the tower, stacking Illuminated on crowds and flashing through Steam and Ice.",
            "Twin Arms", "Sweeps two opposing beams at once", "Stacks Illuminated on foes within 1 tile of hit targets"),
        new("Heliostat Mirror", 3500, 12, 3, 30, true, false, false, "Beam splitter",
            $"Weak alone. Catches any Astral beam reaching it and splits it into {RelaySplit} beams around corners, keeping its Illuminated ramp. Two facing mirrors form a beam cavity.",
            "Tri-Prism", "Splits caught beams 3 ways", "Splits a bonus beam to the nearest other foe"),
        new("Eclipse Monolith", 0, 80, 30, 45, false, false, false, "Map-wide beam",
            "Gathers light from nearby casts, then fires a map-wide beam along the direction you set, piercing everything in its path.",
            "Totality", "Ice, Prisms, and Iron Spikes along the beam flash sideways into nearby foes", "Builds Illuminated twice as fast"),
        new("Chromatic Prism", 4000, 12, 5, 45, true, false, false, "Elemental beam",
            $"Splits into {FanRays} rays when hitting a foe on Ice, Ember, Steam, or Ironclad—carrying that element down every ray (Ice chills, Ember burns, Steam soaks, iron sunders).",
            "Full Spectrum", "Split rays keep the full Illuminated damage ramp", "Borrows the element (Ice, Ember, Steam, or iron) on hit foes"),
    ];

    public static SchoolDef Def(this School s) => Schools[(int)s];
    public static SpellDef Def(this Spell s) => Spells[(int)s];
    /// The spell a school starts with, and the one an old save or solution meant by the school's name.
    public static Spell Foundation(this School s) => (Spell)((int)s * 5);
    public static IEnumerable<Spell> SpellsOf(School s) => AllSpells.Skip((int)s * 5).Take(5);
    public static School SchoolOf(this Spell s) => (School)((int)s / 5);
    /// Its sculpture in the splat catalog.
    public static string Key(this Spell s) => s.ToString().ToLowerInvariant();
    public static readonly Spell[] AllSpells = Enum.GetValues<Spell>();
    public static readonly School[] AllSchools = Enum.GetValues<School>();

    public static readonly SupportDef[] Supports =
    [
        new("Rapid", 25, "Casts 2× faster, but deals 50% damage."),
        new("Overcharge", 25, "2.5× damage and blast power, casts half as fast."),
        new("Amplify", 20, $"+1 tile of area or radius. Casts {AmplifyCdPct - 100}% slower."),
        new("Lingering", 15, "Status effects and ground tiles last 2× as long."),
        new("Split", 30, "Hits 2 extra targets. Targeted spells only."),
        new("Trigger", 20, $"Waits until a reaction triggers within {Tiles(TriggerReach)} tiles, then fires with {100 - TriggerCdPct}% shorter cooldown."),
    ];
    public static SupportDef Def(this Support s) => Supports[(int)s];

    public static readonly ReactionDef[] Reactions =
    [
        new("Conduct", School.Tide, School.Storm, "Wet + Storm", $"Lightning chains across connected Wet ground, Steam, and iron for full damage, and arcs between Soaked and Ironclad foes within {Tiles(ArcReach)} tile. Leaves all targets Charged."),
        new("Boil", School.Tide, School.Flame, "Wet + Flame", $"Fire meeting water boils into Steam over the tile and its neighbors for {Sec(SteamTicks)}. Consumes the fire and water."),
        new("Flash Freeze", School.Tide, School.Frost, "Wet + Frost", $"Frost freezes a Soaked foe immediately (skipping {ChillToFreeze} Chilled stacks) and turns Wet ground into Ice."),
        new("Melt", School.Frost, School.Flame, "Ice + Flame", "Fire melts Ice back into Wet ground."),
        new("Thaw", School.Frost, School.Flame, "Frozen + Flame", "Fire frees a Frozen foe and leaves it Soaked."),
        new("Quench", School.Flame, School.Frost, "Burning + Frost", "Frost extinguishes Burning foes and Ember ground, consuming the chill."),
        new("Shatter", School.Frost, School.Iron, "Frozen + Iron", $"Iron shatters a Frozen foe: {ShatterPct / 100}× damage ignoring Armor, plus half to all foes within {Tiles(ShrapnelReach)} tiles. Ends Frozen."),
        new("Red-Hot", School.Iron, School.Flame, "Ironclad + Flame", "Fire overheats embedded iron: Burning deals double damage and ignores Armor."),
        new("Detonate", School.Blight, School.Flame, "Mire + Flame", $"Fire meeting Mire, Miasma, or a Blighted foe explodes for {DetonateDamage} Armor-piercing damage within {Tiles(DetonateReach)} tiles and permanently strips {SunderPerHit} Armor. Burns Mire to Ember."),
        new("Dilute", School.Blight, School.Tide, "Mire + Tide", "Water spreads Mire onto every neighboring road tile."),
        new("Magnetize", School.Iron, School.Force, "Ironclad + Force", "Pulls and knockbacks move Ironclad foes at full/double strength, ignoring Heavy weight."),
        new("Refract", School.Frost, School.Astral, "Ice / Iron + Astral", $"An Astral beam hitting a foe on Ice, an Iron Spike, or Ironclad bounces to the nearest other foe within {Tiles(RefractReach)} tiles."),
        new("Scatter", School.Tide, School.Astral, "Steam + Astral", $"An Astral beam hitting a foe in Steam sprays into every other foe in Steam within {Tiles(ScatterReach)} tiles."),
        new("Mirror", School.Link, null, "Bound + any spell", "A Direct spell hitting one Bound foe hits every foe linked to it."),
        new("Echo", School.Time, null, "Echoed + any reaction", $"Reaction damage dealt by a Direct cast to an Echoed foe strikes again {Sec(EchoTicks)} later."),
        new("Flashfire", School.Flame, null, "Pitch + Flame", $"Fire touching Pitch ignites every connected Pitch tile at once: {FlashDamage} damage and Burning to foes standing on it."),
        new("Blizzard", School.Tide, School.Frost, "Steam + Absolute Zero", "Snaps a Steam cloud to ice: freezes everything inside (including Flying) and turns the road below to Ice."),
        new("Brittle", School.Frost, null, "Frozen + 3 hits", $"Frozen ice breaks after {BrittleHits} direct hits: ends Frozen and the breaking hit deals {BrittlePct}% damage. Iron shatters it in 1 hit instead."),
        new("Wall-Slam", School.Force, null, "Force + Stone Wall", $"Shoving a foe into a Stone Wall or dead end deals {SlamDamage} damage per point of its weight, and shatters Frozen foes."),
    ];
    public static ReactionDef Def(this Reaction r) => Reactions[(int)r];

    public static readonly Dictionary<string, EnemyDef> Enemies = new EnemyDef[]
    {
        new("hollow",     "Hollow",       50, 70, 0, 1,  1, false, false, false, "Fast, low-HP swarmer."),
        new("juggernaut", "Juggernaut",  320, 24, 4, 2,  3, false, false, false, "High Armor; Heavy (resists pulls & knockback)."),
        new("wisp",       "Wisp",         65, 60, 0, 1,  1, true,  false, false, "Flying (ignores ground tiles until Grounded)."),
        new("warden",     "Warden",      140, 40, 1, 1,  2, false, true,  false, "Ward blocks 1 hit every 3 s."),
        new("tideborn",   "Tideborn",    180, 36, 0, 1,  2, false, false, true,  "Always Soaked; leaves Wet ground as it walks."),
        new("king",       "Hollow King", 3200, 18, 6, 4, 20, false, true,  false, "High Armor, Ward, and Very Heavy (moves 1/4 as far from pulls/pushes)."),
    }.ToDictionary(e => e.Key);
    /// The Quarry Effigy's doll: an Enemy so spells can strike it, standing still, never counted.
    public static readonly EnemyDef Doll = new("effigy", "Effigy", 1_000_000, 0, 0, 99, 0, false, false, false, "A stone dummy linked to a foe.");

    static readonly (string Name, School? Tint, string Sub, string Text)[] States =
    [
        ("Wet", School.Tide, $"Ground · {Sec(WetTicks)}", "Natural springs never dry. Leaves grounded foes Soaked and conducts lightning."),
        ("Soaked", School.Tide, $"Status · {Sec(SoakTicks)}", "Conducts lightning, freezes immediately from Frost, and prevents spreading fire."),
        ("Steam", null, $"Air cloud · {Sec(SteamTicks)}", $"Slows by {SteamSlowPct}%, conducts lightning, and leaves foes inside Soaked (including Flying). Condenses into Wet ground."),
        ("Burning", School.Flame, $"Status · {Sec(BurnTicks)}", $"{BurnDamage} damage every {Sec(BurnEvery)} (reduced by Armor). Jumps to dry foes within {Tiles(BurnSpread)} tiles at -1 damage."),
        ("Ember", School.Flame, $"Ground · {Sec(EmberTicks)}", "Ignites grounded foes that walk across it with Burning."),
        ("Charged", School.Storm, $"Status · {Sec(ChargedTicks)}", "Applied by lightning. Feeds nearby Tesla Capacitors and marks the foe for their blast."),
        ("Chilled", School.Frost, $"Status · {Sec(ChillTicks)}", $"Each stack slows by {ChillSlowPct}%; 3 stacks turn Frozen. Cleared by fire."),
        ("Frozen", School.Frost, $"Status · {Sec(FreezeTicks)}", "Cannot move, cannot be pulled, and does not conduct. Shattered by Iron or 3 direct hits."),
        ("Ice", School.Frost, $"Ground · {Sec(IceTicks)}", "Melts back to Wet over time. Bounces Astral beams and triples Tide knockback distance."),
        ("Ironclad", School.Iron, $"Status · {Sec(IroncladTicks)}", "Embedded iron conducts lightning, bounces Astral beams, and doubles Force pulls."),
        ("Sundered", School.Iron, "Status · permanent", "Armor reduced permanently."),
        ("Iron Spike", School.Iron, $"Ground · {Sec(SpikeTicks)}", "Standing spike that conducts lightning, bounces Astral beams, and anchors Static Cage."),
        ("Mire", School.Blight, $"Ground · {Sec(MireTicks)}", $"Slows by {MireSlowPct}% and applies Blighted to grounded foes. Explodes with fire."),
        ("Blighted", School.Blight, $"Status · {Sec(BlightTicks)}", $"1 Armor-piercing damage every {Sec(BlightEvery)} and -{BlightCorrode} Armor while active."),
        ("Grounded", School.Force, $"Status · {Sec(GroundTicks)}", "Pulls a Flying foe down so ground effects hit it."),
        ("Braced", School.Force, "Status · until advancing 2 tiles", "Dug in after knockback. Cannot be pushed or pulled backward again until it advances 2 tiles past where it was pushed from."),
        ("Bound", School.Link, $"Status · {Sec(BondTicks)}", "Any Direct spell hitting one Bound foe hits every foe linked to it."),
        ("Dilated", School.Time, $"Status · {Sec(DilateTicks)}", "Moves at half speed, and all other statuses count down at half speed (lasting 2× longer)."),
        ("Echoed", School.Time, "Status · until triggered", $"The next reaction damaging this foe strikes a second time {Sec(EchoTicks)} later."),
        ("Illuminated", School.Astral, "Status", $"Each Astral beam hit adds a stack (up to {LumMax} for 3× beam damage). Fades after {Sec(LumTicks)} out of light."),
        ("Pitch", School.Flame, "Ground · until lit", "Flammable trail on the road. Fire anywhere along it ignites the whole connected trail."),
        ("Miasma", School.Blight, $"Air cloud · {Sec(MiasmaTicks)}", "Toxic cloud that applies Blighted to all foes inside (including Flying). Blown by Force; explodes with fire."),
        ("Caltrops", School.Iron, $"Ground · {Sec(CaltropTicks)}", "Scattered iron on the road: grounded foes stepping on it become Ironclad."),
        ("Prism", School.Frost, $"Ground · {Sec(IceTicks)}", "Standing ice shards that bounce Astral beams like Ice."),
        ("Entombed", School.Frost, $"Status · {Sec(TombTicks)}", "Frozen into a solid ice block that blocks enemies walking behind it."),
        ("Stasis", School.Time, $"Status · {Sec(StasisTicks)}", "Frozen in time; all damage taken is stored and delivered as one hit when it ends."),
        ("Anchored", School.Time, $"Status · {Sec(AnchorTicks)}", "Snaps back to the spot where its Anchor was placed."),
        ("Putrid", School.Blight, $"Status · {Sec(RotTicks)}", $"Burning and Blighted tick {RotRate}× faster."),
    ];

    static readonly (string Name, string Sub, string Text)[] Rules =
    [
        ("Pedestal", $"Tower base · {PedestalCost} gold", "Holds a main spell, an optional Infusion, and two Supports. Sells for a full refund between waves."),
        ("Infusion", "Tower crafting", $"A second spell added to a tower. Same spell = Mastery (upgrades it). Same school = Resonance (adds a bonus effect at full power). Another school = Hybrid (adds that school's effect after each hit, at {HybridPotency}% damage and {HybridCooldownPct - 100}% slower)."),
        ("Mastery", "Tower crafting", "Infusing a spell into itself. Keeps full damage and speed while unlocking a unique upgrade for that spell."),
        ("Resonance", "Tower crafting", "Infusing a different spell from the same school. Keeps full damage and speed while adding that spell's bonus effect to every cast."),
        ("Direct", "Spellcasting", "A tower's normal cast when its cooldown finishes. Only Direct casts trigger mirrors, echoes, replays, or relays."),
        ("Derived", "Spellcasting", "A bonus cast triggered by a mirror, echo, replay, relay, or death effect. Cannot trigger further Derived casts."),
        ("Support", "Tower crafting", "A modifier socketed into a tower. Up to two per tower, never the same one twice."),
        ("Armor", "Enemy trait", "Subtracted from every hit (minimum 1 damage). Small rapid hits bounce off; heavy hits and Armor-piercing attacks break through."),
        ("Ward", "Enemy trait", $"Blocks one hit completely, then recharges after {Sec(WardTicks)}. Fast hits strip it before heavy strikes land."),
        ("Flying", "Enemy trait", "Passes over ground tiles (Wet, Ice, Mire, Ember, Caltrops). Still hit by towers and air clouds (Steam, Miasma)."),
        ("Heavy", "Enemy trait", "Resists pulls and knockbacks, moving only a fraction as far."),
        ("Stone Wall", $"Structure · {WallCost} gold", "Blocks a road tile so enemies must route around it. At least one path to the gate must stay open."),
        ("Effigy", "Quarry Effigy", "A stone dummy linked to an enemy. Spells hitting the Effigy strike that enemy instead."),
    ];

    public static readonly Term[] Terms =
    [
        .. Reactions.Select((r, i) => new Term(Kind.Law, r.Name, r.Recipe, r.Text, i)),
        .. Schools.Select((s, i) => new Term(Kind.School, s.Name, s.Art,
            $"{s.Essence}.\nSpells: {string.Join(", ", SpellsOf((School)i).Select(x => x.Def().Name))}.\n[i]{s.Lore}[/i]", i, (School)i)),
        .. Spells.Select((s, i) => new Term(Kind.Spell, s.Name, $"{((Spell)i).SchoolOf()} · {s.Verb} · {s.Cost + PedestalCost}g ({s.Cost}g infuse)",
            $"{s.Text}\n{(s.Damage > 0 ? $"{s.Damage} damage" : "No direct damage")}, {Sec(s.Cooldown)} cooldown{(s.Range > 0 ? $", {Tiles(s.Range)} tile range" : "")}.\nMastery ({s.Mastery}): {s.MasteryText}.\nSame-school infusion: {s.Rider}.", i, ((Spell)i).SchoolOf())),
        .. States.Select((s, i) => new Term(Kind.State, s.Name, s.Sub, s.Text, i, s.Tint)),
        .. Supports.Select((s, i) => new Term(Kind.Support, s.Name, $"Support · {s.Cost} gold", s.Text, i)),
        .. Enemies.Values.Select((e, i) => new Term(Kind.Foe, e.Name, $"{e.Hp} HP · {(e.Armor > 0 ? $"Armor {e.Armor} · " : "")}{e.Speed * Tps / (double)Tile:0.#} tiles/s",
            $"{e.Rule} Costs {e.Lives} {(e.Lives == 1 ? "life" : "lives")} if it reaches the gate.", i)),
        .. Rules.Select((r, i) => new Term(Kind.Rule, r.Name, r.Sub, r.Text, i)),
    ];
    public static readonly Dictionary<string, Term> Glossary = Terms.ToDictionary(t => t.Name);
}
