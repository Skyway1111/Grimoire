using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Grimoire;

/// A tiny pixel painter over a Godot Image. Every sprite in the game is drawn with this, at startup.
public sealed class Pix
{
    public readonly Image Img;
    public readonly int W, H;
    public Pix(int w, int h) { W = w; H = h; Img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8); }

    public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
    public Color Get(int x, int y) => In(x, y) ? Img.GetPixel(x, y) : Colors.Transparent;
    public void Set(int x, int y, Color c) { if (In(x, y) && c.A > 0) Img.SetPixel(x, y, c.A >= 1 ? c : Get(x, y).Blend(c)); }
    public void Rect(int x, int y, int w, int h, Color c) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, c); }
    public void Line(int x0, int y0, int x1, int y1, Color c)
    {
        int dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0), sx = Math.Sign(x1 - x0), sy = Math.Sign(y1 - y0), err = dx + dy;
        while (true)
        {
            Set(x0, y0, c);
            if (x0 == x1 && y0 == y1) return;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }
    public void Ellipse(float cx, float cy, float rx, float ry, Func<float, float, Color> paint)
    {
        for (int y = (int)(cy - ry - 1); y <= cy + ry + 1; y++)
            for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
            {
                float u = (x + 0.5f - cx) / rx, v = (y + 0.5f - cy) / ry;
                if (u * u + v * v <= 1) Set(x, y, paint(u, v));
            }
    }
    /// Dark 1px rim around everything opaque (4-neighbour).
    public Pix Outline(Color c)
    {
        var add = new List<(int, int)>();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (Get(x, y).A < 0.5f && (Get(x - 1, y).A >= 0.5f || Get(x + 1, y).A >= 0.5f || Get(x, y - 1).A >= 0.5f || Get(x, y + 1).A >= 0.5f)) add.Add((x, y));
        foreach (var (x, y) in add) Img.SetPixel(x, y, c);
        return this;
    }
    public ImageTexture Tex() => ImageTexture.CreateFromImage(Img);

    /// Sprite from rows of palette glyphs; '.' and ' ' are transparent.
    public static Pix Ascii(string[] rows, Dictionary<char, Color> pal)
    {
        var p = new Pix(rows.Max(r => r.Length), rows.Length);
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                if (pal.TryGetValue(rows[y][x], out var c)) p.Set(x, y, c);
        return p;
    }
}

