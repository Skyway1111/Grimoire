namespace Grimoire;

public enum School { Flame, Tide, Storm, Frost, Iron, Blight, Force, Link, Time, Astral }
public enum Delivery { Cone, Lob, Bolt, Nova, Spike, Vial, Well, Tether, Sigil, Beam }
public enum Support { Rapid, Overcharge, Amplify, Lingering, Split, Trigger }
public enum Reaction { Conduct, Steam, FlashFreeze, Melt, Thaw, Quench, Shatter, RedHot, Detonate, Dilute, Magnetize, Refract, Scatter, Mirror, Echo }

public sealed record SchoolDef(string Name, string Art, string Mastery, Delivery Delivery, int Range, int Cooldown, int Damage, int Cost,
    string Verb, string Essence, string MasteryText, string Lore);
public sealed record SupportDef(string Name, int Cost, string Text);
public sealed record ReactionDef(string Name, School A, School B, string Recipe, string Text);
public sealed record EnemyDef(string Key, string Name, int Hp, int Speed, int Armor, int Mass, int Lives, bool Flying, bool Ward, bool Tidebearer, string Rule);

/// Every tuning number and every line of game text. Distances in milli-tiles, durations in ticks, speeds in milli-tiles per tick.
public static class Content
{
    public const int Tps = 20, Tile = 1000;

    public static readonly SchoolDef[] Schools =
    [
        new("Flame", "Pyromancy", "Wildfire", Delivery.Cone, 2000, 14, 5, 30, "Close sweeping cone", "Burning: damage over time that spreads on contact",
            "Leaves Ember Ground that ignites whatever walks it", "Born in siege kilns; fire remembers everything it consumes."),
        new("Tide", "Hydromancy", "Deluge", Delivery.Lob, 4000, 30, 0, 20, "Lobbed splash", "Wet: soaks bodies and ground. Deals no damage",
            "Floods a wide cross and washes foes backward", "Tide-callers never strike a foe; they drown the ground beneath them."),
        new("Storm", "Tempest", "Superconductor", Delivery.Bolt, 4500, 18, 12, 35, "Instant bolt", "Charged: lightning floods through water, steam, and iron",
            "Arcs leap dry gaps and reach twice as far", "Stolen by lightning-catchers who nailed copper into mountain peaks."),
        new("Frost", "Cryomancy", "Permafrost", Delivery.Nova, 2000, 32, 3, 30, "Radial nova", "Chill stacks into Frozen; freezes Wet bodies and water at once",
            "Freezes on the first touch; ice never melts", "The art of stopping motion until stone itself shatters like glass."),
        new("Iron", "Ferromancy", "Crucible", Delivery.Spike, 3500, 44, 26, 40, "Slow heavy spike", "Sundered and Ironclad: strips armor, embeds conductive iron",
            "Ignores armor and leaves a standing Iron Spike", "Forge-wrights who realized metal obeys lightning, heat, and gravity alike."),
        new("Blight", "Entropy", "Ruin Mire", Delivery.Vial, 4000, 36, 0, 25, "Seeping vial along the path", "Mire: slows, corrodes armor, and is volatile near fire",
            "Mire never dries and corrosion is permanent", "Alchemists who bottled the slow rot of fallen empires."),
        new("Force", "Gravitation", "Event Horizon", Delivery.Well, 3500, 50, 8, 35, "Singularity well", "Displaced: drags foes together, then crushes the cluster",
            "A far wider well that crushes twice as hard", "Stargazers who learned weight is just a suggestion."),
        new("Link", "Sympathy", "Web of Fate", Delivery.Tether, 3500, 40, 0, 25, "Chaining tether", "Bound: any spell that touches one touches them all",
            "Binds five at once for twice as long", "Two stones cut from one quarry still bleed when the other is struck."),
        new("Time", "Chronomancy", "Temporal Loop", Delivery.Sigil, 4000, 48, 0, 30, "Delayed sigil", "Dilated and Echoed: slows, pauses every state, repeats the next reaction",
            "Echoes twice and dilates twice as long", "Clockmakers who pinned seconds to the floor like insects."),
        new("Astral", "Astral Light", "Solar Lance", Delivery.Beam, 4000, 8, 4, 45, "Continuous beam", "Illuminated: each hit burns brighter, up to triple",
            "Pierces every foe along the beam", "Prism-monks who bent starlight down narrow stone corridors."),
    ];
    public static SchoolDef Def(this School s) => Schools[(int)s];
    public static readonly School[] AllSchools = Enum.GetValues<School>();

