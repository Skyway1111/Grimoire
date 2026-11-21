using System;
using System.Collections.Generic;
using Godot;

/// Effect ramps, dark to white-hot. The first ten follow School order.
public enum Ramp { Flame, Tide, Storm, Frost, Iron, Blight, Force, Link, Time, Astral, Smoke, Steam, Shade, Rift, Blood, Soul, Water, Ice, Mire }

// 3D Gaussian splats rebuilt every frame and drawn in one batch. Solid batches are opaque, depth-written effect
// particles colored by Ink(); the other kind is additive light.
public partial class SplatLight : MultiMeshInstance3D
{
    public static readonly string[][] Ramps =
    [
        ["3a0d0a", "7a1808", "b8300c", "e8581a", "ff8a2a", "ffb845", "ffe27a", "fff8d8"],
        ["06222e", "0b3d4c", "11606a", "1c8a8a", "33b5a8", "62d9c4", "a2f2de", "e4fff6"],
        ["1a0f3a", "2e1a66", "4a2a9c", "6c44d0", "9068f0", "b698ff", "dccbff", "fbf6ff"],
        ["0c2238", "153d5c", "235f86", "3a8ab2", "62b4d6", "96d8ee", "c8f0fa", "f4feff"],
        ["14161c", "262a34", "3c4452", "5a6676", "808c9a", "a8b4be", "d0d8dc", "f6f8f6"],
        ["0c1a08", "1a3210", "2c5216", "477a1e", "6ea62c", "9cd044", "cdf070", "f4ffc0"],
        ["1c0a30", "381456", "5a2084", "8232b4", "ac50dc", "d07cf4", "eab0ff", "fdeaff"],
        ["2a1408", "4f2a10", "7c481c", "a86c2c", "d09448", "ecbc70", "fbe0a4", "fff8e0"],
        ["2e1c06", "573a0a", "856012", "b88a28", "dcb040", "f2d264", "fdeb9c", "fffbe0"],
        ["3a2206", "70460a", "a87010", "dca024", "f8c840", "ffe274", "fff2b0", "ffffff"],
        ["07080c", "0e1016", "171a22", "232730", "32363f", "44474e"],
        ["2c3c4c", "46596a", "66798a", "8b9dab", "b3c2cb", "dbe6e8"],
        ["020308", "04060c"],
        ["0d0620", "1e0c44", "361672", "5626a8", "7a40d8", "a468f4", "cfa4ff", "f2e4ff"],
        ["2a0408", "5c0a10", "961418", "cc2a20", "f2543a", "ff8c6a"],
        ["0a2440", "144a78", "2478aa", "42a8d0", "7ad2e8", "b8f0f8", "f0ffff"],
        ["04141e", "072430", "0a3744", "0f4f5c", "187078", "2c9896", "5cc4b6", "a8ecd8"],
        ["10283c", "1c4460", "2e6688", "4a8eb0", "74b6d4", "a6d8ec", "d6f2fa", "ffffff"],
        ["060a06", "0c160a", "142410", "1e3814", "2c501a", "4a7a22", "86b83a", "d2f070"],
    ];
    public static int FirstRow;

    /// Solid-batch color. Ramp position t runs from dark to hot. Cover below 1 shrinks the footprint.
    public static Color Ink(Ramp ramp, float t, float cover = 1) =>
        new(FirstRow + (int)ramp + 256 * (ramp is Ramp.Smoke or Ramp.Steam ? 5 : ramp is Ramp.Shade or Ramp.Water or Ramp.Mire or Ramp.Ice ? 6 : 4), Mathf.Clamp(t, 0, 0.999f), cover * 0.5f);

    /// Solid-batch color for a lit dab lying face up (a puddle, an ice sheet, a scorch): it takes the scene's light and its
    /// ramp's finish as the sculptures do. sky is its share of sky light.
    public static Color Lit(Ramp ramp, float sky) => new(FirstRow + (int)ramp, (int)(Mathf.Clamp(sky, 0, 1) * 127.99f) + 128 * 15, 0, 0);

