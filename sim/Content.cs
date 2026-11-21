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
public enum Delivery { Cone, Lob, Bolt, Nova, Spike, Vial, Well, Tether, Sigil, Beam }
public enum Support { Rapid, Overcharge, Amplify, Lingering, Split, Trigger }
public enum Reaction { Conduct, Boil, FlashFreeze, Melt, Thaw, Quench, Shatter, RedHot, Detonate, Dilute, Magnetize, Refract, Scatter, Mirror, Echo }
public enum Kind { Law, School, State, Support, Foe, Rule }

public sealed record SchoolDef(string Name, string Art, string Mastery, Delivery Delivery, int Range, int Cooldown, int Damage, int Cost,
    string Verb, string Essence, string MasteryText, string Lore);
public sealed record SupportDef(string Name, int Cost, string Text);
/// B is null when the second half of the recipe is anything at all.
public sealed record ReactionDef(string Name, School A, School? B, string Recipe, string Text);
public sealed record EnemyDef(string Key, string Name, int Hp, int Speed, int Armor, int Mass, int Lives, bool Flying, bool Ward, bool Tidebearer, string Rule);
/// One glossary entry: Sub is its one-line caption. Index is its place in the array its Kind comes from; Tint is the school a state belongs to.
public sealed record Term(Kind Kind, string Name, string Sub, string Text, int Index = 0, School? Tint = null);

/// Every tuning number and every line of game text. Distances in milli-tiles, durations in ticks, speeds in milli-tiles per tick.
/// A capitalised game word in any text is a glossary Term: the front end links it wherever it appears.
public static class Content
{
    public const int Tps = 20, Tile = 1000;

    public const int PedestalCost = 40, WallCost = 10, ConduitCost = 15, Lives = 20;
    public const int HybridPotency = 75, HybridCooldownPct = 125;
    public const int WetTicks = 160, CondenseTicks = 60, IceTicks = 160, EmberTicks = 100, SteamTicks = 60, SoakTicks = 60;
    public const int BurnTicks = 60, BurnEvery = 10, BurnDamage = 3, BurnSpread = 700;
    public const int ChargedTicks = 30, ArcReach = 1000;
    public const int ChillTicks = 60, ChillSlowPct = 20, ChillToFreeze = 3, FreezeTicks = 30;
    public const int SteamSlowPct = 30, LobTicks = 10, ConeCosSqPct = 60;
    public const int SunderPerHit = 2, IroncladTicks = 120, ShatterPct = 300, ShrapnelReach = 1200;
    public const int MireTicks = 200, MireSlowPct = 35, BlightTicks = 80, BlightEvery = 10, BlightCorrode = 2, DetonateDamage = 18, DetonateReach = 1300;
    public const int WellPull = 100, WellRadius = 1500, WellLifePct = 60, ImpactPer = 4, ImpactMax = 5, ImpactReach = 800, GroundTicks = 60, Fling = 600;
    public const int BondTicks = 100, BondReach = 2000, BondLinks = 3;
    public const int SigilTicks = 16, SigilRadius = 1500, DilateTicks = 60, DilateSlowPct = 50, EchoTicks = 30;
    public const int LumMax = 16, LumTicks = 30, LumRampPct = 200, RefractReach = 2500, ScatterReach = 1500, LanceWidth = 450;
    public const int WardTicks = 60, TriggerReach = 2500, TriggerCdPct = 60, AmplifyCdPct = 125, SpikeTicks = 240;
    public const int MaxTicks = Tps * 60 * 10;

    public static string Sec(int ticks) => $"{ticks / (double)Tps:0.#} s";
    public static string Tiles(int milli) => $"{milli / (double)Tile:0.#}";

