using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

/// Procedural audio: every effect and the ambient loop are synthesized at startup. Usage: Sfx.Play("cast_storm").
public partial class Sfx : Node
{
    const int Voices = 24, PerId = 4;
    const ulong GapMs = 40;
    const float MusicDb = -14;

    static Sfx? inst;
    static bool musicOn;
    readonly Dictionary<string, AudioStreamWav> streams = [];
    readonly Dictionary<string, ulong> lastStart = [];
    readonly AudioStreamPlayer[] pool = new AudioStreamPlayer[Voices];
    readonly string?[] owner = new string?[Voices];
    readonly ulong[] started = new ulong[Voices];
    readonly AudioStreamPlayer music = new() { VolumeDb = -80 };
    Task<float[]> musicGen = null!;
    float musicGain;

    public static bool Muted { get => AudioServer.IsBusMute(0); set => AudioServer.SetBusMute(0, value); }
    public static void Music(bool on) => musicOn = on;

    public override void _Ready()
    {
        inst = this;
        musicGen = Task.Run(SfxSynth.Music);
        foreach (var (id, pcm) in SfxSynth.Build()) streams[id] = Wav(pcm, false);
        for (int i = 0; i < Voices; i++) AddChild(pool[i] = new AudioStreamPlayer());
        AddChild(music);
        if (AudioServer.GetBusEffectCount(0) == 0) AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -0.5f });
    }

    public override void _ExitTree() { if (inst == this) inst = null; }

    public override void _Process(double delta)
    {
        if (music.Stream == null)
        {
            if (!musicGen.IsCompleted) return;
            music.Stream = Wav(musicGen.Result, true);
        }
        musicGain = Mathf.MoveToward(musicGain, musicOn ? 1 : 0, (float)delta);
        music.VolumeDb = MusicDb + Mathf.LinearToDb(Mathf.Max(musicGain, 1e-4f));
        music.StreamPaused = musicGain == 0;
        if (musicGain > 0 && !music.Playing) music.Play();
    }

    public static void Play(string id, float volumeDb = 0, float pitch = 1)
    {
        if (inst is not { } s || !s.streams.TryGetValue(id, out var wav)) return;
        ulong now = Time.GetTicksMsec();
        if (s.lastStart.TryGetValue(id, out var last) && now - last < GapMs) return;
        s.lastStart[id] = now;
        int free = -1, oldest = 0, same = 0, oldestSame = -1;
        for (int i = 0; i < Voices; i++)
        {
            if (!s.pool[i].Playing) { if (free < 0) free = i; continue; }
            if (s.started[i] < s.started[oldest]) oldest = i;
            if (s.owner[i] != id) continue;
            same++;
            if (oldestSame < 0 || s.started[i] < s.started[oldestSame]) oldestSame = i;
        }
        int v = same >= PerId ? oldestSame : free >= 0 ? free : oldest;
        var p = s.pool[v];
        (s.owner[v], s.started[v]) = (id, now);
        p.Stream = wav;
        p.VolumeDb = volumeDb - GD.Randf() * 1.5f;
        p.PitchScale = pitch * (0.96f + GD.Randf() * 0.08f);
        p.Play();
    }

    static AudioStreamWav Wav(float[] x, bool loop) => new()
    {
        Format = AudioStreamWav.FormatEnum.Format16Bits,
        MixRate = SfxSynth.Rate,
        Data = SfxSynth.Pcm16(x),
        LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
        LoopEnd = loop ? x.Length : 0,
    };
}

/// Pure synthesis on float buffers at Rate Hz; no Godot types.
public static class SfxSynth
{
    public const int Rate = 32000;
    const double Tau = Math.PI * 2;
    [ThreadStatic] static Random? rng;
    static double U => (rng ??= new Random(7)).NextDouble();

    /// Oscillator shapes; Lp/Bp/Hp are white noise through a biquad at f.
    public enum W { Sine, Tri, Saw, Lp, Bp, Hp }

