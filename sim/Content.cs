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

public sealed record SchoolDef(string Name, string Art, string Essence, string Lore);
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

    public const int PedestalCost = 40, WallCost = 10, ConduitCost = 15, Lives = 20;
    public const int HybridPotency = 75, HybridCooldownPct = 125;
    public const int WetTicks = 160, CondenseTicks = 60, IceTicks = 160, EmberTicks = 100, SteamTicks = 60, SoakTicks = 60;
    public const int BurnTicks = 60, BurnEvery = 10, BurnDamage = 3, BurnSpread = 700, BurnCap = 8;
    public const int ChargedTicks = 30, ArcReach = 1000;
    public const int ChillTicks = 60, ChillSlowPct = 20, ChillToFreeze = 3, FreezeTicks = 30, BrittleHits = 3, BrittlePct = 150;
    public const int SteamSlowPct = 30, LobTicks = 10, ConeCosSqPct = 60, LineWidth = 350;
    public const int SunderPerHit = 2, IroncladTicks = 120, ShatterPct = 300, ShrapnelReach = 1200;
    public const int MireTicks = 200, MireSlowPct = 35, BlightTicks = 80, BlightEvery = 10, BlightCorrode = 2, DetonateDamage = 18, DetonateReach = 1300;
    public const int WellPull = 100, WellRadius = 1500, WellLifePct = 60, ImpactPer = 4, ImpactMax = 5, ImpactReach = 800, GroundTicks = 60, Fling = 600;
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

    public static string Sec(int ticks) => $"{ticks / (double)Tps:0.#} s";
    public static string Tiles(int milli) => $"{milli / (double)Tile:0.#}";

    public static readonly SchoolDef[] Schools =
    [
        new("Flame", "Pyromancy", $"Burning: {BurnDamage} damage every {Sec(BurnEvery)} for {Sec(BurnTicks)}, spreading to dry bodies within {Tiles(BurnSpread)} tiles; Ember ground lights whoever crosses it",
            "Born in siege kilns; fire remembers everything it consumes."),
        new("Tide", "Hydromancy", $"Wet ground for {Sec(WetTicks)} and Soaked bodies for {Sec(SoakTicks)}. Deals no damage",
            "Tide-callers never strike a foe; they drown the ground beneath them."),
        new("Storm", "Tempest", $"Charged: lightning floods through Wet ground, Steam and iron, and arcs between Soaked, Charged and Ironclad bodies within {Tiles(ArcReach)} tile",
            "Stolen by lightning-catchers who nailed copper into mountain peaks."),
        new("Frost", "Cryomancy", $"Chilled: each touch slows by {ChillSlowPct}%, and the third leaves the body Frozen for {Sec(FreezeTicks)}. Soaked bodies freeze at once; Wet ground turns to Ice",
            "The art of stopping motion until stone itself shatters like glass."),
        new("Iron", "Ferromancy", $"Sundered and Ironclad: strips {SunderPerHit} Armor for good and embeds iron for {Sec(IroncladTicks)}",
            "Forge-wrights who realized metal obeys lightning, heat, and gravity alike."),
        new("Blight", "Entropy", $"Mire ground for {Sec(MireTicks)} and Blighted bodies for {Sec(BlightTicks)}. Volatile near fire",
            "Alchemists who bottled the slow rot of fallen empires."),
        new("Force", "Gravitation", $"Displaced: flung toward the blow, the Flying left Grounded, and hit harder for each body packed beside the victim (+{ImpactPer} each, up to {ImpactMax})",
            "Stargazers who learned weight is just a suggestion."),
        new("Link", "Sympathy", $"Bound: foes tied so that a spell touching one touches all, for {Sec(BondTicks)}. Deals no damage",
            "Two stones cut from one quarry still bleed when the other is struck."),
        new("Time", "Chronomancy", $"Dilated and Echoed: half speed, every state counting down at half speed, and the next reaction struck again. Deals no damage",
            "Clockmakers who pinned seconds to the floor like insects."),
        new("Astral", "Astral Light", $"Illuminated: every hit on the same foe burns brighter, up to triple after {LumMax} hits",
            "Prism-monks who bent starlight down narrow stone corridors."),
    ];

    // Name, range, cooldown, damage, cost, aimed, radial, passive; verb, what it does, Mastery name and text, what it adds as a Resonance infusion.
    public static readonly SpellDef[] Spells =
    [
        // Flame
        new("Dragon's Breath", 2000, 14, 5, 30, false, true, false, "Sweeping cone",
            "A close, wide wash of fire: lights packs, strips Wards and boils puddles into Steam.",
            "Wildfire", $"The cone leaves Ember ground for {Sec(EmberTicks)}", "Dry ground it touches smoulders into Ember"),
        new("Kiln Lance", 4500, 24, 9, 35, true, false, false, "Piercing jet",
            "A white-hot jet down a straight line that pierces every foe on it and ignores Armor, heating the Ironclad Red-Hot. Stops at the first wall or bend.",
            "White-Hot Core", "Passes through walls and bends; a Stone Wall it crosses sets the ground around it to Ember", "Heats Ironclad foes Red-Hot and burns 4 more through Armor"),
        new("Brimstone Brazier", 2500, 10, 0, 35, false, true, false, "Thermal aura",
            $"Never strikes, so never trips a Ward. Keeps every Burning foe in reach burning and one hotter each pulse (up to {BurnCap}), and keeps Ember from cooling.",
            "Furnace Heart", "Burning foes in reach leave Ember footprints wherever they walk", "Burning foes it touches burn one hotter"),
        new("Pitch Fuse", 3000, 16, 0, 35, false, false, true, "Powder trail",
            $"Paints a line of Pitch along the road, one tile at a time. When any fire or Burning foe touches it, Flashfire races down the whole fuse at once.",
            "Brimstone Trail", "The fuse branches at junctions and leaves Ember where it flashed", "Paints Pitch on the dry ground it touches"),
        new("Backdraft Crucible", 3000, 50, 10, 45, false, true, false, "Heat implosion",
            $"Snuffs every Burning foe and Ember tile in reach and spends the heat in one blast through Armor: {BackdraftPerHeat} more damage for each point of burn. Holds until there is heat to take.",
            "Supernova Draft", "Drags Burning foes a tile inward before it bursts", "Snuffs the Burning it touches for a blast of their heat"),
        // Tide
        new("Tide Basin", 4000, 30, 0, 20, true, false, false, "Lobbed splash",
            "The only lobbed orb: floods a cross of tiles Wet and leaves bodies Soaked.",
            "Deluge", "Floods a cross twice as long and washes foes a tile back, three across Ice", "Floods the ground it touches"),
        new("Sluice Gate", 3500, 50, 0, 30, true, false, false, "Lane surge",
            $"A surge down {2 * SluiceReach + 1} tiles of lane: foes standing on Wet ground or Ice are washed a tile back (three across Ice), and the water and Mire under them are carried one tile downstream.",
            "Undertow Surge", "Leaves the lane Wet behind it and soaks the Flying with spray", "Washes the foes it touches a tile back if they stand in water"),
        new("Monsoon Spire", 4000, 80, 0, 30, true, false, false, "Raincloud",
            $"Hangs a squall {Tiles(SquallRadius)} tiles wide over the foe for {Sec(SquallTicks)}: soaks everything beneath, the Flying too, and boils Ember into Steam.",
            "Eye of the Squall", "The squall drifts toward the thickest crowd and leaves Wet ground beneath it", "Soaks the Flying it touches"),
        new("Dew Bell", 2500, 8, 0, 25, false, true, false, "Atomizing mist",
            "A fine mist that keeps every body in reach Soaked and strips their Wards, without wetting the ground: Ember and Mire are left alone.",
            "Resonant Mist", "The damp air carries lightning a tile across dry ground beside Copper Conduits and Iron Spikes", "Strips the Wards of the foes it touches"),
        new("Maelstrom Siphon", 4000, 40, 4, 40, true, false, false, "Hydraulic jet",
            $"Drinks every Wet tile in reach dry, then fires a razor jet down a line through Armor: {SiphonPerTile} more damage for each tile drunk (up to {SiphonMax}). Holds while the ground is dry.",
            "Abyssal Jet", "Drinks Steam too, and the jet runs three times as far", "Drinks the water it touches for more damage"),
        // Storm
        new("Lightning Bolt", 4500, 18, 12, 35, true, false, false, "Instant bolt",
            "Strikes one foe and floods everything connected through Wet ground, Steam and iron in one pass.",
            "Superconductor", "Arcs reach twice as far and leap one dry tile", "Arcs on to one more foe nearby"),
        new("Spark", 3500, 10, 5, 35, true, false, false, "Ricochet",
            $"Skittering ground sparks that bounce off walls and the edges of the road, striking again after every bounce: weak in the open, deadly in a walled corridor. They conduct only through the ground.",
            "Forking Pinball", "Each bounce off a wall splits the spark once", "Throws a spark from each foe it touches"),
        new("Ball Lightning", 4000, 60, 6, 40, true, false, false, "Gliding sphere",
            $"A slow sphere that glides straight through foes and walls alike, pulsing lightning into the ground and stripping Wards every {Sec(BallEvery)}.",
            "Ion Wake", $"Ground it crosses stays Charged for {Sec(StaticTicks)}, conducting like a Copper Conduit", "Strips the Wards of the foes it touches"),
        new("Static Cage", 4000, 10, 14, 35, false, false, true, "Tripwire",
            "Strings a live wire to the nearest Copper Conduit, Iron Spike or other Static Cage in reach, and zaps every foe that crosses it.",
            "Tri-Grid", "Wires two anchors at once, and the triangle between them jolts foes inward", "Leaves the ground it touches Charged"),
        new("Tesla Capacitor", 4000, 20, 6, 40, false, true, true, "Charge bank",
            $"Never strikes alone. Banks a charge whenever a foe in reach is Charged by another tower, then at {TeslaMin} or more discharges into every conductive foe and tile in reach through Armor, {TeslaPerCharge} damage per charge.",
            "Arc Dynamo", "The discharge also yanks Ironclad foes toward the nearest Copper Conduit", "Charged foes it touches take double, through Armor"),
        // Frost
        new("Rime Nova", 2000, 32, 3, 30, false, true, false, "Radial nova",
            "The only nova: a ring of frost all around the tower, best in the heart of a bend.",
            "Permafrost", "Its Ice never melts, and each pulse chills twice", "Chills the foes it touches once more"),
        new("Glacier Shelf", 3000, 12, 0, 25, false, false, true, "Creeping ice",
            "No projectile: freezes the dry road tile by tile outward from its base into Ice, for Refract and for long slides.",
            "Rime Ridge", "Creeps over Wet ground too, and now and then chills every foe on its Ice", "Freezes the dry ground it touches"),
        new("Icicle Eaves", 1500, 30, 14, 35, false, false, true, "Drop trap",
            $"Grows up to {Icicles} icicles over the road beside it, one at a time; each snaps down on whatever passes beneath, the Flying included.",
            "Hoarfrost Curtain", "Fallen shards stand on the tile as Prisms that reflect light", "Drops a shard on the foes it touches, the Flying too"),
        new("Cryo-Tomb", 3500, 70, 4, 35, true, false, false, "Encasement",
            $"Freezes the leading foe into a block of ice for {Sec(TombTicks)} that the rest cannot walk through: they pile up behind it.",
            "Mirror Sarcophagus", "When the tomb breaks it sprays chill all around and leaves Ice", "Entombs the first foe it touches briefly"),
        new("Absolute Zero", 3500, 70, 6, 45, false, true, false, "Phase snap",
            "Snaps every Chilled or Soaked foe in reach Frozen, and turns every Steam cloud into a Blizzard that freezes the Flying and ices the road below.",
            "Whiteout", "Wet ground under the Blizzard freezes for good, a tile wider", "Snaps the Chilled foes it touches Frozen"),
        // Iron
        new("Crucible Spike", 3500, 44, 26, 40, true, false, false, "Heavy spike",
            "A slow, heavy strike up through the tile: hits every body on it and embeds iron.",
            "Crucible", $"Ignores Armor and leaves an Iron Spike standing for {Sec(SpikeTicks)}", "Leaves a short-lived Iron Spike where it lands"),
        new("Caltrop Forge", 2500, 20, 1, 35, false, false, true, "Hazard scatter",
            $"Blankets the road in reach with Caltrops for {Sec(CaltropTicks)}: whole waves walk out Ironclad, primed for lightning, magnets and heat.",
            "Barbed Field", $"Caltrops slow by {CaltropSlowPct}%, strip 1 Armor from each foe that steps in, and last twice as long", "Scatters Caltrops on the ground it touches"),
        new("Chain Harpoon", 4000, 50, 10, 35, true, false, false, "Tethered skewer",
            "Impales a foe, the Flying too, and hauls it back along the road to the tower's side, embedding iron.",
            "Anchor Drag", $"Skewers a second foe in line and pins the first in place for {Sec(PinTicks)}", "Drags the foes it touches a tile back toward the tower"),
        new("Guillotine Pendulum", 1500, 90, 60, 45, false, false, true, "Executioner",
            "Hangs a great blade over the road tile beside it. It cranks up slowly, then drops on the next foe beneath for a colossal blow through Armor that Shatters the Frozen.",
            "Headsman's Weight", "Strips all Armor from what it cuts, and a Shatter ripples on down the road", "Shatters the Frozen foes it touches"),
        new("Anvil Bell", 3000, 50, 8, 40, false, true, false, "Resonating gong",
            $"Rings every Ironclad foe and Iron Spike in reach: each one blasts the bodies within {Tiles(BellReach)} tile with shrapnel and Shatters the Frozen. Holds until there is iron to ring.",
            "Harmonic Fracture", "Iron Spikes ring a tile farther", "Ironclad foes it touches blast their neighbours"),
        // Blight
        new("Ooze Trench", 2500, 30, 0, 25, false, false, true, "Seeping flow",
            $"Pours Mire on the road beside it and lets it creep downstream with the foes, one tile further each pour, up to {OozeCreep} tiles.",
            "Ruin Mire", "Its Mire never dries, creeps two tiles further and strips 1 Armor for good", "Coats the ground it touches in Mire"),
        new("Plague Censer", 4000, 40, 0, 35, true, false, false, "Miasma cloud",
            $"Hangs a cloud of Miasma over the foe for {Sec(MiasmaTicks)}: it rots the Flying too, Force can blow it about, and fire turns it into a Detonation.",
            "Spore Front", "The cloud swells wider over Wet ground and drips Mire onto the road", "Leaves Miasma over the ground it touches"),
        new("Spore Pod", 3000, 20, 0, 30, false, false, true, "Death-fed bulb",
            $"Plants a bulb by the road that swells each time a foe dies in reach; after {PodBloom} it bursts, showering {2 * PodReach + 1} tiles of road in Mire.",
            "Mycelial Chain", "The burst coats the Flying too, and the bulb regrows already a quarter full", "Foes it touches feed the nearest Spore Pod when they die"),
        new("Vitriol Vat", 4000, 30, 3, 30, true, false, false, "Acid drip",
            $"Drips acid on the most heavily armoured foe in reach: strips {VitriolSunder} Armor for good and leaves it Blighted, without painting flammable Mire.",
            "Fuming Acid", $"A foe with no Armor left takes {FumingDamage} more, straight through its Ward", "Strips 2 more Armor from the foes it touches"),
        new("Putrefaction Needle", 4000, 36, 2, 40, true, false, false, "Decay spine",
            $"A thin spine that strips the Ward and makes Burning and Blighted tick {RotRate} times as fast for {Sec(RotTicks)}: a slow death compressed into a burst.",
            "Septic Cascade", "If the foe dies Blighted, its rot jumps once to the nearest neighbour", "Speeds the rot and burn on the foes it touches"),
        // Force
        new("Singularity Well", 3500, 55, 8, 35, true, false, false, "Implosion",
            $"A well {Tiles(WellRadius)} tiles wide drags foes along the road to its centre, never past it, grounds the Flying, then collapses harder for each body packed together.",
            "Event Horizon", "A well one tile wider that crushes twice as hard", "Pulls the foes it touches a tile toward the blow"),
        new("Gale Bellows", 3000, 40, 4, 35, false, true, false, "Directional gust",
            $"A cone of wind that shoves foes {Tiles(GaleShove)} tiles back down the road, Wall-Slamming any it drives against a Stone Wall, and blows Steam and Miasma down the lane.",
            "Shear Squall", "Shoves twice as far across Ice and blows clouds two tiles", "Shoves the foes it touches a tile back"),
        new("Gravity Anchor", 2000, 40, 0, 35, false, true, true, "High-G pad",
            $"A field of heavy gravity: the Flying inside stay Grounded, and falling blows (Icicle Eaves, Guillotine Pendulum, Crucible Spike) strike {VerticalPct}% as hard.",
            "Crushing Well", "Heavy foes inside lose half their weight against pulls and pushes", "Grounds the Flying it touches"),
        new("Orbital Sling", 3000, 45, 8, 40, true, false, false, "Living catapult",
            $"Snatches the lightest foe in reach (or an Ironclad one) and bowls it {Tiles(SlingThrow)} tiles back through its own wave, striking every foe it passes and Shattering the Frozen.",
            "Ricochet Throw", "A foe hurled into a Stone Wall rebounds for a second Wall-Slam", "Hurls the lightest foe it touches back through the rest"),
        new("Aether Trough", 3500, 20, 0, 30, false, false, true, "Cloud vacuum",
            "Ignores foes: draws every Steam and Miasma cloud in reach into the road tile beside it, one dense cloud.",
            "Compressed Vortex", "Steam and Miasma drawn together become a scalding cloud that soaks and rots and burns", "Draws the clouds near the ground it touches onto it"),
        // Link
        new("Fate Tether", 3500, 40, 0, 25, true, false, false, "Chain bond",
            $"Ties {BondLinks} foes, each within {Tiles(BondReach)} tiles of the last, so a Direct spell touching one touches all.",
            "Web of Fate", "Binds five at once for twice as long", "Binds the foes it touches together"),
        new("Quarry Effigy", 4000, 80, 0, 35, true, false, false, "Voodoo proxy",
            $"Raises a stone Effigy by the road bound to the toughest foe in reach for {Sec(EffigyTicks)}: every spell that strikes the doll strikes that foe instead, however far, fast or high it is.",
            "Twin Idol", "Raises a second Effigy on another stretch of road", "Half of what it deals echoes onto the toughest foe in reach"),
        new("Twin Waystone", 4000, 40, 0, 25, false, false, true, "Surface portal",
            "Links the road beside it to the road beside a second Twin Waystone (or, alone, the farthest road upstream in reach): Wet, Ice, Ember, Mire and Pitch painted on one appear on the other.",
            "Cloud Conduit", "Carries Steam and Miasma across too", "Copies the ground it touches two tiles downstream"),
        new("Sympathetic Chime", 5000, 40, 0, 35, false, false, true, "Logic relay",
            "Wires the nearest Pedestal in reach to the next nearest: whenever the first sets off a law with a Direct cast, the second casts at once, free.",
            "Harmonic Triad", "One trigger Pedestal sets off two receivers", "When this cast sets off a law, the nearest Pedestal casts free"),
        new("Martyr's Knot", 4000, 40, 0, 30, true, false, false, "Overkill link",
            "Ties the weakest foe in reach to the strongest: when the weak one dies, every point of damage past its last carries down the knot into the strong one, through Armor.",
            "Blood Tithe", "The killing blow's Sundering carries over too", "Ties the weakest foe it touches to the strongest"),
        // Time
        new("Hourglass Sigil", 4000, 48, 0, 30, true, false, false, "Delayed sigil",
            $"A clockface that bursts after {Sec(SigilTicks)} across {Tiles(SigilRadius)} tiles.",
            "Temporal Loop", "Echoes two reactions and dilates twice as long", "Echoes once more"),
        new("Rewind Pendulum", 3000, 30, 0, 30, true, false, false, "Temporal tether",
            $"Drops an Anchor where the foe stands and snaps it back there {Sec(AnchorTicks)} later. A body holds one Anchor; a newer one takes its place.",
            "Split Second", "Steam and Miasma the foe drags along snap back with it", "Anchors the foes it touches"),
        new("Metronome Spire", 3000, 40, 0, 30, false, true, true, "Clockwork aura",
            $"Never targets foes. Pedestals in reach cast {100 / HasteEvery}% faster, and ground states in reach fade at half speed.",
            "Chrono Harmony", "Pedestals with Trigger in reach recover faster still", "Its own Pedestal casts faster"),
        new("Stasis Dial", 3500, 60, 0, 40, true, false, false, "Damage compression",
            $"Locks the leading foe in golden Stasis for {Sec(StasisTicks)}: every hit it takes meanwhile is held, then lands at once as one blow, so Armor counts only once.",
            "Singularity Fuse", "If a law struck it during Stasis, the release is Echoed", "Holds the first foe it touches in Stasis briefly"),
        new("Sundial Prism", 3500, 40, 0, 35, false, false, true, "Spell recorder",
            "Records the last Direct spell to strike the road beside it and replays a Derived echo of it there every few seconds.",
            "Dual Reel", "Replays onto the next tile downstream too", "Records itself on the nearest Sundial Prism's tile"),
        // Astral
        new("Solar Lens", 4000, 8, 4, 45, true, false, false, "Ramping beam",
            "A continuous beam whose Illuminated hits ramp up to triple; it glances off Ice and iron (Refract) and sprays through Steam (Scatter).",
            "Solar Lance", "Pierces every foe along the beam", "Glances on into the nearest other foe"),
        new("Corona Sweeper", 3000, 2, 3, 40, false, true, false, "Lighthouse ray",
            "A golden bar of light that sweeps round the tower without stopping, Illuminating whole swarms and flashing through the Steam and Ice it crosses.",
            "Twin Arms", "Sweeps two opposed beams", "Illuminates every foe within a tile of the ones it touches"),
        new("Heliostat Mirror", 3500, 12, 3, 30, true, false, false, "Beam relay",
            $"Weak alone. Catches the beam of any Astral tower that has it in reach and splits it into {RelaySplit} more around corners, keeping its Illuminated ramp. Two facing Heliostats form a cavity that Illuminates whatever crosses between them.",
            "Tri-Prism", "Splits beams three ways", "Splits off a beam to the nearest other foe"),
        new("Eclipse Monolith", 0, 80, 30, 45, false, false, false, "Aimed railgun",
            $"Gathers light from every cast near it, then fires a starlight lance across the whole map along the bearing you set, through everything on it.",
            "Totality", "Ice, Prisms and Iron Spikes on its line flash sideways into nearby foes", "Its blows gather twice the Illuminated"),
        new("Chromatic Prism", 4000, 12, 5, 45, true, false, false, "Spectrum fan",
            $"A beam that splits into a fan of {FanRays} rays when it strikes a foe on Ice, Ember or Steam, or an Ironclad one, and carries that element down every ray: Ice chills, Ember burns, Steam soaks, iron sunders.",
            "Full Spectrum", "Its rays keep the full Illuminated ramp", "Borrows the element under the foes it touches"),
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
        new("Rapid", 25, "Casts twice as fast at half Potency."),
        new("Overcharge", 25, "Two and a half times the Potency at half the cast speed."),
        new("Amplify", 20, $"One more tile of area. Casts {AmplifyCdPct - 100}% slower."),
        new("Lingering", 15, "Every state it leaves lasts twice as long."),
        new("Split", 30, "Strikes two more targets. Aimed spells only."),
        new("Trigger", 20, $"Holds its cast until a reaction erupts within {Tiles(TriggerReach)} tiles, then recovers {100 - TriggerCdPct}% faster."),
    ];
    public static SupportDef Def(this Support s) => Supports[(int)s];

    public static readonly ReactionDef[] Reactions =
    [
        new("Conduct", School.Tide, School.Storm, "Wet + Storm", $"Lightning floods across connected Wet ground, Steam and iron, striking every body there for the bolt's full damage, and arcs between conductive bodies within {Tiles(ArcReach)} tile. All it strikes are left Charged."),
        new("Boil", School.Tide, School.Flame, "Wet + Flame", $"Fire meeting water boils into Steam over the tile and its neighbours for {Sec(SteamTicks)}. The fire goes out and the water is spent."),
        new("Flash Freeze", School.Tide, School.Frost, "Wet + Frost", $"Frost leaves a Soaked body Frozen at once, with no need for {ChillToFreeze} chills, and turns Wet ground to Ice."),
        new("Melt", School.Frost, School.Flame, "Ice + Flame", "Fire turns Ice back into Wet ground."),
        new("Thaw", School.Frost, School.Flame, "Frozen + Flame", "Fire frees a Frozen body and leaves it Soaked."),
        new("Quench", School.Flame, School.Frost, "Burning + Frost", "Frost puts out Burning bodies and Ember ground. The chill is spent doing it."),
        new("Shatter", School.Frost, School.Iron, "Frozen + Iron", $"A spike bursts a Frozen body: {ShatterPct / 100} times its damage straight through Armor, and half of that to every body within {Tiles(ShrapnelReach)} tiles. The freeze is spent."),
        new("Red-Hot", School.Iron, School.Flame, "Ironclad + Flame", "Fire heats embedded iron: the burn it lights deals double and ignores Armor."),
        new("Detonate", School.Blight, School.Flame, "Mire + Flame", $"Fire meeting Mire, Miasma or a Blighted body explodes: {DetonateDamage} damage through Armor to all within {Tiles(DetonateReach)} tiles, scaled by Potency, and {SunderPerHit} Armor stripped for good. The Mire burns down to Ember."),
        new("Dilute", School.Blight, School.Tide, "Mire + Tide", "Water washes Mire outward onto every neighbouring tile."),
        new("Magnetize", School.Iron, School.Force, "Ironclad + Force", "A well drags Ironclad bodies twice as hard, however Heavy they are."),
        new("Refract", School.Frost, School.Astral, "Ice / Iron + Astral", $"A beam that strikes a foe standing on Ice, on an Iron Spike, or Ironclad glances into the nearest other foe within {Tiles(RefractReach)} tiles."),
        new("Scatter", School.Tide, School.Astral, "Steam + Astral", $"A beam that strikes a foe in Steam sprays into every other foe in the cloud within {Tiles(ScatterReach)} tiles."),
        new("Mirror", School.Link, null, "Bound + any spell", "A Direct spell that touches one Bound body touches every body tied to it, damage and Essence both."),
        new("Echo", School.Time, null, "Echoed + any law", $"Reaction damage a Direct cast deals to an Echoed body strikes it again {Sec(EchoTicks)} later."),
        new("Flashfire", School.Flame, null, "Pitch + Flame", $"Fire touching Pitch races down every connected tile of it at once: {FlashDamage} damage and Burning to all standing on it. The Pitch is spent."),
        new("Blizzard", School.Tide, School.Frost, "Steam + Absolute Zero", "A Steam cloud snapped to ice: everything in it is Frozen, the Flying too, and the road below turns to Ice. The cloud is spent."),
        new("Brittle", School.Frost, null, "Frozen + 3 hits", $"Ice holds for {BrittleHits} hits. The last cracks it: the freeze ends and that hit deals {BrittlePct}%. One Iron hit Shatters it instead."),
        new("Wall-Slam", School.Force, null, "Force + Stone Wall", $"A foe shoved against a Stone Wall or a dead end takes {SlamDamage} for each point of its weight, and a Frozen one Shatters."),
    ];
    public static ReactionDef Def(this Reaction r) => Reactions[(int)r];

    public static readonly Dictionary<string, EnemyDef> Enemies = new EnemyDef[]
    {
        new("hollow",     "Hollow",       50, 70, 0, 1,  1, false, false, false, "Frail, fast, and many."),
        new("juggernaut", "Juggernaut",  320, 24, 4, 2,  3, false, false, false, "Plated in Armor, and Heavy."),
        new("wisp",       "Wisp",         65, 60, 0, 1,  1, true,  false, false, "Flying, until Force drags it down."),
        new("warden",     "Warden",      140, 40, 1, 1,  2, false, true,  false, "Carries a Ward and a little Armor."),
        new("tideborn",   "Tideborn",    180, 36, 0, 1,  2, false, false, true,  "Always Soaked, and leaves Wet ground wherever it walks."),
        new("king",       "Hollow King", 3200, 18, 6, 4, 10, false, true,  false, "Armor and a Ward, and so Heavy that pulls and pushes move it a quarter as far."),
    }.ToDictionary(e => e.Key);
    /// The Quarry Effigy's doll: an Enemy so spells can strike it, standing still, never counted.
    public static readonly EnemyDef Doll = new("effigy", "Effigy", 1_000_000, 0, 0, 99, 0, false, false, false, "A stone doll bound to a foe.");

    static readonly (string Name, School? Tint, string Sub, string Text)[] States =
    [
        ("Wet", School.Tide, $"Ground state · {Sec(WetTicks)}", "A spring never dries. Leaves every grounded body that crosses it Soaked, and conducts lightning."),
        ("Soaked", School.Tide, $"Body state · {Sec(SoakTicks)}", "A drenched body conducts lightning and will not catch a spreading fire."),
        ("Steam", null, $"Cloud · {Sec(SteamTicks)}", $"Slows by {SteamSlowPct}%, conducts lightning, and leaves everything inside Soaked, the Flying included. Condenses to Wet ground."),
        ("Burning", School.Flame, $"Body state · {Sec(BurnTicks)}", $"{BurnDamage} damage every {Sec(BurnEvery)}, less Armor. Each tick it jumps, one point weaker, to dry bodies within {Tiles(BurnSpread)} tiles."),
        ("Ember", School.Flame, $"Ground state · {Sec(EmberTicks)}", "Leaves every grounded body that crosses it Burning."),
        ("Charged", School.Storm, $"Body state · {Sec(ChargedTicks)}", "Left on everything lightning strikes. A charged body conducts, so the next bolt arcs through it."),
        ("Chilled", School.Frost, $"Body state · {Sec(ChillTicks)}", $"Each stack slows by {ChillSlowPct}%; the third turns to Frozen. Fire clears it."),
        ("Frozen", School.Frost, $"Body state · {Sec(FreezeTicks)}", "Cannot move, cannot be dragged, and conducts nothing."),
        ("Ice", School.Frost, $"Ground state · {Sec(IceTicks)}", "In time it turns back to Wet. Reflects light, and bodies washed across it slide three times as far."),
        ("Ironclad", School.Iron, $"Body state · {Sec(IroncladTicks)}", "Embedded iron conducts lightning and reflects light."),
        ("Sundered", School.Iron, "Body state · permanent", "Armor stripped for good."),
        ("Iron Spike", School.Iron, $"Ground state · {Sec(SpikeTicks)}", "A standing spike that conducts lightning and reflects light."),
        ("Mire", School.Blight, $"Ground state · {Sec(MireTicks)}", $"Slows by {MireSlowPct}% and leaves every grounded body that crosses it Blighted."),
        ("Blighted", School.Blight, $"Body state · {Sec(BlightTicks)}", $"1 damage every {Sec(BlightEvery)} that ignores Armor, and {BlightCorrode} less Armor while it lasts."),
        ("Grounded", School.Force, $"Body state · {Sec(GroundTicks)}", "A Flying foe dragged down to where ground states reach it."),
        ("Bound", School.Link, $"Body state · {Sec(BondTicks)}", "Whatever spell touches one bound body touches every body tied to it."),
        ("Dilated", School.Time, $"Body state · {Sec(DilateTicks)}", "Moves at half speed, and every other state on it counts down at half speed: twice as long, never forever."),
        ("Echoed", School.Time, "Body state · until spent", $"The next reaction to hurt this body strikes it again {Sec(EchoTicks)} later."),
        ("Illuminated", School.Astral, "Body state", $"One stack for each beam hit, up to {LumMax}, where the beam deals triple. They fade after {Sec(LumTicks)} out of the light."),
        ("Pitch", School.Flame, "Ground state · until lit", "A dry, black fuse painted on the road. Fire anywhere on it sets off Flashfire down all of it."),
        ("Miasma", School.Blight, $"Cloud · {Sec(MiasmaTicks)}", "A rotting fog that leaves everything inside Blighted, the Flying too. Force blows it about; fire detonates it."),
        ("Caltrops", School.Iron, $"Ground state · {Sec(CaltropTicks)}", "Iron scattered on the road: every grounded foe that steps in walks out Ironclad."),
        ("Prism", School.Frost, $"Ground state · {Sec(IceTicks)}", "Standing ice shards that reflect light like Ice."),
        ("Entombed", School.Frost, $"Body state · {Sec(TombTicks)}", "Frozen solid into a block of ice that blocks the road behind it."),
        ("Stasis", School.Time, $"Body state · {Sec(StasisTicks)}", "Held still; every hit it takes is stored and lands as one when it ends."),
        ("Anchored", School.Time, $"Body state · {Sec(AnchorTicks)}", "Will snap back to where its Anchor was dropped."),
        ("Putrid", School.Blight, $"Body state · {Sec(RotTicks)}", $"Burning and Blighted tick {RotRate} times as fast."),
    ];

    static readonly (string Name, string Sub, string Text)[] Rules =
    [
        ("Pedestal", $"Tower base · {PedestalCost} gold", "Holds a Carrier, an optional Infusion and two Support sockets. Between waves everything on it sells for a full refund."),
        ("Carrier", "Spellcraft", "The first spell on a Pedestal. It sets the shape, reach and cast speed, and its Essence lands first. Unless it says otherwise, a spell aims at the foe in reach nearest the gate."),
        ("Infusion", "Spellcraft", $"A second spell on the same Pedestal, riding the Carrier's shape. The same spell twice is Mastery; another of the same school is Resonance; one of another school lands its school's Essence straight after the Carrier's, both at {HybridPotency}% Potency and {HybridCooldownPct - 100}% slower, and never striking harder per second than the Infusion would alone."),
        ("Resonance", "Spellcraft", "Two different spells of one school on a Pedestal. Full Potency, no slower: the Carrier's shape also carries what the Infusion adds."),
        ("Essence", "Spellcraft", "What a spell leaves behind: a state on a body, on the ground, or in the air. States meeting each other are what set off the laws of the Grimoire."),
        ("Mastery", "Spellcraft", "The same spell as both Carrier and Infusion. Keeps full Potency and adds a behaviour only that spell has."),
        ("Direct", "Spellcraft", "A cast a Pedestal makes when its cooldown comes round. Only a Direct cast can be mirrored, echoed, recorded or relayed."),
        ("Derived", "Spellcraft", "A cast or blow made by another: a mirror, an echo, a replay, a relay, a death. A reflection cannot cast a second reflection."),
        ("Potency", "Spellcraft", "Scales a spell's damage, its burns and its blasts. 100% unless an Infusion or a Support changes it."),
        ("Support", "Spellcraft", "A modifier socketed beside the spells. Two to a Pedestal, never the same one twice."),
        ("Armor", "Foe trait", "Taken off every hit, down to a minimum of 1. A rain of small hits bounces; one heavy hit does not."),
        ("Ward", "Foe trait", $"Swallows one hit whole, then takes {Sec(WardTicks)} to return. Cheap fast hits strip it for the heavy one."),
        ("Flying", "Foe trait", "Ground states cannot touch it. Every spell still can, and so can Steam."),
        ("Heavy", "Foe trait", "Pulls and pushes move it only a fraction as far."),
        ("Stone Wall", $"Apparatus · {WallCost} gold", "Blocks a path tile so foes must walk around it. One way to the gate must stay open."),
        ("Copper Conduit", $"Apparatus · {ConduitCost} gold", "A path tile that always conducts lightning, joining puddles across dry ground, and anchors a Static Cage."),
        ("Effigy", "Quarry Effigy", "A stone doll bound to a foe. Spells strike it as if it were that foe."),
    ];

    public static readonly Term[] Terms =
    [
        .. Reactions.Select((r, i) => new Term(Kind.Law, r.Name, r.Recipe, r.Text, i)),
        .. Schools.Select((s, i) => new Term(Kind.School, s.Name, s.Art,
            $"{s.Essence}.\nSpells: {string.Join(", ", SpellsOf((School)i).Select(x => x.Def().Name))}.", i, (School)i)),
        .. Spells.Select((s, i) => new Term(Kind.Spell, s.Name, $"{((Spell)i).SchoolOf()} · {s.Verb} · {s.Cost} gold",
            $"{s.Text}\n{(s.Damage > 0 ? $"{s.Damage} damage" : "No damage")}, every {Sec(s.Cooldown)}{(s.Range > 0 ? $", {Tiles(s.Range)} tiles" : "")}.\nMastery, {s.Mastery}: {s.MasteryText}.\nResonance: {s.Rider}.", i, ((Spell)i).SchoolOf())),
        .. States.Select((s, i) => new Term(Kind.State, s.Name, s.Sub, s.Text, i, s.Tint)),
        .. Supports.Select((s, i) => new Term(Kind.Support, s.Name, $"Support · {s.Cost} gold", s.Text, i)),
        .. Enemies.Values.Select((e, i) => new Term(Kind.Foe, e.Name, $"{e.Hp} life · {(e.Armor > 0 ? $"Armor {e.Armor} · " : "")}{e.Speed * Tps / (double)Tile:0.#} tiles/s",
            $"{e.Rule} Costs {e.Lives} {(e.Lives == 1 ? "life" : "lives")} at the gate.", i)),
        .. Rules.Select((r, i) => new Term(Kind.Rule, r.Name, r.Sub, r.Text, i)),
    ];
    public static readonly Dictionary<string, Term> Glossary = Terms.ToDictionary(t => t.Name);
}