    public static readonly SchoolDef[] Schools =
    [
        new("Flame", "Pyromancy", "Wildfire", Delivery.Cone, 2000, 14, 5, 30, "Sweeping cone",
            $"Burning: {BurnDamage} damage every {Sec(BurnEvery)} for {Sec(BurnTicks)}, and it spreads to dry bodies within {Tiles(BurnSpread)} tiles",
            $"The cone leaves Ember ground for {Sec(EmberTicks)}", "Born in siege kilns; fire remembers everything it consumes."),
        new("Tide", "Hydromancy", "Deluge", Delivery.Lob, 4000, 30, 0, 20, "Lobbed splash",
            $"Wet: floods a cross of tiles for {Sec(WetTicks)} and leaves bodies Soaked for {Sec(SoakTicks)}. Deals no damage",
            "Floods a cross twice as long and washes foes a tile back, three across Ice", "Tide-callers never strike a foe; they drown the ground beneath them."),
        new("Storm", "Tempest", "Superconductor", Delivery.Bolt, 4500, 18, 12, 35, "Instant bolt",
            $"Charged: the bolt floods through Wet ground, Steam and iron, and arcs between Soaked, Charged and Ironclad bodies within {Tiles(ArcReach)} tile. All it strikes stay Charged for {Sec(ChargedTicks)}",
            "Arcs reach twice as far and leap one dry tile", "Stolen by lightning-catchers who nailed copper into mountain peaks."),
        new("Frost", "Cryomancy", "Permafrost", Delivery.Nova, 2000, 32, 3, 30, "Radial nova",
            $"Chilled: each pulse slows by {ChillSlowPct}%, and the third leaves the body Frozen for {Sec(FreezeTicks)}. Soaked bodies freeze at once; Wet ground turns to Ice",
            "Freezes on the first touch, and its Ice never melts", "The art of stopping motion until stone itself shatters like glass."),
        new("Iron", "Ferromancy", "Crucible", Delivery.Spike, 3500, 44, 26, 40, "Slow, heavy spike",
            $"Sundered and Ironclad: strikes every body on the tile, strips {SunderPerHit} Armor for good and embeds iron for {Sec(IroncladTicks)}",
            $"Ignores Armor and leaves an Iron Spike standing for {Sec(SpikeTicks)}", "Forge-wrights who realized metal obeys lightning, heat, and gravity alike."),
        new("Blight", "Entropy", "Ruin Mire", Delivery.Vial, 4000, 36, 0, 25, "Seeping vial",
            $"Mire: coats three tiles of path for {Sec(MireTicks)} and leaves bodies Blighted for {Sec(BlightTicks)}. Volatile near fire",
            "Its Mire never dries, and each vial strips 1 Armor for good", "Alchemists who bottled the slow rot of fallen empires."),
        new("Force", "Gravitation", "Event Horizon", Delivery.Well, 3500, 50, 8, 35, "Singularity well",
            $"Displaced: a well {Tiles(WellRadius)} tiles wide drags foes along the path to its centre and leaves the Flying Grounded, then collapses, hitting harder for each body packed beside the victim (+{ImpactPer} each, up to {ImpactMax})",
            "A well one tile wider that crushes twice as hard", "Stargazers who learned weight is just a suggestion."),
        new("Link", "Sympathy", "Web of Fate", Delivery.Tether, 3500, 40, 0, 25, "Chaining tether",
            $"Bound: ties {BondLinks} foes, each within {Tiles(BondReach)} tiles of the last, for {Sec(BondTicks)}. Deals no damage",
            "Binds five at once for twice as long", "Two stones cut from one quarry still bleed when the other is struck."),
        new("Time", "Chronomancy", "Temporal Loop", Delivery.Sigil, 4000, 48, 0, 30, "Delayed sigil",
            $"Dilated and Echoed: a sigil that bursts after {Sec(SigilTicks)} across {Tiles(SigilRadius)} tiles. Deals no damage",
            "Echoes two reactions and dilates twice as long", "Clockmakers who pinned seconds to the floor like insects."),
        new("Astral", "Astral Light", "Solar Lance", Delivery.Beam, 4000, 8, 4, 45, "Continuous beam",
            $"Illuminated: every hit on the same foe burns brighter, up to triple after {LumMax} hits",
            "Pierces every foe along the beam", "Prism-monks who bent starlight down narrow stone corridors."),
    ];
    public static SchoolDef Def(this School s) => Schools[(int)s];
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
        new("Split", 30, "Strikes two more targets. Aimed spells only: not a cone, nova or well."),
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
        new("Detonate", School.Blight, School.Flame, "Mire + Flame", $"Fire meeting Mire or a Blighted body explodes: {DetonateDamage} damage through Armor to all within {Tiles(DetonateReach)} tiles, scaled by Potency, and {SunderPerHit} Armor stripped for good. The Mire burns down to Ember."),
        new("Dilute", School.Blight, School.Tide, "Mire + Tide", "Water washes Mire outward onto every neighbouring tile."),
        new("Magnetize", School.Iron, School.Force, "Ironclad + Force", "A well drags Ironclad bodies twice as hard, however Heavy they are."),
        new("Refract", School.Frost, School.Astral, "Ice / Iron + Astral", $"A beam that strikes a foe standing on Ice, on an Iron Spike, or Ironclad glances into the nearest other foe within {Tiles(RefractReach)} tiles."),
        new("Scatter", School.Tide, School.Astral, "Steam + Astral", $"A beam that strikes a foe in Steam sprays into every other foe in the cloud within {Tiles(ScatterReach)} tiles."),
        new("Mirror", School.Link, null, "Bound + any spell", "A spell that touches one Bound body touches every body tied to it, damage and Essence both."),
        new("Echo", School.Time, null, "Echoed + any law", $"Reaction damage dealt to an Echoed body strikes it again {Sec(EchoTicks)} later."),
    ];
    public static ReactionDef Def(this Reaction r) => Reactions[(int)r];

    public static readonly Dictionary<string, EnemyDef> Enemies = new EnemyDef[]
    {
        new("hollow",     "Hollow",       50, 70, 0, 1,  1, false, false, false, "Frail, fast, and many."),
        new("juggernaut", "Juggernaut",  320, 24, 4, 2,  3, false, false, false, "Plated in Armor, and Heavy."),
        new("wisp",       "Wisp",         65, 60, 0, 1,  1, true,  false, false, "Flying, until Force drags it down."),
        new("warden",     "Warden",      140, 40, 1, 1,  2, false, true,  false, "Carries a Ward and a little Armor."),
        new("tideborn",   "Tideborn",    180, 36, 0, 1,  2, false, false, true,  "Always Soaked, and leaves Wet ground wherever it walks."),
        new("king",       "Hollow King", 3200, 18, 6, 4, 10, false, true,  false, "Armor and a Ward, and too Heavy for any well to hold."),
    }.ToDictionary(e => e.Key);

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
        ("Dilated", School.Time, $"Body state · {Sec(DilateTicks)}", "Moves at half speed while every other state on it stops counting down."),
        ("Echoed", School.Time, "Body state · until spent", $"The next reaction to hurt this body strikes it again {Sec(EchoTicks)} later."),
        ("Illuminated", School.Astral, "Body state", $"One stack for each beam hit, up to {LumMax}, where the beam deals triple. They fade after {Sec(LumTicks)} out of the light."),
    ];

    static readonly (string Name, string Sub, string Text)[] Rules =
    [
        ("Pedestal", $"Tower base · {PedestalCost} gold", "Holds a Carrier, an optional Infusion and two Support sockets. Between waves everything on it sells for a full refund."),
        ("Carrier", "Spellcraft", "The first school on a Pedestal. It sets the spell's shape, range and cast speed, and its Essence lands first. Every spell aims at the foe in range nearest the gate."),
        ("Infusion", "Spellcraft", $"A second school on the same Pedestal. It rides the Carrier's shape and lands its Essence straight after. Both then work at {HybridPotency}% Potency and cast {HybridCooldownPct - 100}% slower. The same school twice is Mastery instead."),
        ("Essence", "Spellcraft", "What a spell leaves behind: a state on a body, on the ground, or in the air. States meeting each other are what set off the laws of the Grimoire."),
        ("Mastery", "Spellcraft", "The same school as both Carrier and Infusion. Keeps full Potency and adds a behaviour only that school has."),
        ("Potency", "Spellcraft", "Scales a spell's damage, its burns and its blasts. 100% unless an Infusion or a Support changes it."),
        ("Support", "Spellcraft", "A modifier socketed beside the spells. Two to a Pedestal, never the same one twice."),
        ("Armor", "Foe trait", "Taken off every hit, down to a minimum of 1. A rain of small hits bounces; one heavy hit does not."),
        ("Ward", "Foe trait", $"Swallows one hit whole, then takes {Sec(WardTicks)} to return. Cheap fast hits strip it for the heavy one."),
        ("Flying", "Foe trait", "Ground states cannot touch it. Every spell still can, and so can Steam."),
        ("Heavy", "Foe trait", "Pulls and pushes move it only a fraction as far."),
        ("Stone Wall", $"Apparatus · {WallCost} gold", "Blocks a path tile so foes must walk around it. One way to the gate must stay open."),
        ("Copper Conduit", $"Apparatus · {ConduitCost} gold", "A path tile that always conducts lightning, joining puddles across dry ground."),
    ];

    public static readonly Term[] Terms =
    [
        .. Reactions.Select((r, i) => new Term(Kind.Law, r.Name, r.Recipe, r.Text, i)),
        .. Schools.Select((s, i) => new Term(Kind.School, s.Name, $"{s.Art} · {s.Cost} gold",
            $"{s.Verb}: {(s.Damage > 0 ? $"{s.Damage} damage" : "no damage")}, every {Sec(s.Cooldown)}, {Tiles(s.Range)} tiles.\n{s.Essence}.\nMastery, {s.Mastery}: {s.MasteryText}.", i, (School)i)),
        .. States.Select((s, i) => new Term(Kind.State, s.Name, s.Sub, s.Text, i, s.Tint)),
        .. Supports.Select((s, i) => new Term(Kind.Support, s.Name, $"Support · {s.Cost} gold", s.Text, i)),
        .. Enemies.Values.Select((e, i) => new Term(Kind.Foe, e.Name, $"{e.Hp} life · {(e.Armor > 0 ? $"Armor {e.Armor} · " : "")}{e.Speed * Tps / (double)Tile:0.#} tiles/s",
            $"{e.Rule} Costs {e.Lives} {(e.Lives == 1 ? "life" : "lives")} at the gate.", i)),
        .. Rules.Select((r, i) => new Term(Kind.Rule, r.Name, r.Sub, r.Text, i)),
    ];
    public static readonly Dictionary<string, Term> Glossary = Terms.ToDictionary(t => t.Name);
}