    static readonly (string Id, double Len, double Db, Action<float[]> Make)[] Sounds =
    [
        ("ui_hover", 0.04, -22, b => { V(b, W.Sine, 2400, 0.006, f1: 1900, gl: 0.01); V(b, W.Bp, 5000, 0.002, 0.4, q: 2); }),
        ("ui_click", 0.1, -12, b => { V(b, W.Bp, 1600, 0.006, 1, q: 3); V(b, W.Sine, 900, 0.012, 0.5, f1: 700); V(b, W.Sine, 220, 0.02, 0.4, f1: 160, gl: 0.02); }),
        ("place", 0.8, -14, b =>
        {
            V(b, W.Sine, 190, 0.05, 0.5, f1: 95, gl: 0.04);
            V(b, W.Lp, 900, 0.04, 0.9);
            V(b, W.Bp, 2500, 0.012, 0.6, q: 1.5);
            int[] n = [86, 93, 98, 100];
            for (int i = 0; i < n.Length; i++) Bell(b, Hz(n[i]), 0.16, 0.12, 0.05 + 0.035 * i);
            Verb(b, 0.35, 0.8);
        }),
        ("remove", 0.6, -14, b =>
        {
            int[] n = [98, 93, 86];
            for (int i = 0; i < n.Length; i++) Bell(b, Hz(n[i]), 0.1, 0.3, 0.05 * i);
            V(b, W.Bp, 3000, 0.12, 0.3, q: 1.5);
            Verb(b, 0.4, 0.6);
            Array.Reverse(b);
        }),
        ("socket", 0.6, -19, b =>
        {
            V(b, W.Hp, 4000, 0.003, 0.7);
            V(b, W.Sine, 1800, 0.008, 0.5, f1: 1500);
            Bell(b, Hz(93), 0.18, 0.5, 0.01);
            Bell(b, Hz(100), 0.15, 0.3, 0.05);
            Verb(b, 0.25, 0.6);
        }),
        ("error", 0.4, -6, b =>
        {
            V(b, W.Sine, 190, 0.05, 1, f1: 120);
            V(b, W.Tri, 190, 0.04, 0.6, f1: 120);
            V(b, W.Bp, 500, 0.02, 0.9, q: 1.5);
            V(b, W.Sine, 160, 0.06, 0.8, 0.11, f1: 95);
            V(b, W.Tri, 160, 0.05, 0.5, 0.11, f1: 95);
            V(b, W.Bp, 420, 0.02, 0.8, 0.11, q: 1.5);
            Filt(b, W.Lp, 1500);
        }),
        ("wave_start", 1.8, -6, b =>
        {
            foreach (var (m, g) in (ReadOnlySpan<(int, double)>)[(50, 1.0), (57, 0.7), (62, 0.45)])
                V(b, W.Saw, Hz(m) * 0.97, 0.45, g, a: 0.35, h: 0.3, f1: Hz(m), gl: 0.12);
            Filt(b, W.Lp, 1600);
            V(b, W.Sine, Hz(38), 0.5, 0.2, a: 0.4, h: 0.25);
            Verb(b, 0.6, 2);
        }),
        ("wave_clear", 1.6, -10, b =>
        {
            int[] n = [74, 81, 86];
            for (int i = 0; i < n.Length; i++) Bell(b, Hz(n[i]), 0.3 + 0.12 * i, 0.8, 0.13 * i);
            Echo(b, 0.21, 0.25);
            Verb(b, 0.4, 1.2);
        }),
        ("level_clear", 3.2, -6, b =>
        {
            foreach (int m in (ReadOnlySpan<int>)[50, 57, 62, 66])
                for (int j = -1; j <= 1; j++) V(b, W.Saw, Hz(m + 0.07 * j), 0.6, 0.15, a: 0.3, h: 1.3);
            Filt(b, W.Lp, 1100);
            int[] n = [62, 66, 69, 74, 78, 81, 86];
            for (int i = 0; i < n.Length; i++) Bell(b, Hz(n[i]), i == n.Length - 1 ? 0.9 : 0.35, 0.5, 0.1 + 0.09 * i);
            Verb(b, 0.5, 1.8);
        }),
        ("leak", 2.4, -5, b =>
        {
            foreach (var (r, g, d) in (ReadOnlySpan<(double, double, double)>)[(1, 0.6, 1), (1.06, 0.3, 0.9), (1.47, 0.6, 0.7), (2.09, 0.7, 0.55), (2.56, 0.6, 0.4), (3.43, 0.5, 0.3), (4.6, 0.35, 0.2), (5.9, 0.25, 0.15)])
                V(b, W.Sine, 110 * r * 1.03, d, g, a: 0.004, f1: 110 * r, gl: 0.3);
            V(b, W.Sine, 110, 0.6, 0.6, mr: 1.41, mi: 3);
            V(b, W.Lp, 800, 0.05, 0.8);
            V(b, W.Bp, 1300, 0.5, 0.8, a: 0.3, q: 1.5);
            Verb(b, 0.5, 2.2);
        }),
        ("defeat", 3, -6, b =>
        {
            foreach (int m in (ReadOnlySpan<int>)[38, 45, 50, 53, 57])
                V(b, W.Saw, Hz(m), 0.7, m < 50 ? 0.35 : 0.25, a: 0.08, h: 0.7, f1: Hz(m - 5), gl: 1.5);
            Filt(b, W.Lp, 1000);
            int[] n = [69, 65, 62];
            for (int i = 0; i < n.Length; i++) Bell(b, Hz(n[i]), 0.6, 0.5, 0.3 * i);
            Verb(b, 0.5, 2);
        }),
        ("discovery", 1.8, -7, b =>
        {
            int[] n = [74, 76, 81, 83, 86, 88, 93, 98];
            for (int i = 0; i < n.Length; i++) Bell(b, Hz(n[i]), 0.25 + 0.04 * i, 0.5, 0.06 * i);
            Grains(b, 25, 0.05, 0.7, 4000, 9000, 0.02, 0.12);
            Echo(b, 0.16, 0.3);
            Verb(b, 0.45, 1.5);
        }),
        ("cast_flame", 0.35, -12, b =>
        {
            V(b, W.Bp, 500, 0.08, 1, a: 0.03, f1: 2200, gl: 0.06, q: 0.8);
            V(b, W.Lp, 350, 0.07, 0.7, a: 0.02);
            Grains(b, 6, 0.02, 0.15, 1500, 4000, 0.003, 0.4, W.Bp, q: 3);
        }),
        ("cast_tide", 0.25, -12, b => { V(b, W.Sine, 260, 0.05, 1, a: 0.004, f1: 900, gl: 0.04); V(b, W.Sine, 520, 0.03, 0.2, a: 0.004, f1: 1800, gl: 0.04); V(b, W.Lp, 800, 0.02, 0.15); }),
        ("splash", 0.5, -11, b =>
        {
            V(b, W.Bp, 1400, 0.07, 1, a: 0.003, f1: 700, gl: 0.1, q: 0.7);
            V(b, W.Hp, 3500, 0.05, 0.6);
            V(b, W.Sine, 150, 0.04, 0.4, f1: 90);
            Grains(b, 7, 0.03, 0.25, 500, 1400, 0.02, 0.35, rise: 2.2, skew: 1.5);
        }),
        ("cast_storm", 0.3, -10, b =>
        {
            V(b, W.Hp, 3000, 0.006, 1, a: 0.0005);
            V(b, W.Saw, 2400, 0.035, 0.5, a: 0.001, f1: 180, gl: 0.025);
            V(b, W.Sine, 110, 0.05, 0.4, mr: 6.7, mi: 3);
            Grains(b, 8, 0.005, 0.1, 2500, 7000, 0.003, 0.5, W.Bp, skew: 2);
            Filt(b, W.Lp, 7000);
        }),
        ("cast_frost", 0.45, -14.5, b =>
        {
            Grains(b, 7, 0, 0.05, 2500, 6500, 0.07, 0.5);
            V(b, W.Hp, 6000, 0.04, 0.4, a: 0.005, q: 0.7);
            V(b, W.Sine, 3100, 0.12, 0.3, f1: 3300, mr: 2.76, mi: 0.8);
            Verb(b, 0.3, 0.6);
        }),
        ("cast_iron", 0.6, -10, b =>
        {
            V(b, W.Sine, 130, 0.06, 0.6, f1: 55, gl: 0.04);
            V(b, W.Lp, 1500, 0.015, 0.6);
            V(b, W.Sine, 380, 0.15, 0.5, mr: 1.41, mi: 3.5);
            V(b, W.Sine, 380 * 2.32, 0.09, 0.2);
            V(b, W.Sine, 380 * 4.25, 0.05, 0.1);
        }),
        ("cast_blight", 0.25, -15, b => { V(b, W.Bp, 1000, 0.05, 1, a: 0.04, f1: 2800, gl: 0.08, q: 1.5); V(b, W.Sine, 3400, 0.015, 0.08); }),
        ("vial_land", 0.7, -12, b =>
        {
            V(b, W.Hp, 3500, 0.025, 0.8);
            Grains(b, 10, 0, 0.08, 2800, 7500, 0.03, 0.45, skew: 1.5);
            Grains(b, 9, 0.08, 0.45, 220, 520, 0.025, 0.4, rise: 1.8);
        }),
        ("cast_force", 0.8, -7, b =>
        {
            V(b, W.Sine, 160, 0.25, 0.8, a: 0.05, f1: 45, gl: 0.2);
            V(b, W.Tri, 220, 0.2, 1, a: 0.05, f1: 60, gl: 0.2);
            V(b, W.Lp, 1200, 0.15, 1, a: 0.06, f1: 200, gl: 0.15, q: 3);
        }),
        ("well_collapse", 0.7, -10, b =>
        {
            V(b, W.Lp, 200, 0.02, 1.5, a: 0.18, f1: 2500, gl: 0.08, q: 2);
            V(b, W.Sine, 140, 0.12, 1, 0.18, f1: 45, gl: 0.06);
            V(b, W.Lp, 600, 0.04, 0.5, 0.18);
        }),
        ("cast_link", 0.6, -16, b => { Bell(b, 1320, 0.15, 0.6); Bell(b, 1980, 0.12, 0.4, 0.06); Grains(b, 3, 0.01, 0.1, 3000, 4500, 0.01, 0.25); }),
        ("cast_time", 0.35, -10, b =>
        {
            V(b, W.Bp, 3200, 0.004, 1, q: 4); V(b, W.Sine, 2100, 0.01, 0.4);
            V(b, W.Bp, 1700, 0.005, 0.8, 0.15, q: 4); V(b, W.Sine, 1250, 0.014, 0.4, 0.15);
        }),
        ("sigil", 2.6, -9, b =>
        {
            Bell(b, Hz(69), 1.2, 0.8);
            V(b, W.Sine, Hz(57), 0.7, 0.5, a: 0.5, f1: Hz(57) * 0.97, gl: 1.5);
            V(b, W.Sine, Hz(64), 0.7, 0.3, a: 0.6, f1: Hz(64) * 0.97, gl: 1.5);
            V(b, W.Sine, Hz(69), 0.8, 0.3, a: 0.7, mr: 2, mi: 1.2);
            Verb(b, 0.5, 2);
        }),
        ("cast_astral", 0.12, -18, b => { V(b, W.Sine, Hz(76), 0.03, 1, a: 0.004, mr: 2, mi: 0.6); V(b, W.Sine, Hz(83), 0.02, 0.3, a: 0.004); }),
        ("death", 0.5, -13, b =>
        {
            V(b, W.Lp, 1400, 0.09, 1, a: 0.008, f1: 400, gl: 0.08);
            V(b, W.Bp, 900, 0.12, 0.5, a: 0.05, f1: 2600, gl: 0.12, q: 3);
            V(b, W.Sine, 700, 0.1, 0.12, a: 0.03, f1: 1300, gl: 0.15);
        }),
        ("ward", 0.5, -15, b =>
        {
            V(b, W.Sine, 2350, 0.12, 0.6, f1: 2500, gl: 0.1, mr: 2.76, mi: 0.8);
            V(b, W.Sine, 2362, 0.12, 0.4, f1: 2512, gl: 0.1);
            V(b, W.Sine, 3520, 0.08, 0.3);
            V(b, W.Hp, 5000, 0.004, 0.3);
            Verb(b, 0.3, 0.5);
        }),
        ("react_conduct", 0.5, -11, b =>
        {
            Grains(b, 14, 0, 0.32, 300, 1600, 0.008, 0.5, W.Saw, rise: 0.4);
            Grains(b, 20, 0, 0.35, 2000, 7000, 0.002, 0.5, W.Bp);
            V(b, W.Sine, 120, 0.12, 0.3, a: 0.01, h: 0.15, mr: 3.02, mi: 3);
            Filt(b, W.Lp, 8000);
        }),
        ("react_steam", 0.8, -15, b => { V(b, W.Bp, 4500, 0.18, 1, a: 0.02, h: 0.08, f1: 3000, gl: 0.3, q: 0.7); V(b, W.Hp, 2500, 0.12, 0.3, a: 0.01, q: 0.7); }),
        ("react_freeze", 0.7, -12, b =>
        {
            Grains(b, 22, 0, 0.4, 2500, 8000, 0.02, 0.5, skew: 0.6);
            Grains(b, 12, 0, 0.35, 3000, 6000, 0.002, 0.4, W.Bp, q: 3, skew: 0.7);
            V(b, W.Sine, 1800, 0.2, 0.15, a: 0.25, f1: 2600, gl: 0.3);
            Verb(b, 0.25, 0.5);
        }),
        ("react_shatter", 0.9, -10, b =>
        {
            V(b, W.Hp, 2500, 0.05, 1, a: 0.001, q: 0.7);
            V(b, W.Sine, 180, 0.05, 0.5, f1: 90);
            Grains(b, 30, 0, 0.6, 2200, 9000, 0.05, 0.5, skew: 2.2);
            Verb(b, 0.3, 0.7);
        }),
        ("react_detonate", 1.5, -6, b =>
        {
            V(b, W.Sine, 120, 0.2, 1, a: 0.004, f1: 38, gl: 0.15);
            V(b, W.Lp, 1500, 0.35, 2.5, a: 0.004, f1: 150, gl: 0.25);
            V(b, W.Lp, 2500, 0.04, 0.8);
            Drive(b, 1.5);
            Verb(b, 0.3, 1.2);
        }),
        ("react_melt", 0.6, -12, b =>
        {
            foreach (var (t, f, g) in (ReadOnlySpan<(double, double, double)>)[(0, 900, 1), (0.16, 1250, 0.7), (0.34, 1050, 0.5)])
                V(b, W.Sine, f, 0.03, g, t, f1: f * 2, gl: 0.012);
            V(b, W.Hp, 4000, 0.12, 0.08, a: 0.05);
            Verb(b, 0.25, 0.5);
        }),
        ("react_flash", 0.6, -9, b =>
        {
            V(b, W.Bp, 300, 0.12, 1, a: 0.01, f1: 3200, gl: 0.08, q: 0.6);
            V(b, W.Lp, 500, 0.15, 0.8, a: 0.005);
            Grains(b, 14, 0.02, 0.35, 1500, 5000, 0.004, 0.35, W.Bp, q: 3);
        }),
        ("react_slam", 0.6, -8, b =>
        {
            V(b, W.Sine, 95, 0.09, 1, f1: 40, gl: 0.05);
            V(b, W.Lp, 900, 0.03, 1, a: 0.001);
            Grains(b, 8, 0.01, 0.12, 400, 1800, 0.02, 0.3, W.Bp, skew: 1.5);
        }),
        ("gong", 2.2, -9, b =>
        {
            Bell(b, Hz(43), 1.1, 0.9);
            Bell(b, Hz(43) * 1.48, 0.7, 0.35, 0.005);
            V(b, W.Lp, 700, 0.02, 0.6);
            Verb(b, 0.35, 1.4);
        }),
        ("react_generic", 0.8, -13, b =>
        {
            int[] n = [86, 88, 93, 98];
            for (int i = 0; i < n.Length; i++) Bell(b, Hz(n[i]), 0.15, 0.5, 0.05 * i);
            Grains(b, 10, 0, 0.3, 5000, 10000, 0.015, 0.15);
            Echo(b, 0.12, 0.25);
            Verb(b, 0.35, 0.8);
        }),
    ];

