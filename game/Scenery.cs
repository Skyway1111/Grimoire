using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Grimoire;

/// A static thing standing on the map, drawn y-sorted with towers and enemies. Pos is the sprite's top-left in art pixels.
public sealed record Prop(Texture2D Tex, Vector2 Pos, float Sort, bool Flip = false);

/// Bakes a level's ground into one texture and scatters its props. Pure function of the level, so it looks the same every load.
public static class Scenery
{
    public const int T = 16;
    enum K { Ground, Forest, Path, Pad, Water, Ruin, Pillar, Statue }

    static K Kind(Level lv, int x, int y)
    {
        if (x < 0 || y < 0 || x >= lv.W || y >= lv.H) return K.Forest;
        int t = y * lv.W + x;
        if (lv.Walkable(t)) return K.Path;
        if (lv.Map[t] == Terrain.Pad) return K.Pad;
        return lv.Rows[y][x] switch { 'T' => K.Forest, 'w' => K.Water, 'R' => K.Ruin, 'I' => K.Pillar, 'H' => K.Statue, _ => K.Ground };
    }

    public static (ImageTexture Ground, List<Prop> Props) Build(Level lv)
    {
        int seed = lv.Id.Aggregate(17, (h, c) => h * 31 + c), W = lv.W * T, H = lv.H * T;
        var px = new Pix(W, H);
        K At(int x, int y) => Kind(lv, Math.Clamp(x, 0, W - 1) / T, Math.Clamp(y, 0, H - 1) / T);
        bool PathAt(int x, int y) => At(x, y) == K.Path;
        // Shorelines wander: a water pixel within a noisy margin of a dry tile is shore instead.
        bool WaterAt(int x, int y)
        {
            if (At(x, y) != K.Water) return false;
            int tx = Math.Clamp(x, 0, W - 1) / T, ty = Math.Clamp(y, 0, H - 1) / T, lx = Math.Clamp(x, 0, W - 1) % T, ly = Math.Clamp(y, 0, H - 1) % T;
            float margin = 1.5f + 3.5f * Noise.Value(x, y, 5, seed + 77), d = 99;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    if (i == 0 && j == 0 || Kind(lv, tx + i, ty + j) == K.Water) continue;
                    float dx = i < 0 ? lx + 0.5f : i > 0 ? T - lx - 0.5f : 0, dy = j < 0 ? ly + 0.5f : j > 0 ? T - ly - 0.5f : 0;
                    d = Math.Min(d, i != 0 && j != 0 ? Mathf.Sqrt(dx * dx + dy * dy) : Math.Max(dx, dy));
                }
            return d > margin;
        }

        // Smooth per-tile fields sampled bilinearly: forest shade darkens the ground around it.
        float Field(Func<K, float> f, float x, float y)
        {
            float tx = x / T - 0.5f, ty = y / T - 0.5f;
            int ix = (int)Math.Floor(tx), iy = (int)Math.Floor(ty);
            float u = tx - ix, v = ty - iy;
            float S(int a, int b) => f(Kind(lv, Math.Clamp(a, 0, lv.W - 1), Math.Clamp(b, 0, lv.H - 1)));
            return Mathf.Lerp(Mathf.Lerp(S(ix, iy), S(ix + 1, iy), u), Mathf.Lerp(S(ix, iy + 1), S(ix + 1, iy + 1), u), v);
        }