/// Deterministic hash noise (decoration must look the same every time a level loads).
public static class Noise
{
    public static uint Hash(int x, int y, int seed)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
        h = (h ^ (h >> 13)) * 1274126177u;
        return h ^ (h >> 16);
    }
    public static float H01(int x, int y, int seed) => (Hash(x, y, seed) & 0xffffff) / (float)0x1000000;
    public static float Value(float x, float y, float scale, int seed)
    {
        x /= scale; y /= scale;
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        float fx = x - ix, fy = y - iy, u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
        float a = H01(ix, iy, seed), b = H01(ix + 1, iy, seed), c = H01(ix, iy + 1, seed), d = H01(ix + 1, iy + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }
    public static float Fbm(float x, float y, float scale, int seed) => 0.6f * Value(x, y, scale, seed) + 0.3f * Value(x, y, scale / 2, seed + 7) + 0.1f * Value(x, y, scale / 4, seed + 13);
    static readonly float[] Bayer = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
    public static float Dither(int x, int y) => (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;
    /// Pick from a dark→light ramp with ordered dithering between steps.
    public static Color Ramp(Color[] ramp, float t, int x, int y)
    {
        float f = Mathf.Clamp(t, 0, 0.999f) * (ramp.Length - 1);
        int i = (int)f;
        return f - i > Dither(x, y) && i + 1 < ramp.Length ? ramp[i + 1] : ramp[i];
    }
}

public static class Pal
{
    static Color[] R(params string[] h) => h.Select(x => new Color(x)).ToArray();
    public static readonly Color[] Grass = R("17302f", "1c3836", "214140", "274a48", "2e5450", "365f59", "406a62");
    public static readonly Color[] Blade = R("386a5c", "467d6a", "58927a");
    public static readonly Color[] Stone = R("4b4b48", "5b5b57", "6b6b66", "7b7a75", "8b8a84", "9c9b94", "aeada5");
    public static readonly Color Mortar = new("2b2d2d"), PathEdge = new("162022");
    public static readonly Color[] Water = R("1b4d50", "21595b", "286667", "307373", "3c8381", "4d9592", "68aea8");
    public static readonly Color[] Ruin = R("30403f", "3d504f", "4c6261", "5d7675", "718b89", "88a29f", "a3bbb7");
    public static readonly Color[] Moss = R("23463e", "2e594b", "3d6d59");
    public static readonly Color[] Leaf = R("061a1b", "0a2325", "0e2d2e", "133837", "1a4341", "214f4b", "2a5d57", "366d64");
    public static readonly Color[] Bark = R("1a130f", "2a1f18", "3b2c21");
    public static readonly Color Ink = new("070a10"), Night = new("0a0f19");

    /// Signature colour per school: [dark, mid, light, core].
    public static readonly Color[][] School =
    [
        R("8a2414", "e0561f", "ffa040", "ffe8a0"),   // Flame
        R("0f5a5c", "1fa8a2", "52e0d4", "d0fff8"),   // Tide
        R("3a2a8c", "7a62e6", "b4a0ff", "f4f0ff"),   // Storm
        R("2a6a9a", "5ab8e8", "a8ecff", "ffffff"),   // Frost
        R("3a3f4a", "6c7484", "a8b0c0", "eef2f8"),   // Iron
        R("2f4a14", "5c8a22", "9bd34a", "e4ffb0"),   // Blight
        R("4a1470", "9a30d0", "d070ff", "ffd8ff"),   // Force
        R("5a4028", "a07850", "d9b38c", "fff0dc"),   // Link
        R("6a4a10", "b88a28", "e8c050", "fff4c0"),   // Time
        R("8a6010", "e0b030", "ffe680", "ffffff"),   // Astral
    ];
    public static Color Of(School s, int i = 1) => School[(int)s][i];
    public static Color Glow(School s, float k = 1.6f) { var c = Of(s, 2); return new Color(c.R * k, c.G * k, c.B * k); }

    public static readonly Color[] SupportColor = [new("ffd27a"), new("ff6a6a"), new("8ad0ff"), new("9ae6a0"), new("e0a0ff"), new("ffe14d")];
}

/// Signed-distance icon shapes in [-1,1]² (y down), rasterised at any size: the same geometry is the
/// 24px icon in the HUD and the 11px emblem on a tower.
public static class Sdf
{
    static float Circle(Vector2 p, float x, float y, float r) => (p - new Vector2(x, y)).Length() - r;
    static float Ring(Vector2 p, float x, float y, float r, float w) => Mathf.Abs((p - new Vector2(x, y)).Length() - r) - w;
    static float Seg(Vector2 p, float ax, float ay, float bx, float by, float r)
    {
        Vector2 a = new(ax, ay), pa = p - a, ba = new Vector2(bx, by) - a;
        float h = Mathf.Clamp(pa.Dot(ba) / ba.Dot(ba), 0, 1);
        return (pa - ba * h).Length() - r;
    }
    /// Tapered capsule from (ax,ay) radius ra to (bx,by) radius rb.
    static float Taper(Vector2 p, float ax, float ay, float ra, float bx, float by, float rb)
    {
        Vector2 a = new(ax, ay), ba = new Vector2(bx, by) - a, pa = p - a;
        float h = Mathf.Clamp(pa.Dot(ba) / ba.Dot(ba), 0, 1);
        return (pa - ba * h).Length() - Mathf.Lerp(ra, rb, h);
    }
    static float Poly(Vector2 p, params float[] xy)
    {
        int n = xy.Length / 2;
        Vector2 V(int i) => new(xy[2 * (i % n)], xy[2 * (i % n) + 1]);
        float d = (p - V(0)).LengthSquared(), s = 1;
        for (int i = 0, j = n - 1; i < n; j = i, i++)
        {
            Vector2 e = V(j) - V(i), w = p - V(i), b = w - e * Mathf.Clamp(w.Dot(e) / e.Dot(e), 0, 1);
            d = Mathf.Min(d, b.LengthSquared());
            bool c1 = p.Y >= V(i).Y, c2 = p.Y < V(j).Y, c3 = e.X * w.Y > e.Y * w.X;
            if (c1 && c2 && c3 || !c1 && !c2 && !c3) s = -s;
        }
        return s * Mathf.Sqrt(d);
    }
    static Vector2 Rot(Vector2 p, float a) => p.Rotated(-a);
    static float Min(params float[] v) => v.Min();

    public static float Shape(School s, Vector2 p, float t = 0) => s switch
    {
        School.Flame => Min(
            Taper(p, 0, 0.45f, 0.42f, 0.04f, -0.9f, 0.02f),
            Taper(p, -0.3f, 0.5f, 0.26f, -0.55f, -0.35f, 0.02f),
            Taper(p, 0.3f, 0.5f, 0.26f, 0.5f, -0.25f, 0.02f)),
        School.Tide => Mathf.Min(Mathf.Max(Circle(p, 0, 0.05f, 0.82f), -Circle(p, 0.3f, -0.12f, 0.62f)),
            Mathf.Max(Ring(p, 0.12f, 0.02f, 0.3f, 0.09f), -Poly(p, 0.12f, 0.02f, 0.9f, -0.5f, 0.9f, 0.9f))),
        School.Storm => Min(
            Seg(p, 0, 0.92f, 0, -0.55f, 0.08f), Poly(p, -0.14f, -0.5f, 0, -0.95f, 0.14f, -0.5f),
            Seg(p, 0, 0.05f, -0.48f, -0.25f, 0.07f), Seg(p, -0.48f, -0.25f, -0.55f, -0.75f, 0.07f),
            Seg(p, 0, 0.05f, 0.48f, -0.25f, 0.07f), Seg(p, 0.48f, -0.25f, 0.55f, -0.75f, 0.07f),
            Seg(p, 0, 0.45f, -0.3f, 0.2f, 0.06f), Seg(p, 0, 0.45f, 0.3f, 0.2f, 0.06f)),
        School.Frost => Enumerable.Range(0, 6).Select(k =>
        {
            var q = Rot(p, k * Mathf.Pi / 3 + t);
            return Min(Seg(q, 0, 0, 0, -0.88f, 0.08f), Seg(q, 0, -0.5f, -0.24f, -0.72f, 0.06f), Seg(q, 0, -0.5f, 0.24f, -0.72f, 0.06f));
        }).Min(),
        School.Iron => Min(
            Poly(p, -0.16f, 0.55f, 0, -0.95f, 0.16f, 0.55f), Poly(p, -0.62f, 0.55f, -0.42f, -0.45f, -0.26f, 0.55f),
            Poly(p, 0.26f, 0.55f, 0.42f, -0.45f, 0.62f, 0.55f), Poly(p, -0.8f, 0.55f, 0.8f, 0.55f, 0.65f, 0.85f, -0.65f, 0.85f)),
        School.Blight => Min(
            Taper(p, 0, 0.75f, 0.16f, 0, -0.05f, 0.1f),
            Taper(p, 0, 0.05f, 0.08f, -0.55f, -0.55f, 0.03f), Taper(p, 0, 0.05f, 0.08f, 0.55f, -0.55f, 0.03f),
            Taper(p, 0, -0.05f, 0.08f, 0.05f, -0.85f, 0.03f), Taper(p, -0.3f, -0.25f, 0.05f, -0.3f, -0.7f, 0.02f),
            Taper(p, 0.32f, -0.28f, 0.05f, 0.75f, -0.35f, 0.02f),
            Taper(p, 0, 0.72f, 0.1f, -0.6f, 0.9f, 0.03f), Taper(p, 0, 0.72f, 0.1f, 0.6f, 0.9f, 0.03f),
            Circle(p, -0.55f, -0.6f, 0.11f), Circle(p, 0.6f, -0.55f, 0.11f), Circle(p, 0.05f, -0.88f, 0.1f), Circle(p, 0.78f, -0.33f, 0.08f)),
        School.Force => Min(Ring(p, 0, 0, 0.5f, 0.13f),
            Mathf.Max(Ring(p, 0, 0, 0.82f, 0.06f), -Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.Y, p.X) * 4 + t)) + 0.35f),
            Circle(p, 0, 0, 0.12f)),
        School.Link => Mathf.Min(Ring(p, -0.3f, 0, 0.4f, 0.1f), Ring(p, 0.3f, 0, 0.4f, 0.1f)),
        School.Time => Min(
            Mathf.Max(Poly(p, -0.5f, -0.75f, 0.5f, -0.75f, 0.06f, 0, -0.06f, 0), -Poly(p, -0.32f, -0.64f, 0.32f, -0.64f, 0, -0.1f)),
            Mathf.Max(Poly(p, -0.06f, 0, 0.06f, 0, 0.5f, 0.75f, -0.5f, 0.75f), -Poly(p, 0, 0.12f, 0.32f, 0.64f, -0.32f, 0.64f)),
            Poly(p, -0.24f, 0.62f, 0.24f, 0.62f, 0, 0.3f),
            Seg(p, -0.62f, -0.85f, 0.62f, -0.85f, 0.07f), Seg(p, -0.62f, 0.85f, 0.62f, 0.85f, 0.07f)),
        School.Astral => Mathf.Min(Circle(p, 0, 0, 0.36f), Enumerable.Range(0, 8).Select(k =>
        {
            var q = Rot(p, k * Mathf.Pi / 4 + t);
            return k % 2 == 0 ? Poly(q, -0.1f, -0.42f, 0, -0.98f, 0.1f, -0.42f) : Poly(q, -0.07f, -0.44f, 0, -0.72f, 0.07f, -0.44f);
        }).Min()),
        _ => 1,
    };

    public static float Shape(Support s, Vector2 p) => s switch
    {
        Support.Rapid => Min(Seg(p, -0.55f, -0.6f, -0.05f, 0, 0.12f), Seg(p, -0.05f, 0, -0.55f, 0.6f, 0.12f), Seg(p, 0.05f, -0.6f, 0.55f, 0, 0.12f), Seg(p, 0.55f, 0, 0.05f, 0.6f, 0.12f)),
        Support.Overcharge => Mathf.Min(Ring(p, 0, 0, 0.78f, 0.07f), Poly(p, 0.12f, -0.65f, -0.35f, 0.08f, -0.02f, 0.08f, -0.14f, 0.65f, 0.35f, -0.08f, 0.02f, -0.08f)),
        Support.Amplify => Min(Circle(p, 0, 0, 0.16f), Ring(p, 0, 0, 0.45f, 0.07f), Mathf.Max(Ring(p, 0, 0, 0.8f, 0.07f), -Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.Y, p.X) * 4)) + 0.4f)),
        Support.Lingering => Min(Taper(p, 0, 0.25f, 0.38f, 0, -0.8f, 0.02f), Seg(p, -0.6f, 0.82f, 0.6f, 0.82f, 0.07f)),
        Support.Split => Min(Seg(p, 0, 0.85f, 0, 0.05f, 0.09f), Seg(p, 0, 0.05f, -0.6f, -0.55f, 0.08f), Seg(p, 0, 0.05f, 0, -0.75f, 0.08f), Seg(p, 0, 0.05f, 0.6f, -0.55f, 0.08f),
            Circle(p, -0.62f, -0.6f, 0.15f), Circle(p, 0, -0.8f, 0.15f), Circle(p, 0.62f, -0.6f, 0.15f)),
        Support.Trigger => Enumerable.Range(0, 4).Select(k => { var q = Rot(p, k * Mathf.Pi / 4); return Seg(q, 0, -0.85f, 0, 0.85f, k % 2 == 0 ? 0.08f : 0.06f); }).Min(),
        _ => 1,
    };

    public static readonly Color[] SupportRamp = [new("5e4e30"), new("b08c50"), new("e8d0a0"), new("fffaf0")];

    public static Pix Icon(School s, int n, bool outline = true, float t = 0) => Icon(p => Shape(s, p, t), Pal.School[(int)s], n, outline, s == School.Force);
    public static Pix Icon(Support s, int n) => Icon(p => Shape(s, p), SupportRamp, n, true, false);

    /// Shaded pixel icon: depth into the shape walks the ramp toward its white-hot core, lit from the top-left.
    public static Pix Icon(Func<Vector2, float> shape, Color[] ramp, int n, bool outline, bool hollowCore)
    {
        var px = new Pix(n, n);
        float cell = 2f / n, bold = n < 16 ? 0.55f * cell : 0.15f * cell;
        float D(Vector2 p) => shape(p) - bold;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2((x + 0.5f) * cell - 1, (y + 0.5f) * cell - 1);
                float d = D(p);
                if (d > 0) continue;
                var g = new Vector2(D(p + new Vector2(0.01f, 0)) - d, D(p + new Vector2(0, 0.01f)) - d).Normalized();
                float light = -g.Dot(new Vector2(-0.6f, -0.8f));   // facing the light → brighter rim
                float depth = Mathf.Clamp(-d / 0.22f, 0, 1);
                float k = 0.25f + 0.65f * depth + 0.25f * light;
                if (hollowCore && p.Length() < 0.25f) k = 0.05f;
                px.Set(x, y, Noise.Ramp(ramp, k, x, y));
            }
        return outline ? px.Outline(Pal.Ink) : px;
    }
}