    /// Finishes of the effect ramps that take light: (specular, gloss, anisotropy, fresnel), (sheen, translucency, metal, facet).
    public static readonly Dictionary<Ramp, (Color, Color)> Finishes = new() {
        [Ramp.Water] = (new(0.45f, 0.62f, 0, 0.9f), new(0, 0, 0, 0)),
        [Ramp.Mire] = (new(0.3f, 0.55f, 0, 0.5f), new(0, 0, 0, 0)),
        [Ramp.Ice] = (new(0.9f, 0.9f, 0, 0.6f), new(0, 0.6f, 0.3f, 0.8f)),
    };

    /// Dust that shows only where moonlight reaches it.
    public static Color Mote(float t, float cover = 1) => new(FirstRow + (int)Ramp.Soul + 256 * 7, Mathf.Clamp(t, 0, 0.999f), cover * 0.5f);

    float[] buffer = new float[256 * 16];
    int count, lowFrames;

    public SplatLight(Material material)
    {
        Multimesh = new MultiMesh {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true,
            Mesh = SplatScene.SplatMesh, InstanceCount = 256, VisibleInstanceCount = 0
        };
        MaterialOverride = material;
        CastShadow = ShadowCastingSetting.Off;
    }

    public void Ellipsoid(Vector3 p, Vector3 axes, Color c) => Add(Basis.FromScale(axes), p, c);
    public void Dot(Vector3 p, float radius, Color c) => Ellipsoid(p, Vector3.One * radius, c);
    /// Flat disc facing along normal.
    public void Disc(Vector3 p, Vector3 normal, float radius, Color c)
    {
        var x = (Mathf.Abs(normal.Y) < 0.96f ? normal.Cross(Vector3.Up) : normal.Cross(Vector3.Right)).Normalized();
        Add(new Basis(x * radius, normal * (radius * 0.04f), x.Cross(normal) * radius), p, c);
    }

    public void Stroke(Vector3 a, Vector3 b, float width, Color c)
    {
        var delta = b - a;
        float length = delta.Length();
        if (length < 0.0001f) return;
        var y = delta / length;
        var x = (Mathf.Abs(y.Y) < 0.96f ? y.Cross(Vector3.Up) : y.Cross(Vector3.Right)).Normalized();
        Add(new Basis(x * width, delta * 0.54f, x.Cross(y) * width), (a + b) * 0.5f, c);
    }

    /// A straight line from a to b, in pieces: one Stroke is an ellipse that runs well past both its ends.
    public void Line(Vector3 a, Vector3 b, float width, Color c, int pieces = 10)
    {
        for (int i = 0; i < pieces; i++) Stroke(a.Lerp(b, i / (float)pieces), a.Lerp(b, (i + 1f) / pieces), width, c);
    }

    /// Circle of n strokes lying on the ground, every dash-th drawn.
    public void Ring(Vector3 p, float r, float width, Color c, int n = 48, int dash = 1, float turn = 0)
    {
        for (int i = 0; i < n; i += dash)
        {
            float a = turn + i * Mathf.Tau / n, b = a + Mathf.Tau / n;
            Stroke(p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, p + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * r, width, c);
        }
    }

    public void Add(Basis b, Vector3 p, Color c)
    {
        if (count * 16 == buffer.Length) Array.Resize(ref buffer, buffer.Length * 2);
        SplatScene.WriteInstance(buffer, count++ * 16, b, p, c);
    }

    public void Flush()
    {
        int cap = buffer.Length / 16;
        if (cap > 256 && count < cap / 4)
        {
            if (++lowFrames > 60) { Array.Resize(ref buffer, buffer.Length / 2); cap /= 2; lowFrames = 0; }
        }
        else lowFrames = 0;
        if (Multimesh.InstanceCount != cap) Multimesh.InstanceCount = cap;
        if (count > 0) Multimesh.Buffer = buffer;
        Multimesh.VisibleInstanceCount = count;
        count = 0;
    }
}