        // Cobblestones: jittered-cell Voronoi; a pixel near the boundary of two cells is mortar.
        const int Cell = 8;
        (float Gap, int Id) Cobble(int x, int y)
        {
            int cx = x / Cell, cy = y / Cell;
            float d1 = 1e9f, d2 = 1e9f; int id = 0;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int gx = cx + i, gy = cy + j;
                    float sx = gx * Cell + Cell * (0.2f + 0.6f * Noise.H01(gx, gy, seed)), sy = gy * Cell + Cell * (0.2f + 0.6f * Noise.H01(gx, gy, seed + 1));
                    float d = Mathf.Sqrt((x + 0.5f - sx) * (x + 0.5f - sx) + (y + 0.5f - sy) * (y + 0.5f - sy));
                    if (d < d1) { d2 = d1; d1 = d; id = gx * 7919 + gy; } else if (d < d2) d2 = d;
                }
            return (d2 - d1, id);
        }
        bool Mortar(int x, int y) => Cobble(x, y).Gap < 1.1f;

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var k = At(x, y);
                float n = Noise.Fbm(x, y, 22, seed);
                Color c;
                if (k == K.Path)
                {
                    var (gap, id) = Cobble(x, y);
                    if (gap < 1.1f) c = Pal.Mortar;
                    else
                    {
                        float tone = 0.3f + 0.45f * Noise.H01(id, 3, seed) + 0.25f * (n - 0.5f);
                        if (Mortar(x, y - 1) || Mortar(x - 1, y)) tone += 0.22f;
                        else if (Mortar(x, y + 1) || Mortar(x + 1, y)) tone -= 0.18f;
                        c = Noise.Ramp(Pal.Stone, tone, x, y);
                        if (Noise.Fbm(x, y, 14, seed + 5) > 0.6f) c = c.Lerp(Pal.Moss[1], 0.55f);
                    }
                    if (lv.Map[(y / T) * lv.W + x / T] == Terrain.Spring) c = c.Lerp(new Color("0c2a33"), 0.3f);
                    if (!PathAt(x - 1, y) || !PathAt(x + 1, y) || !PathAt(x, y - 1) || !PathAt(x, y + 1)) c = Pal.PathEdge;
                    else if (!PathAt(x, y - 2)) c = c.Darkened(0.35f);
                }
                else if (k == K.Water && WaterAt(x, y))
                {
                    bool bank = !WaterAt(x - 1, y) || !WaterAt(x + 1, y) || !WaterAt(x, y - 1) || !WaterAt(x, y + 1) || !WaterAt(x, y - 2);
                    bool shallow = !WaterAt(x - 2, y) || !WaterAt(x + 2, y) || !WaterAt(x, y - 3) || !WaterAt(x, y + 2);
                    c = bank ? (WaterAt(x, y + 1) && !WaterAt(x, y - 1) ? Pal.Ruin[3] : Pal.Ruin[1]) : Noise.Ramp(Pal.Water, 0.15f + 0.45f * n + (shallow ? 0.3f : 0) - (WaterAt(x, y - 4) ? 0 : 0.3f), x, y);
                    if (!bank && Noise.H01(x / 4, y, seed + 9) < 0.05f && WaterAt(x - 3, y) && WaterAt(x + 3, y)) c = Pal.Water[6];
                }
                else
                {
                    float shade = Field(q => q == K.Forest ? 1 : 0, x, y);
                    float tone = 0.28f + 0.55f * n - 0.4f * shade + 0.12f * Field(q => q == K.Path ? 1 : 0, x, y);
                    // Old paving buried under the moss shows through in patches.
                    if (Noise.Fbm(x, y, 30, seed + 3) > 0.5f && shade < 0.5f)
                    {
                        var (g, _) = Cobble(x, y);
                        tone += g < 1.1f ? -0.12f : 0.05f;
                    }
                    c = Noise.Ramp(Pal.Grass, tone, x, y);
                }
                px.Img.SetPixel(x, y, c);
            }

        // Grass blades, some leaning over the path edge, and the odd flower.
        Color[] flowers = [new("a8607a"), new("c4b05a"), new("6a86c4"), new("d8d0c0")];
        for (int y = 1; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var k = At(x, y);
                if (k is K.Path or K.Water) continue;
                float h = Noise.H01(x, y, seed + 21);
                bool edge = PathAt(x, y + 1) || PathAt(x, y + 2);
                if (h < (edge ? 0.3f : 0.05f) * (k == K.Forest ? 0.4f : 1))
                {
                    var b = Pal.Blade[(int)(Noise.H01(x, y, seed + 22) * 2.99f)];
                    px.Img.SetPixel(x, y, b);
                    px.Img.SetPixel(x, y - 1, b.Lightened(0.12f));
                    if (edge && PathAt(x, y + 1)) px.Img.SetPixel(x, y + 1, b.Darkened(0.2f));
                }
                else if (k == K.Ground && h > 0.9965f) px.Img.SetPixel(x, y, flowers[(int)(Noise.H01(x, y, seed + 23) * 3.99f)]);
            }

        var props = new List<Prop>();
        void Add(Pix p, float x, float y, bool flip = false) => props.Add(new(p.Tex(), new Vector2(Mathf.Round(x - p.W / 2f), Mathf.Round(y - p.H)), y, flip));

        for (int ty = 0; ty < lv.H; ty++)
            for (int tx = 0; tx < lv.W; tx++)
            {
                int x0 = tx * T, y0 = ty * T;
                float r = Noise.H01(tx, ty, seed + 40), r2 = Noise.H01(tx, ty, seed + 41);
                bool nearPath = Enumerable.Range(-1, 3).Any(j => Enumerable.Range(-1, 3).Any(i => Kind(lv, tx + i, ty + j) is K.Path or K.Pad));
                switch (Kind(lv, tx, ty))
                {
                    case K.Forest:
                        Add(Pine(22 + (int)(r * 12), seed + tx * 31 + ty), x0 + 4 + r2 * 6, y0 + 9 + r * 3, r > 0.5f);
                        if (r2 > 0.35f) Add(Pine(18 + (int)(r2 * 10), seed + tx * 17 + ty * 3), x0 + 10 + r * 5, y0 + 15 + r2 * 2, r2 > 0.7f);
                        break;
                    case K.Ground:
                        if (!nearPath && r < 0.35f) Add(Pine(16 + (int)(r2 * 10), seed + tx * 13 + ty), x0 + 8 + (r2 - 0.5f) * 6, y0 + 13);
                        else if (r < 0.55f) Add(Bush(seed + tx * 7 + ty), x0 + 4 + r2 * 8, y0 + 6 + r * 12, r2 > 0.5f);
                        else if (r < 0.65f) Add(Rock(seed + tx + ty * 5), x0 + 4 + r2 * 8, y0 + 8 + r2 * 6);
                        break;
                    case K.Water:
                        if (r < 0.55f) Add(Lily(seed + tx * 3 + ty), x0 + 4 + r2 * 8, y0 + 6 + r * 8);
                        if (r2 < 0.4f) Add(Lily(seed + tx * 5 + ty * 7), x0 + 10 - r * 6, y0 + 12 - r2 * 6);
                        if (Kind(lv, tx, ty - 1) is not K.Water && r > 0.5f) Add(Reeds(seed + tx + ty * 3), x0 + 3 + r2 * 10, y0 + 5);
                        break;
                    case K.Ruin: Add(Ruin(seed + tx * 5 + ty), x0 + 8, y0 + 15); break;
                    case K.Pillar: Add(Pillar(seed + tx + ty, r < 0.6f), x0 + 8, y0 + 15); break;
                    case K.Statue: Add(Statue(), x0 + 8, y0 + 15); break;
                    case K.Pad: Dais(px, x0, y0); break;
                }
            }
        foreach (int s in lv.Spawns) Add(Gate(), s % lv.W * T + 8, s / lv.W * T + 15);
        return (px.Tex(), props);
    }

    static Color Shade(Color[] ramp, float t, int x, int y) => Noise.Ramp(ramp, t, x, y);

    /// Layered pine: lit from the left, each tier shadowing the one below.
    public static Pix Pine(int h, int seed)
    {
        int w = h * 2 / 3 | 1, cx = w / 2;
        var p = new Pix(w + 2, h + 1);
        p.Rect(cx, h - 4, 2, 4, Pal.Bark[1]);
        p.Set(cx, h - 4, Pal.Bark[2]);
        int tiers = Math.Max(3, h / 6), top = 1, bottom = h - 4;
        for (int i = 0; i < tiers; i++)
        {
            float f0 = i / (float)tiers, f1 = (i + 1f) / tiers;
            int ya = top + (int)((bottom - top) * f0 * 0.85f), yb = top + (int)((bottom - top) * (0.25f + 0.75f * f1));
            float hw = (w / 2f) * (0.35f + 0.65f * f1);
            for (int y = ya; y <= yb; y++)
            {
                float k = (y - ya + 1f) / (yb - ya + 1f), half = hw * k + 0.5f;
                for (int x = (int)(cx + 1 - half); x <= cx + half; x++)
                {
                    float side = (x - cx) / Math.Max(1, half);
                    float tone = 0.55f - 0.35f * side + 0.2f * (1 - k) - (y == yb ? 0.25f : 0) + 0.12f * (Noise.H01(x, y, seed) - 0.5f);
                    p.Set(x, y, Shade(Pal.Leaf, tone, x, y));
                }
            }
        }
        return p.Outline(Pal.Leaf[0]);
    }

    static Pix Bush(int seed)
    {
        var p = new Pix(11, 8);
        p.Ellipse(5.5f, 4.5f, 5, 3.5f, (u, v) => Shade(Pal.Leaf, 0.85f - 0.35f * v - 0.25f * u, (int)(u * 9 + 9), (int)(v * 7 + 7)));
        if (Noise.H01(seed, 1, 3) < 0.4f) { p.Set(3, 3, new Color("b05a6a")); p.Set(7, 4, new Color("b05a6a")); }
        return p.Outline(Pal.Leaf[0]);
    }

    static Pix Rock(int seed)
    {
        var p = new Pix(7, 5);
        p.Ellipse(3.5f, 3, 3, 2.2f, (u, v) => Shade(Pal.Ruin, 0.6f - 0.4f * v - 0.2f * u, (int)(u * 9), (int)(v * 7)));
        return p.Outline(Pal.Ink);
    }

    static Pix Lily(int seed)
    {
        var p = new Pix(8, 5);
        p.Ellipse(4, 2.5f, 4, 2.4f, (u, v) => u > 0.15f && Math.Abs(v) < 0.25f ? Colors.Transparent : Shade([new("2e6a44"), new("3e8452"), new("56a064")], 0.8f - 0.5f * v - 0.2f * u, 0, 0));
        if (Noise.H01(seed, 2, 5) < 0.35f) { p.Set(2, 1, new Color("f0b8d0")); p.Set(3, 1, new Color("ffd8e8")); }
        return p.Outline(new Color("0c2a26"));
    }

    static Pix Reeds(int seed)
    {
        var p = new Pix(7, 9);
        for (int i = 0; i < 4; i++)
        {
            int x = 1 + i * 3 / 2 + (int)(Noise.H01(i, seed, 1) * 2), h = 4 + (int)(Noise.H01(i, seed, 2) * 5);
            for (int y = 0; y < h; y++) p.Set(x, 8 - y, Pal.Blade[y > h - 2 ? 2 : 1]);
            if (Noise.H01(i, seed, 3) < 0.4f) { p.Set(x, 8 - h, new Color("6a4a30")); p.Set(x, 9 - h, new Color("5a3a24")); }
        }
        return p;
    }

    /// Broken wall of mossy blocks, front face plus a lit top.
    static Pix Ruin(int seed)
    {
        int w = 15, h = 14 + (int)(Noise.H01(seed, 0, 1) * 8);
        var p = new Pix(w, h + 2);
        for (int x = 0; x < w; x++)
        {
            int top = 2 + (int)(Noise.H01(x / 3, seed, 2) * 6 * (x % 14 < 7 ? 1 : 0.4f));
            for (int y = top; y < h; y++)
            {
                bool mortar = y % 4 == 3 || (x + (y / 4 % 2) * 3) % 6 == 5;
                float tone = y < top + 2 ? 0.85f : 0.45f + 0.15f * Noise.H01(x / 6, y / 4, seed) - (mortar ? 0.3f : 0) - 0.25f * (y / (float)h);
                var c = Shade(Pal.Ruin, tone, x, y);
                if (Noise.Fbm(x, y, 5, seed) > 0.62f || y >= h - 2 && Noise.H01(x, y, seed) < 0.6f) c = Shade(Pal.Moss, 0.5f + 0.3f * (1 - y / (float)h), x, y);
                p.Set(x, y, c);
            }
        }
        return p.Outline(Pal.Ink);
    }

    /// Fluted column with a navy banner bearing a gold sigil.
    static Pix Pillar(int seed, bool banner)
    {
        int h = 30 + (int)(Noise.H01(seed, 1, 1) * 6);
        var p = new Pix(12, h);
        p.Rect(1, h - 3, 10, 3, Pal.Ruin[2]); p.Rect(1, h - 3, 10, 1, Pal.Ruin[4]);
        int broken = Noise.H01(seed, 2, 2) < 0.4f ? 4 : 0;
        for (int y = 3 + broken; y < h - 3; y++)
            for (int x = 2; x < 10; x++)
                p.Set(x, y, Shade(Pal.Ruin, (x % 2 == 0 ? 0.6f : 0.4f) - 0.06f * (x - 2) + (Noise.Fbm(x, y, 4, seed) > 0.66f ? -0.2f : 0), x, y));
        if (broken == 0) { p.Rect(1, 1, 10, 3, Pal.Ruin[3]); p.Rect(1, 1, 10, 1, Pal.Ruin[5]); }
        if (banner)
        {
            var navy = new Color("18223e"); var gold = new Color("b8955a");
            for (int y = 5 + broken; y < 21 + broken; y++)
                for (int x = 3; x < 9; x++)
                    if (y < 19 + broken || (x - 3 + y) % 3 != 0) p.Set(x, y, x == 3 || x == 8 ? navy.Darkened(0.3f) : navy);
            int cy = 11 + broken;
            foreach (var (dx, dy) in new[] { (5, -2), (6, -2), (4, -1), (7, -1), (4, 0), (7, 0), (5, 1), (6, 1), (5, -1), (6, 0) })
                p.Set(dx, cy + dy, gold);
            p.Rect(3, 5 + broken, 6, 1, gold.Darkened(0.3f));
        }
        return p.Outline(Pal.Ink);
    }

    /// Hooded statue on a plinth, robe falling in folds.
    static Pix Statue()
    {
        var p = Pix.Ascii([
            ".....aaaa.....",
            "....abbbba....",
            "...abbcccba...",
            "...abc..cba...",
            "...abc..cbb...",
            "..abbcccbbba..",
            "..abbbbbbbba..",
            ".abbbbcbbbbba.",
            ".abbbbcbbbbba.",
            ".abbbcbcbbbba.",
            ".abbbcbcbbbba.",
            "abbbbcbbcbbbba",
            "abbbcbbbbcbbba",
            "abbbcbbbbcbbba",
            "abbbbbbbbbbbba",
            "dddddddddddddd",
            "deeeeeeeeeeeed",
            "deeeeeeeeeeeed",
            "dddddddddddddd",
        ], new() { ['a'] = Pal.Ruin[4], ['b'] = Pal.Ruin[3], ['c'] = Pal.Ruin[1], ['d'] = Pal.Ruin[2], ['e'] = Pal.Ruin[1] });
        for (int y = 0; y < p.H; y++) for (int x = 0; x < p.W; x++)
            if (p.Get(x, y).A > 0 && Noise.Fbm(x, y, 3, 99) > 0.66f) p.Set(x, y, Pal.Moss[1]);
        var big = new Pix(p.W, p.H + 12);
        big.Img.BlitRect(p.Img, new Rect2I(0, 0, p.W, p.H), new Vector2I(0, 12));
        return big.Outline(Pal.Ink);
    }

    /// Ruined archway the enemies pour out of.
    static Pix Gate()
    {
        var p = new Pix(22, 28);
        for (int y = 2; y < 28; y++)
            for (int x = 0; x < 22; x++)
            {
                float dx = (x - 10.5f) / 7.5f, dy = (y - 13f) / 11f;
                bool inside = x >= 4 && x <= 17 && (y >= 13 || dx * dx + dy * dy < 1);
                bool stone = !inside && x >= 1 && x <= 20 && (y >= 13 || (x - 10.5f) * (x - 10.5f) / 100f + (y - 13f) * (y - 13f) / 130f < 1);
                if (inside) p.Set(x, y, new Color("05060a").Lerp(new Color("2a1a3a"), Mathf.Clamp((y - 6) / 24f, 0, 1)));
                else if (stone)
                {
                    bool mortar = y % 4 == 0 || (x + y / 4 * 2) % 5 == 0;
                    p.Set(x, y, Shade(Pal.Ruin, 0.55f - (mortar ? 0.25f : 0) - 0.1f * (x / 22f) + (Noise.Fbm(x, y, 4, 5) > 0.65f ? -0.2f : 0), x, y));
                }
            }
        return p.Outline(Pal.Ink);
    }

    /// Stone dais painted into the ground under each pad: lit top, dark front lip, dim rune ring.
    static void Dais(Pix px, int x0, int y0)
    {
        float cx = x0 + 8, cy = y0 + 8.5f;
        px.Ellipse(cx, cy + 2, 7.5f, 5.5f, (u, v) => new Color(0, 0, 0, 0.45f));
        px.Ellipse(cx, cy + 1.5f, 7, 5, (u, v) => Shade(DaisStone, 0.2f, 0, 0));
        px.Ellipse(cx, cy, 7, 5, (u, v) => Shade(DaisStone, 0.7f - 0.25f * v - 0.15f * u + (u * u + v * v > 0.7f ? 0.1f : 0), (int)(cx + u * 7), (int)(cy + v * 5)));
        px.Ellipse(cx, cy, 4.5f, 3.2f, (u, v) => u * u + v * v > 0.55f ? new Color("9a7c44") : Shade(DaisStone, 0.45f, 0, 0));
    }

    /// Plinth every pedestal stands on: lit top, two-tone column with a rune band (tinted per school at draw time), wide base.
    static readonly Color[] DaisStone = [new("2a3436"), new("3c484a"), new("515f60"), new("677677"), new("7f8e8d"), new("9aa8a5"), new("b6c2bd")];
    public static Pix Plinth()
    {
        var p = new Pix(16, 15);
        p.Ellipse(8, 12.5f, 7.5f, 2.5f, (u, v) => Shade(DaisStone, 0.25f - 0.15f * u, 0, 0));
        p.Ellipse(8, 11.5f, 7.5f, 2.5f, (u, v) => Shade(DaisStone, 0.62f - 0.3f * u - 0.15f * v, (int)(u * 9), (int)(v * 9)));
        for (int y = 4; y < 11; y++)
            for (int x = 3; x < 13; x++)
                p.Set(x, y, Shade(DaisStone, 0.78f - 0.07f * (x - 3) - (y == 10 ? 0.15f : 0), x, y));
        p.Rect(3, 7, 10, 2, DaisStone[1]);
        p.Ellipse(8, 4, 6, 2.2f, (u, v) => Shade(DaisStone, 0.92f - 0.25f * u - 0.1f * v, 0, 0));
        p.Ellipse(8, 4, 3.5f, 1.1f, (u, v) => DaisStone[1]);
        return p.Outline(Pal.Ink);
    }
}