    public static Dictionary<string, float[]> Build()
    {
        var all = new Dictionary<string, float[]>();
        foreach (var (id, len, db, make) in Sounds)
        {
            var b = new float[(int)(len * Rate)];
            make(b);
            all[id] = Finish(b, db);
        }
        return all;
    }

    /// Seamless 48 s D-dorian loop: drifting saw-pad chords, D/A drone, wind, sparse bells, all through one reverb.
    public static float[] Music()
    {
        const double L = 48;
        var m = new float[(int)(L * Rate)];
        int[][] chords = [[53, 57, 60, 64], [55, 59, 62, 64], [55, 60, 62, 64], [55, 57, 60, 64]];
        for (int c = 0; c < chords.Length; c++)
        {
            var pad = new float[24 * Rate];
            foreach (int k in chords[c]) for (int j = -1; j <= 1; j++) V(pad, W.Saw, Hz(k + 0.08 * j), 1.5, 0.1, a: 4, h: 8);
            var lp = new Bq();
            for (int i = 0; i < pad.Length; i++)
            {
                if ((i & 63) == 0) lp.Set(W.Lp, (650 + 300 * Math.Sin(i * 0.5 / Rate + c)) / Rate, 0.8);
                pad[i] = (float)lp.Run(pad[i]);
            }
            Wrap(m, c * L / chords.Length, pad);
        }
        foreach (var (t, k) in (ReadOnlySpan<(double, int)>)[(3, 69), (4.5, 72), (6, 76), (9, 74), (16.5, 71), (18, 74), (27, 79), (28.5, 76), (30, 74), (33, 72), (40.5, 69), (42, 76), (45, 74)])
        {
            var e = new float[9 * Rate];
            Bell(e, Hz(k), 1.4, 0.35, a: 0.003);
            Echo(e, 0.62, 0.4);
            Wrap(m, t, e);
        }
        var wind = new float[m.Length];
        for (int i = 0; i < wind.Length; i++) wind[i] = (float)(U * 2 - 1);
        wind = Loop(wind, 1, x => Filt(x, W.Bp, 500, 0.5));
        double d = Tau * Math.Round(Hz(38) * L) / L, a = Tau * Math.Round(Hz(45) * L) / L;  // whole cycles per loop
        for (int i = 0; i < m.Length; i++)
        {
            double t = (double)i / Rate, s = Tau * t / L;
            m[i] += (float)(0.15 * (0.75 + 0.25 * Math.Sin(3 * s)) * (Math.Sin(d * t) + 0.3 * Math.Sin(2 * d * t))
                + 0.09 * (0.6 + 0.4 * Math.Sin(2 * s + 1)) * Math.Sin(a * t)
                + 0.15 * (0.6 + 0.4 * Math.Sin(5 * s)) * wind[i]);
        }
        m = Loop(m, 8, x => Verb(x, 0.6, 5));
        Gain(m, Db(-1) / Peak(m));
        return m;
    }

