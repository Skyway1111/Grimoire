using System.Collections.Generic;
using System.Linq;
using Godot;
using Grimoire;

/// Enemy sprites, facing right, two walk frames each (frame B swaps the leg rows). Flip for left.
public static class Sprites
{
    static readonly Color K = Pal.Ink;

    static readonly Dictionary<string, (string[] Body, string[] LegsA, string[] LegsB, Dictionary<char, Color> Pal)> Defs = new()
    {
        ["hollow"] = ([
            "...kkkk...",
            "..kWWWWk..",
            "..kWWkek..",
            "..kWWWWk..",
            "...kgWgk..",
            "..kkCCkk.k",
            ".kCCCCCCkS",
            ".kCcCCCwkS",
            ".kCcCCCkkS",
            "..kCcCCk.k",
            "..kCCcCk..",
        ], [
            "..kgkkgk..",
            "..kg..kg..",
            "..kk..kk..",
        ], [
            "...kgkgk..",
            "...kgkgk..",
            "...kkkkk..",
        ], new() { ['W'] = new("f0ece0"), ['w'] = new("c4beb0"), ['g'] = new("8e897e"), ['e'] = new("ff5a3a"),
                   ['C'] = new("5a6c8e"), ['c'] = new("3c4866"), ['S'] = new("e0e8f4") }),

        ["juggernaut"] = ([
            "...k......k...",
            "..kSk....kSk..",
            "..kSSkkkkSSk..",
            "...kSSSSSSk...",
            "...kSSSSSSSk..",
            "...kSkkeekkk..",
            "...kSSSSSSSk..",
            "..kkSsSSSsSkk.",
            ".kSSkSSSSSkSSk",
            ".kSsksSSSskssk",
            ".kSskSSSSSksSk",
            ".kkkksSSSskkkk",
            "....kSssSSk...",
        ], [
            "...kSSkkSSk...",
            "...kSk..kSk...",
            "..kkkk..kkkk..",
        ], [
            "....kSSSSk....",
            "....kSkkSk....",
            "....kkkkkk....",
        ], new() { ['S'] = new("b4bccc"), ['s'] = new("6c7486"), ['e'] = new("ff4a2a") }),

        ["wisp"] = ([
            "...kkkk...",
            "..kWWWWk..",
            ".kWWWWWWk.",
            ".kWkWWkWk.",
            ".kWWWWWWk.",
            ".kwWWWWwk.",
            "..kwWWwk..",
            "..kwwwwk..",
            "...kwwk...",
            "....kwk...",
            ".....kk...",
        ], [], [], new() { ['W'] = new("c8f4ff"), ['w'] = new("6ab8d8") }),

        ["warden"] = ([
            "....kkk....",
            "...kHHHk...",
            "..kHHHHHk.k",
            "..kHkeekkkY",
            "..kHHkkHk.k",
            "..kRRRRRk.k",
            ".kRRrRRRRkk",
            ".kRrRRRRRkk",
            ".kRrRRRrRkk",
            ".kRRrRRrRk.",
            ".kRRrRRrRk.",
        ], [
            ".kRRrkRrRk.",
            "..kkk.kkk..",
        ], [
            ".kRRrRkrRk.",
            "..kkkkkk...",
        ], new() { ['H'] = new("7a68b0"), ['R'] = new("5e4c94"), ['r'] = new("44366e"), ['e'] = new("ffd27a"), ['Y'] = new("ffe14d") }),

        ["tideborn"] = ([
            "...kkkk....",
            "..kTTTTk...",
            ".kTTkTekk..",
            ".kTTTTTTk..",
            "..kTTTTk...",
            ".kttTTTTk..",
            "kTtTTTTTTk.",
            "kTtTTTTtTk.",
            "kTttTTTtTk.",
            ".kTtTTTTk..",
            ".kTTtTTTk..",
        ], [
            ".kTTkkTTk..",
            ".kTk..kTk..",
            ".kkk..kkk..",
        ], [
            "..kTTTTk...",
            "..kTkkTk...",
            "..kkkkkk...",
        ], new() { ['T'] = new("2fb8b0"), ['t'] = new("1a7a80"), ['e'] = new("e0fff8") }),

        ["king"] = ([
            "....k.k.k.k.....",
            "...kYkYkYkYk....",
            "...kYYYYYYYk....",
            "...kSSSSSSSk....",
            "...kSkkeekkk....",
            "...kSSSSSSSk....",
            "..kPkSSSSSkPk...",
            ".kPPSSsSSsSSPk..",
            "kPPSSkSSSSkSSPk.",
            "kPPSsksSSskssPk.",
            "kPPSskSSSSksSPk.",
            "kPPkkksSSskkkPk.",
            "kPPPPkSssSkPPPk.",
            "kPPPPkSSSSkPPPk.",
            ".kPPPkSSSSkPPk..",
        ], [
            "....kSSkkSSk....",
            "....kSk..kSk....",
            "...kkkk..kkkk...",
        ], [
            ".....kSSSSk.....",
            ".....kSkkSk.....",
            ".....kkkkkk.....",
        ], new() { ['S'] = new("8a92a4"), ['s'] = new("565c6c"), ['e'] = new("d070ff"), ['Y'] = new("f0c850"), ['P'] = new("7a2a8e") }),
    };

    static readonly Dictionary<string, Texture2D[]> cache = [];

    public static Texture2D[] Of(EnemyDef d)
    {
        if (cache.TryGetValue(d.Key, out var t)) return t;
        var (body, a, b, pal) = Defs[d.Key];
        pal = new(pal) { ['k'] = K };
        Texture2D Make(string[] legs) => Pix.Ascii([.. body, .. legs], pal).Tex();
        return cache[d.Key] = a.Length == 0 ? [Make([]), Make([])] : [Make(a), Make(b)];
    }
}
