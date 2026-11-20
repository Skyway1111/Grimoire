namespace Grimoire;

public enum School { Flame, Tide, Storm, Frost }
public enum Delivery { Cone, Lob, Bolt, Nova }
public enum Reaction { Conduct, Steam, FlashFreeze, Melt, Thaw, Quench }

public sealed record SchoolDef(string Name, string Mastery, Delivery Delivery, int Range, int Cooldown, int Damage, int Cost);
public sealed record EnemyDef(string Name, int Hp, int Speed, int Armor, int Mass);

/// Every tuning number. Distances in milli-tiles, durations in ticks, speeds in milli-tiles per tick.
public static class Content
{
    public const int Tps = 20, Tile = 1000;

    public static readonly SchoolDef[] Schools =
    [
        new("Flame", "Wildfire",       Delivery.Cone, 2000, 14,  5, 30),
        new("Tide",  "Deluge",         Delivery.Lob,  4000, 30,  0, 20),
        new("Storm", "Superconductor", Delivery.Bolt, 4500, 18, 12, 35),
        new("Frost", "Permafrost",     Delivery.Nova, 2000, 32,  3, 30),
    ];
    public static SchoolDef Def(this School s) => Schools[(int)s];

    public static readonly Dictionary<string, EnemyDef> Enemies = new()
    {
        ["swarmer"]    = new("Swarmer",     40, 70, 0, 1),
        ["juggernaut"] = new("Juggernaut", 260, 24, 4, 2),
    };

    public const int PedestalCost = 40, WallCost = 10, ConduitCost = 15;
    public const int HybridPotency = 75, HybridCooldownPct = 125;
    public const int WetTicks = 160, CondenseTicks = 60, IceTicks = 160, EmberTicks = 100, SteamTicks = 60, SoakTicks = 60;
    public const int BurnTicks = 60, BurnEvery = 10, BurnDamage = 3, BurnSpread = 700;
    public const int ChargedTicks = 30, ArcReach = 1000;
    public const int ChillTicks = 60, ChillSlowPct = 20, ChillToFreeze = 3, FreezeTicks = 30;
    public const int SteamSlowPct = 30, LobTicks = 10, ConeCosSqPct = 60;
    public const int MaxTicks = Tps * 60 * 10;

    public static string Sec(int ticks) => $"{ticks / (double)Tps:0.0}s";

    public static readonly string[] Lore =
    [
        "Conduct: Storm floods through water, steam, conduits, and soaked or charged bodies.",
        "Steam: Flame meets water. The cloud slows, soaks, and carries lightning.",
        "Flash Freeze: Frost on water. Soaked bodies freeze solid; puddles become ice.",
        "Melt: Flame turns ice back to water.",
        "Thaw: Flame frees the frozen and leaves them soaked.",
        "Quench: Frost snuffs burning bodies and embers.",
    ];
}