    public static byte[] Pcm16(float[] x)
    {
        var pcm = new byte[x.Length * 2];
        for (int i = 0; i < x.Length; i++)
        {
            short v = (short)Math.Clamp(Math.Round(x[i] * 32767.0), -32768, 32767);
            (pcm[2 * i], pcm[2 * i + 1]) = ((byte)v, (byte)(v >> 8));
        }
        return pcm;
    }

    /// Adds one voice at t0: attack a, hold h, exponential decay d; f glides to f1 (time constant gl); FM ratio mr, index mi.
    static void V(float[] b, W w, double f, double d, double g = 1, double t0 = 0, double a = 0.002, double h = 0,
                  double f1 = 0, double gl = 0.05, double q = 1, double mr = 0, double mi = 0)
    {
        if (w < W.Lp && f >= Rate * 0.45) return;
        int s0 = (int)(t0 * Rate), na = Math.Max(1, (int)(a * Rate)), nh = na + (int)(h * Rate);
        int n = Math.Min(b.Length - s0, nh + (int)(9 * d * Rate));
        double k = Math.Exp(-1 / (d * Rate)), kg = Math.Exp(-1 / (gl * Rate)), fe = f1 > 0 ? f1 : f, e = 1, ph = 0, mp = 0;
        var bq = new Bq();
        for (int i = 0; i < n; i++)
        {
            double env = i < na ? Smooth((i + 1.0) / na) : i < nh ? 1 : (e *= k), x;
            if (w >= W.Lp)
            {
                if ((i & 15) == 0) bq.Set(w, f / Rate, q);
                x = bq.Run(U * 2 - 1);
            }
            else
            {
                double dt = f / Rate, p = ph;
                if (mi > 0)
                {
                    p += mi * env * Math.Sin(Tau * mp) / Tau;
                    p -= Math.Floor(p);
                    if ((mp += dt * mr) >= 1) mp -= 1;
                }
                x = Wave(w, p, dt);
                if ((ph += dt) >= 1) ph -= 1;
            }
            f = fe + (f - fe) * kg;
            b[s0 + i] += (float)(g * env * x);
        }
    }

