using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

/// What persists between sessions: discovered laws and each level's best result.
public static class Save
{
    public sealed class Best
    {
        public int Gold { get; set; } = int.MaxValue;
        public int Ticks { get; set; } = int.MaxValue;
        public int Footprint { get; set; } = int.MaxValue;
        public int Lives { get; set; }
    }
    public sealed class Data
    {
        public HashSet<string> Discovered { get; set; } = [];
        public Dictionary<string, Best> Best { get; set; } = [];
        public bool Muted { get; set; }
    }

    static string FilePath => ProjectSettings.GlobalizePath("user://save.json");
    public static Data D = Load();

    static Data Load()
    {
        try { return File.Exists(FilePath) ? JsonSerializer.Deserialize<Data>(File.ReadAllText(FilePath)) ?? new() : new(); }
        catch { return new(); }
    }

    public static void Write() => File.WriteAllText(FilePath, JsonSerializer.Serialize(D));
}