    public static readonly SupportDef[] Supports =
    [
        new("Rapid", 25, "Casts twice as fast at half potency."),
        new("Overcharge", 25, "Two and a half times the potency, half the cast speed."),
        new("Amplify", 20, "One more tile of area. Casts a little slower."),
        new("Lingering", 15, "Every mark it leaves lasts twice as long."),
        new("Split", 30, "Strikes two more targets. Aimed spells only."),
        new("Trigger", 20, "Holds its cast until a reaction erupts nearby, then fires quicker."),
    ];
    public static SupportDef Def(this Support s) => Supports[(int)s];

    public static readonly ReactionDef[] Reactions =
    [
        new("Conduct", School.Tide, School.Storm, "Wet + Storm", "Lightning floods through water, steam, iron, and every soaked body it touches."),
        new("Steam", School.Tide, School.Flame, "Wet + Flame", "Fire on water boils into a cloud that slows, soaks, and carries lightning."),
        new("Flash Freeze", School.Tide, School.Frost, "Wet + Frost", "Soaked bodies freeze solid at once; puddles become ice."),
        new("Melt", School.Frost, School.Flame, "Ice + Flame", "Fire turns ice back into water."),
        new("Thaw", School.Frost, School.Flame, "Frozen + Flame", "Fire frees the frozen and leaves them soaked."),
        new("Quench", School.Flame, School.Frost, "Burning + Frost", "Frost snuffs burning bodies and embers."),
        new("Shatter", School.Frost, School.Iron, "Frozen + Iron", "A heavy blow bursts a frozen body into armor-piercing shrapnel."),
        new("Red-Hot", School.Iron, School.Flame, "Ironclad + Flame", "Embedded iron glows; its burn doubles and ignores armor."),
        new("Detonate", School.Blight, School.Flame, "Mire + Flame", "Volatile rot explodes, breaking armor all around."),
        new("Dilute", School.Blight, School.Tide, "Mire + Tide", "Water washes the mire outward across the ground."),
        new("Magnetize", School.Iron, School.Force, "Ironclad + Force", "Gravity seizes iron twice as hard, heedless of weight."),
        new("Refract", School.Frost, School.Astral, "Ice / Iron + Astral", "Light glances off ice and iron into a second foe."),
        new("Scatter", School.Tide, School.Astral, "Steam + Astral", "A beam in steam sprays searing light through the whole cloud."),
        new("Mirror", School.Link, School.Storm, "Bound + any spell", "Strike one bound body and every body bound to it is struck."),
        new("Echo", School.Time, School.Iron, "Echoed + reaction", "The next reaction on an echoed body happens again a moment later."),
    ];
    public static ReactionDef Def(this Reaction r) => Reactions[(int)r];

    public static readonly Dictionary<string, EnemyDef> Enemies = new EnemyDef[]
    {
        new("hollow",     "Hollow",       50, 70, 0, 1,  1, false, false, false, "Frail, fast, and many."),
        new("juggernaut", "Juggernaut",  320, 24, 4, 2,  3, false, false, false, "Plate takes 4 off every hit. Heavy: resists pulls and pushes."),
        new("wisp",       "Wisp",         65, 60, 0, 1,  1, true,  false, false, "Flies: ground marks can't touch it unless Force drags it down."),
        new("warden",     "Warden",      140, 40, 1, 1,  2, false, true,  false, "Its ward swallows one hit every three seconds."),
        new("tideborn",   "Tideborn",    180, 36, 0, 1,  2, false, false, true,  "Always soaked, and leaves water wherever it walks."),
        new("king",       "Hollow King", 3200, 18, 6, 4, 10, false, true,  false, "Crowned in plate and ward. Too heavy for any well to hold."),
    }.ToDictionary(e => e.Key);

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

    public static string Sec(int ticks) => $"{ticks / (double)Tps:0.0}s";
    public static string Tiles(int milli) => $"{milli / (double)Tile:0.#}";
}