    static double Wave(W w, double p, double dt) => w switch
    {
        W.Sine => Math.Sin(Tau * p),
        W.Tri => 1 - 4 * Math.Abs((p + 0.25) % 1 - 0.5),
        _ => 2 * p - 1 - Blep(p, dt),
    };

    static double Blep(double t, double dt)
    {
        if (t < dt) { t /= dt; return t + t - t * t - 1; }
        if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; }
        return 0;
    }

    static void Bell(float[] b, double f, double d, double g = 1, double t0 = 0, double a = 0.002)
    {
        foreach (var (r, gr, dr) in (ReadOnlySpan<(double, double, double)>)[(1, 1, 1), (2, 0.3, 1.6), (2.76, 0.22, 2.5), (5.4, 0.08, 5)])
            V(b, W.Sine, f * r, d / dr, g * gr, t0, a);
    }

    /// n random pings (or noise ticks) log-spread over [lo, hi] Hz within [t0, t0 + span]; skew > 1 bunches them early.
    static void Grains(float[] b, int n, double t0, double span, double lo, double hi, double d, double g,
                       W w = W.Sine, double rise = 1, double skew = 1, double q = 2)
    {
        for (int i = 0; i < n; i++)
        {
            double f = lo * Math.Pow(hi / lo, U);
            V(b, w, f, d * (0.6 + 0.8 * U), g * (0.4 + 0.6 * U), t0 + span * Math.Pow(U, skew), f1: f * rise, gl: d, q: q);
        }
    }

    static void Filt(float[] b, W w, double f, double q = 0.707)
    {
        var bq = new Bq();
        bq.Set(w, f / Rate, q);
        for (int i = 0; i < b.Length; i++) b[i] = (float)bq.Run(b[i]);
    }

    static void Echo(float[] b, double sec, double fb)
    {
        int d = (int)(sec * Rate);
        for (int i = d; i < b.Length; i++) b[i] += (float)(fb * b[i - d]);
    }

    /// Freeverb-style damped combs plus allpasses; wet is energy-normalized so mix is the wet/dry amplitude ratio.
    static void Verb(float[] b, double mix, double rt)
    {
        var wet = new float[b.Length];
        double energy = 0;
        foreach (int c in (ReadOnlySpan<int>)[1116, 1188, 1277, 1356, 1422, 1491])
        {
            int d = c * Rate / 44100, j = 0;
            double fb = Math.Pow(10, -3.0 * d / (rt * Rate)), lp = 0;
            energy += 1 / (1 - fb * fb);
            var line = new float[d];
            for (int i = 0; i < b.Length; i++)
            {
                double y = line[j];
                lp = y + 0.3 * (lp - y);
                line[j] = (float)(b[i] + lp * fb);
                wet[i] += (float)y;
                if (++j == d) j = 0;
            }
        }
        foreach (int c in (ReadOnlySpan<int>)[556, 441, 341, 225])
        {
            int d = c * Rate / 44100, j = 0;
            var line = new float[d];
            for (int i = 0; i < b.Length; i++)
            {
                double z = line[j], x = wet[i];
                line[j] = (float)(x + 0.5 * z);
                wet[i] = (float)(z - x);
                if (++j == d) j = 0;
            }
        }
        double k = mix / Math.Sqrt(energy);
        for (int i = 0; i < b.Length; i++) b[i] += (float)(k * wet[i]);
    }

    static void Drive(float[] b, double k)
    {
        double p = Peak(b);
        for (int i = 0; i < b.Length; i++) b[i] = (float)Math.Tanh(k * b[i] / p);
    }

    /// Soften the top, DC-block, trim silence, fade (tail fade is 20% of length), normalize peak to db.
    static float[] Finish(float[] b, double db)
    {
        Filt(b, W.Lp, 11000);
        double r = 1 - Tau * 20 / Rate, x1 = 0, y1 = 0;
        for (int i = 0; i < b.Length; i++) { double x = b[i]; b[i] = (float)(y1 = x - x1 + r * y1); x1 = x; }
        double p = Peak(b) * 1e-3;
        int s = 0, e = b.Length - 1;
        while (s < e && Math.Abs(b[s]) < p) s++;
        while (e > s && Math.Abs(b[e]) < p) e--;
        b = b[s..(e + 1)];
        Fade(b, 0.002, Math.Min(0.3, 0.2 * b.Length / Rate));
        Gain(b, Db(db) / Peak(b));
        return b;
    }

    static void Fade(float[] b, double fin, double fout)
    {
        int a = Math.Min(b.Length / 2, (int)(fin * Rate)), z = Math.Min(b.Length / 2, (int)(fout * Rate));
        for (int i = 0; i < a; i++) b[i] *= (float)Smooth((double)i / a);
        for (int i = 0; i < z; i++) b[^(i + 1)] *= (float)Smooth((double)i / z);
    }

    /// Runs fx over x as if x repeated forever (warm-up on its own tail), so stateful effects loop seamlessly.
    static float[] Loop(float[] x, double warm, Action<float[]> fx)
    {
        int w = (int)(warm * Rate);
        var t = new float[w + x.Length];
        Array.Copy(x, x.Length - w, t, 0, w);
        Array.Copy(x, 0, t, w, x.Length);
        fx(t);
        return t[w..];
    }

    static void Wrap(float[] m, double t, float[] e)
    {
        int s = (int)(t * Rate);
        for (int i = 0; i < e.Length; i++) m[(s + i) % m.Length] += e[i];
    }

    static void Gain(float[] b, double k) { for (int i = 0; i < b.Length; i++) b[i] *= (float)k; }
    static double Peak(float[] b) { double p = 1e-9; foreach (float x in b) p = Math.Max(p, Math.Abs(x)); return p; }
    static double Db(double db) => Math.Pow(10, db / 20);
    static double Hz(double midi) => 440 * Math.Pow(2, (midi - 69) / 12);
    static double Smooth(double x) => x * x * (3 - 2 * x);

    struct Bq
    {
        double b0, b1, b2, a1, a2, x1, x2, y1, y2;

        /// f in cycles per sample.
        public void Set(W w, double f, double q)
        {
            double w0 = Tau * Math.Clamp(f, 1e-4, 0.45), c = Math.Cos(w0), al = Math.Sin(w0) / (2 * q), a0 = 1 + al;
            (b0, b1, b2) = w == W.Lp ? ((1 - c) / 2, 1 - c, (1 - c) / 2) : w == W.Hp ? ((1 + c) / 2, -1 - c, (1 + c) / 2) : (al, 0, -al);
            (b0, b1, b2, a1, a2) = (b0 / a0, b1 / a0, b2 / a0, -2 * c / a0, (1 - al) / a0);
        }

        public double Run(double x)
        {
            double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            (x2, x1, y2, y1) = (x1, x, y1, y);
            return y;
        }
    }
}
