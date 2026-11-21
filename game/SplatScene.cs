using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Godot;
using Grimoire;

public partial class SplatScene : Node3D
{
    static readonly Dictionary<string, Splat[]> Catalog = [];
    static readonly Dictionary<string, MultiMesh[]> Models = [];
    // Detail follows how much of the world one pixel covers. Looked at closely a sculpture is drawn splat for splat;
    // from farther off its splats are merged over cells of about a pixel, so a pixel shows the mean of what lies
    // under it, not whichever small splat happened to fall nearest.
    static readonly float[] Cells = [0.022f, 0.035f, 0.055f];
    static readonly List<(MultiMeshInstance3D Node, MultiMesh[] Levels)> detailed = [];
    static int detail;

    /// The splats as drawn at each level of detail: as they are, then merged over each of Cells.
    static MultiMesh[] Levels(IReadOnlyList<Splat> splats, out List<Splat> coarsest, bool creature = false, bool flying = false)
    {
        var levels = new MultiMesh[Cells.Length + 1];
        levels[0] = Pack(splats, creature, flying);
        for (int i = 0; i < Cells.Length; i++) levels[i + 1] = Pack(splats = Coarsen(splats, Cells[i]), creature, flying);
        coarsest = (List<Splat>)splats;
        return levels;
    }

    static MultiMeshInstance3D Detailed(MultiMeshInstance3D node, MultiMesh[] levels)
    {
        node.Multimesh = levels[detail];
        detailed.Add((node, levels));
        return node;
    }

    static void SetDetail(float worldPerPixel)
    {
        // (A level holds a little past where it was entered, so a slow zoom does not flicker between two.)
        int wanted = Cells.Count(cell => worldPerPixel > cell * 0.55f), kept = Cells.Count(cell => worldPerPixel > cell * 0.5f);
        if (wanted == detail || wanted < detail && kept == detail) return;
        detail = wanted;
        detailed.RemoveAll(d => !IsInstanceValid(d.Node));
        foreach (var (node, levels) in detailed) node.Multimesh = levels[detail];
    }
    static ArrayMesh? splatMesh;
    static ShaderMaterial gaussian = null!, radiance = null!, umbra = null!, aura = null!, inkPost = null!, irisMaterial = null!, displayMat = null!;
    const string Assets = "res://splats/";

    // One triangle with inradius 0.5 per splat: at art resolution vertices cost more than the corner fragments it wastes.
    public static ArrayMesh SplatMesh => splatMesh ??= BuildSplatMesh();
    static ArrayMesh BuildSplatMesh()
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = new Vector3[] { new(0, 1, 0), new(-0.8660254f, -0.5f, 0), new(0.8660254f, -0.5f, 0) };
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// Rows of pixels the 3D view is drawn in, about: each is a whole number of screen pixels. --rows sets it.
    public static float Rows = 540;
    /// Field of view of the telephoto lens in degrees; 0 is orthographic. --fov sets it.
    public static float Fov = 22;
    /// --debug view of the resolve pass: 1 shows the surface normals, 2 the air alone.
    public static int Debug;

    // Night exposure through AgX: airy moonlight with warm bloom around light sources and spells.
    static readonly Godot.Environment Night = new() {
        BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("050916"),
        TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.35f, TonemapWhite = 6,
        GlowEnabled = true, GlowIntensity = 0.48f, GlowStrength = 1.0f, GlowBloom = 0.03f, GlowHdrThreshold = 1.06f, GlowHdrScale = 1.6f,
        GlowHdrLuminanceCap = 24, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive
    };

    // Views of one world. Child viewports draw before the main one; a marker bit in a camera's cull mask tells the splat
    // shader which view it is drawing: the moon's (depth of whatever moves) or the water's (the world mirrored).
    const uint Land = 1, Movers = 2, Effect = 4, Screen = 8, Mirrored = 16, ShadowView = 1 << 18, MirrorView = 1 << 19;
    static readonly Godot.Environment Plain = new() { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black },
        Distant = new() { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(1, 1, 0) };

    static Camera3D View(Node parent, Vector2I size, uint mask, Godot.Environment environment, out SubViewport view)
    {
        view = new SubViewport { Size = size, UseHdr2D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, CullMask = mask, Environment = environment, Current = true };
        view.AddChild(cam);
        parent.AddChild(view);
        return cam;
    }

    /// Renders the scene inside host in pixels a whole number of screen pixels wide, about Rows rows of them.
    /// Linear filtering feeds display.gdshader's smooth native-res optical bloom while base pixels snap to texel centers.
    public static void Mount(Control host, SplatScene scene)
    {
        var viewport = new SubViewport { OwnWorld3D = true };
        viewport.AddChild(scene);
        displayMat ??= new ShaderMaterial { Shader = GD.Load<Shader>(Assets + "display.gdshader") };
        var holder = new SubViewportContainer {
            TextureFilter = CanvasItem.TextureFilterEnum.Linear, MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = displayMat
        };
        holder.AddChild(viewport);
        host.AddChild(holder);
        void Fit()
        {
            if (host.Size.X < 1 || host.Size.Y < 1) return;
            float screen = host.GetViewport().GetStretchTransform().Scale.Y * host.GetGlobalTransform().Scale.Y;
            float density = screen / Mathf.Max(1, Mathf.Round(host.Size.Y * screen / Mathf.Max(1, Rows)));
            var size = host.Size * density;
            viewport.Size = new Vector2I(Mathf.CeilToInt(size.X), Mathf.CeilToInt(size.Y));
            holder.Scale = Vector2.One * (scene.pixelScale = 1 / density);
            scene.FrameCamera();
        }
        host.Resized += Fit;
        var window = host.GetViewport();
        window.SizeChanged += Fit;
        host.TreeExiting += () => window.SizeChanged -= Fit;
        if (host.IsNodeReady()) Callable.From(Fit).CallDeferred();
        else host.Ready += Fit;
    }
    float pixelScale = 1;

    /// One Gaussian of a sculpture: its ramp row, kind (Solid..Glow), sky light and openness from the bake, surface normal,
    /// how it curves and how its light changes across one footprint, and what the map bakes into it: lantern light,
    /// water bounce, how much of the moon it sees.
    readonly record struct Splat(Transform3D Transform, Vector3 Normal, int Row, int Kind, float Light, float Open, float Bend, Vector3 Slope, float Lamp = 0, float Bounce = 0, float Moon = 1, bool Paved = false);
    const int Solid = 0, Foliage = 1, Glow = 3;
    static readonly Color HostileRim = new(0.85f, 0.15f, 0.07f, 0.17f), FrozenRim = new(0.27f, 0.65f, 0.94f, 0.30f);
    const float CrestAura = 0.7f, FoeAura = 0.6f;

    /// A soft glow of the color's hue around the model's silhouette; its alpha is the strength.
    static void Aura(GeometryInstance3D model, Color glow)
    {
        model.MaterialOverlay = aura;
        model.SetInstanceShaderParameter("aura", glow);
    }
    readonly Dictionary<int, Node3D> walls = [];
    readonly Dictionary<int, Pedestal> sockets = [];
    readonly Dictionary<int, Actor> actors = [];
    readonly Dictionary<string, Stack<Actor>> actorPool = [];
    readonly List<int> expired = [];
    readonly List<(Node3D Body, float Time)> fallen = [];
    readonly List<(MultiMeshInstance3D Ring, float Speed)> spinners = [];
    readonly List<(Vector3 P, float Radius, float Yaw, Ramp Ramp)> portals = [];
    readonly List<Vector3> lanterns = [];
    /// Per-frame effect batches: additive light, solid ink particles, multiplied shadow.
    protected SplatLight light = null!, ink = null!, shade = null!;
    protected Camera3D camera = null!;
    protected Node3D stage = null!;
    protected ShaderMaterial? waterMat;
    Camera3D? mirror;
    SubViewport? mirrorView;
    float waterLevel;
    protected Level level = null!;
    Vector3 focus, targetFocus;
    float yaw, pitch, zoom, targetYaw, targetPitch, targetZoom, sideShift;
    int frame;

    sealed record Pedestal(Node3D Root, Socket Socket, MultiMeshInstance3D Focus, MultiMeshInstance3D? Infusion, MultiMeshInstance3D? Halo);

    sealed record Actor(string Key, Node3D Root, MultiMeshInstance3D Model, MultiMeshInstance3D Ice)
    {
        public float Angle;
        public int Frame;
        public Color Tint = Colors.White;
        public Vector4 Gait;
    }

    static readonly QuadMesh PostQuad = new() { Size = new Vector2(2, 2), FlipFaces = true };

    // Shared 16-slot dynamic point-light arrays (pushed once per frame to gaussian & water shaders).
    readonly Vector4[] lightPos = new Vector4[16];
    readonly Vector4[] lightCol = new Vector4[16];
    readonly float[] lightPri = new float[16], lightCore = new float[16];
    int lightCount;

    protected void ClearLights() => lightCount = 0;
    /// core is the radius of the glowing thing itself: what stands inside it is bathed evenly, not lit from one side.
    protected void AddLight(Vector3 pos, float radius, Color linearColor, float intensity, float priority = 0, float core = 0)
    {
        if (radius <= 0.05f || intensity <= 0.01f) return;
        float score = priority > 0 ? priority : intensity * radius;
        int slot;
        if (lightCount < 16) slot = lightCount++;
        else
        {
            slot = -1;
            float worst = score;
            for (int i = 0; i < 16; i++)
                if (lightPri[i] < worst) { worst = lightPri[i]; slot = i; }
            if (slot < 0) return;
        }
        lightPos[slot] = new Vector4(pos.X, pos.Y, pos.Z, 1f / radius);
        lightCol[slot] = new Vector4(linearColor.R, linearColor.G, linearColor.B, intensity);
        lightPri[slot] = score;
        lightCore[slot] = core;
    }

    // Where the water was last struck: xz, when, how hard.
    readonly Vector4[] ripples = new Vector4[24];
    int ripple;
    float now;
    /// Rings spread on the water from p (if there is water there).
    protected void Ripple(Vector3 p, float strength) => ripples[ripple++ % 24] = new Vector4(p.X, p.Z, now, strength);

    // Air hot or wrung enough to bend what is seen through it: xyz, radius (negative swirls rather than rises).
    readonly Vector4[] heat = new Vector4[8];
    readonly float[] heatGain = new float[8];
    int heatCount;
    protected void Heat(Vector3 p, float radius, float gain, bool swirl = false)
    {
        if (heatCount == 8 || gain <= 0.01f) return;
        heat[heatCount] = new Vector4(p.X, p.Y, p.Z, swirl ? -radius : radius);
        heatGain[heatCount++] = gain;
    }

    protected void FlushLights()
    {
        now += (float)GetProcessDeltaTime();
        foreach (var material in new[] { gaussian, inkPost, waterMat })
        {
            material?.SetShaderParameter("u_light_pos", lightPos);
            material?.SetShaderParameter("u_light_col", lightCol);
            material?.SetShaderParameter("u_light_count", lightCount);
        }
        gaussian.SetShaderParameter("u_light_core", lightCore);
        inkPost.SetShaderParameter("u_heat", heat);
        inkPost.SetShaderParameter("u_heat_gain", heatGain);
        inkPost.SetShaderParameter("u_heat_count", heatCount);
        heatCount = 0;
        waterMat?.SetShaderParameter("u_ripples", ripples);
        waterMat?.SetShaderParameter("u_now", now);
    }

    public static string CatalogPath = "res://splats/catalog.splat";

    static void LoadCatalog()
    {
        if (Catalog.Count != 0) return;
        gaussian = new ShaderMaterial { Shader = GD.Load<Shader>(Assets + "gaussian.gdshader") };
        var mineral = new NoiseTexture3D {
            Width = 64, Height = 64, Depth = 64, Seamless = true,
            Noise = new FastNoiseLite { Seed = 781, Frequency = 0.095f, FractalOctaves = 3 }
        };
        gaussian.SetShaderParameter("mineral", mineral);
        irisMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(Assets + "iris.gdshader") };
        irisMaterial.SetShaderParameter("cloud", mineral);
        radiance = new ShaderMaterial { Shader = GD.Load<Shader>(Assets + "radiance.gdshader"), RenderPriority = 5 };
        umbra = new ShaderMaterial { Shader = GD.Load<Shader>(Assets + "shade.gdshader"), RenderPriority = 1 };
        aura = new ShaderMaterial { Shader = GD.Load<Shader>(Assets + "aura.gdshader"), RenderPriority = 2 };
        inkPost = new ShaderMaterial { Shader = GD.Load<Shader>(Assets + "ink_post.gdshader"), RenderPriority = -10 };
        inkPost.SetShaderParameter("debug", Debug);
        var bytes = Godot.FileAccess.GetFileAsBytes(CatalogPath);
        if (bytes.Length == 0) throw new InvalidDataException($"Missing splat catalog {CatalogPath}");
        using var unpacked = new MemoryStream();
        using (var zip = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress)) zip.CopyTo(unpacked);
        unpacked.Position = 0;
        using var reader = new BinaryReader(unpacked);
        if (reader.ReadUInt32() != 0x354b4e49) throw new InvalidDataException("Unknown splat catalog. Run node art/bake.cjs.");
        SplatLight.FirstRow = reader.ReadByte();
        int rows = SplatLight.FirstRow + SplatLight.Ramps.Length;
        var image = Image.CreateEmpty(8, rows, false, Image.Format.Rgba8);
        // Two texels per row: (specular, gloss, anisotropy, fresnel), (sheen, translucency, metal, facet).
        var finishes = Image.CreateEmpty(2, rows, false, Image.Format.Rgba8);
        for (int r = 0; r < rows; r++)
        {
            var fx = r < SplatLight.FirstRow ? null : SplatLight.Ramps[r - SplatLight.FirstRow];
            int length = fx?.Length ?? reader.ReadByte();
            if (fx == null)
                for (int k = 0; k < 2; k++) finishes.SetPixel(k, r, Color.Color8(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte()));
            else if (SplatLight.Finishes.TryGetValue((Ramp)(r - SplatLight.FirstRow), out var finish))
            {
                finishes.SetPixel(0, r, finish.Item1);
                finishes.SetPixel(1, r, finish.Item2);
            }
            for (int k = 0; k < length; k++)
            {
                var c = fx != null ? new Color(fx[k]) : Color.Color8(reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
                image.SetPixel(k, r, c with { A = length * 16 / 255f });
            }
        }
        gaussian.SetShaderParameter("palette", ImageTexture.CreateFromImage(image));
        gaussian.SetShaderParameter("finishes", ImageTexture.CreateFromImage(finishes));
        while (unpacked.Position < unpacked.Length)
        {
            string key = System.Text.Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadByte()));
            var splats = new Splat[reader.ReadInt32()];
            for (int i = 0; i < splats.Length; i++)
            {
                var p = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                var x = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                var y = new Vector3(0, reader.ReadSingle(), reader.ReadSingle());
                var z = new Vector3(0, 0, reader.ReadSingle());
                int row = reader.ReadByte(), light = reader.ReadByte(), kind = reader.ReadByte(), open = reader.ReadByte();
                int a = reader.ReadSByte(), b = reader.ReadSByte();
                var n = new Vector3(a, 127 - Math.Abs(a) - Math.Abs(b), b);
                if (n.Y < 0) n = new Vector3((127 - Math.Abs(b)) * (a < 0 ? -1 : 1), n.Y, (127 - Math.Abs(a)) * (b < 0 ? -1 : 1));
                float bend = reader.ReadSByte() / 127f;
                var slope = new Vector3(reader.ReadSByte(), reader.ReadSByte(), reader.ReadSByte()) / 254f;
                splats[i] = new(new Transform3D(new Basis(x, y, z), p), n.Normalized(), row, kind, light / 255f, open / 255f, bend, slope);
            }
            Catalog.Add(key, splats);
        }
    }

    static readonly SphereMesh Iris = new() { Radius = 1, Height = 2, RadialSegments = 80, Rings = 40 };
    void Portal(Node3D parent, Vector3 p, float diameter, float yaw, Ramp ramp, float spinSpeed)
    {
        portals.Add((p, diameter * 0.5f, yaw, ramp));
        var throat = new MeshInstance3D {
            Mesh = Iris, MaterialOverride = irisMaterial, Layers = Effect, Position = p,
            Rotation = new Vector3(0, yaw, 0), Scale = Vector3.One * (diameter * 0.51f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        throat.SetInstanceShaderParameter("hue", new Color(SplatLight.Ramps[(int)ramp][4]));
        parent.AddChild(throat);
        var ring = Model("astrolabe");
        ring.Position = p;
        ring.Rotation = new Vector3(0, yaw, 0);
        ring.Scale = Vector3.One * (diameter * 0.755f);
        parent.AddChild(ring);
        spinners.Add((ring, spinSpeed));
    }

    protected void FlushEffects()
    {
        // Each lantern's flame hangs a small warm glow in the air.
        foreach (var p in lanterns) light.Dot(p, 0.30f, new Color(1.0f, 0.50f, 0.16f, 0.085f));
        light.Flush(); ink.Flush(); shade.Flush();
    }

    void Effects(Node3D parent, Aabb bounds)
    {
        parent.AddChild(light = new SplatLight(radiance) { CustomAabb = bounds, Layers = Effect });
        parent.AddChild(ink = new SplatLight(gaussian) { CustomAabb = bounds, Layers = Effect });
        parent.AddChild(shade = new SplatLight(umbra) { CustomAabb = bounds, Layers = Screen });
    }

    // Sparks skim the lip of the iris, then drift clear of the brass.
    protected void DrawPortals(float time)
    {
        foreach (var (p, radius, yaw, ramp) in portals)
        {
            Vector3 n = new(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)), right = new(n.Z, 0, -n.X);
            for (int i = 0; i < 14; i++)
            {
                float k = Mathf.PosMod(time * 0.22f + i / 14f, 1), a = i * 2.399f + time * 0.3f;
                ink.Dot(p + (right * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a)) * radius * (0.84f + 0.54f * k) + n * (0.18f + 0.4f * k), radius * (0.014f * (1 - k) + 0.003f),
                    SplatLight.Ink(ramp, 0.95f - 0.5f * k, 2));
            }
        }
    }

    // Instance layout the shaders read; a channel holds eleven bits exactly. COLOR: row + 256 kind, sky light (7 bits)
    // + 128 openness (4 bits), lantern (5 bits, to 2) + 32 bounce (5 bits), and the light's slope along the normal's two
    // tangents (5 bits each, biased by 16; 0 is none). CUSTOM.xy holds the octahedral normal. Rigid splats pack
    // moonlight (+2 for paving) and bend in zw. Creatures use zw for stride and lift, with lift biased by 2 to distinguish
    // it from bend.
    static MultiMesh Pack(IReadOnlyList<Splat> splats, bool creature = false, bool flying = false)
    {
        var data = new float[splats.Count * 20];
        var low = splats[0].Transform.Origin;
        var high = low;
        for (int i = 0, j = 0; i < splats.Count; i++, j += 20)
        {
            var s = splats[i];
            var t = s.Transform;
            // The normal's tangent frame, singular only straight down; gaussian.gdshader builds the same one.
            float fa = 1 / (1 + Mathf.Max(s.Normal.Y, -0.9999f)), fb = -s.Normal.X * s.Normal.Z * fa;
            int su = Mathf.RoundToInt(Mathf.Clamp(s.Slope.Dot(new Vector3(1 - s.Normal.X * s.Normal.X * fa, -s.Normal.X, fb)) * 192, -15, 15));
            int sv = Mathf.RoundToInt(Mathf.Clamp(s.Slope.Dot(new Vector3(fb, -s.Normal.Z, 1 - s.Normal.Z * s.Normal.Z * fa)) * 192, -15, 15));
            WriteInstance(data, j, t.Basis, t.Origin, new Color(s.Row + 256 * s.Kind,
                (int)(Mathf.Clamp(s.Light, 0, 1) * 127.99f) + 128 * (int)(Mathf.Clamp(s.Open, 0, 1) * 15.99f),
                (int)(Mathf.Clamp(s.Lamp, 0, 2) * 15.99f) + 32 * (int)(Mathf.Clamp(s.Bounce, 0, 1) * 31.99f), su == 0 && sv == 0 ? 0 : su + 16 + 32 * (sv + 16)));
            var n = s.Normal / (Mathf.Abs(s.Normal.X) + Mathf.Abs(s.Normal.Y) + Mathf.Abs(s.Normal.Z));
            if (n.Y < 0) n = new Vector3((1 - Mathf.Abs(n.Z)) * (n.X >= 0 ? 1 : -1), 0, (1 - Mathf.Abs(n.X)) * (n.Z >= 0 ? 1 : -1));
            data[j + 16] = n.X; data[j + 17] = n.Z; data[j + 18] = s.Moon + (s.Paved ? 2 : 0);
            data[j + 19] = s.Bend;
            if (creature)
            {
                var p = t.Origin;
                float side = Mathf.Sign(p.X);
                float leg = Mathf.Clamp((0.56f - p.Y) / 0.46f, 0, 1) * (1 - Mathf.SmoothStep(0.26f, 0.34f, Mathf.Abs(p.X)));
                float arm = Mathf.SmoothStep(0.20f, 0.32f, Mathf.Abs(p.X)) * Mathf.Clamp((0.87f - p.Y) / 0.41f, 0, 1);
                // Walkers: stride, lift. Fliers: wingbeat alone.
                data[j + 18] = flying ? 0 : side * (0.20f * leg - 0.16f * arm);
                data[j + 19] = 2 + (flying ? Mathf.SmoothStep(0.15f, 0.47f, Mathf.Abs(p.X)) * 0.22f : side * leg * 0.13f);
            }
            var radius = new Vector3(t.Basis.Row0.Length(), t.Basis.Row1.Length(), t.Basis.Row2.Length()) * 2;
            low = low.Min(t.Origin - radius);
            high = high.Max(t.Origin + radius);
        }
        return new MultiMesh {
            Mesh = SplatMesh, TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true,
            CustomAabb = new Aabb(low, high - low).Grow(creature ? 0.28f : 0.08f), InstanceCount = splats.Count, Buffer = data
        };
    }

    internal static void WriteInstance(float[] data, int j, Basis b, Vector3 p, Color c)
    {
        data[j++] = b.X.X; data[j++] = b.Y.X; data[j++] = b.Z.X; data[j++] = p.X;
        data[j++] = b.X.Y; data[j++] = b.Y.Y; data[j++] = b.Z.Y; data[j++] = p.Y;
        data[j++] = b.X.Z; data[j++] = b.Y.Z; data[j++] = b.Z.Z; data[j++] = p.Z;
        data[j++] = c.R; data[j++] = c.G; data[j++] = c.B; data[j] = c.A;
    }

    static MultiMeshInstance3D Draw(uint layers, MultiMesh? mesh = null) => new() {
        Multimesh = mesh, MaterialOverride = gaussian, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Layers = layers
    };

    // Area-weighted Gaussian mixture. Widen the between-center variance to cover the space between opaque dabs.
    struct Cluster
    {
        public Splat Mean;
        public Vector3 Diagonal, Cross;
        public float Weight;

        public void Add(Splat s)
        {
            var b = s.Transform.Basis;
            var x = b.Row0; var y = b.Row1; var z = b.Row2;
            var diagonal = new Vector3(x.LengthSquared(), y.LengthSquared(), z.LengthSquared());
            var cross = new Vector3(x.Dot(y), x.Dot(z), y.Dot(z));
            float area = diagonal.X + diagonal.Y + diagonal.Z;
            if (Weight == 0) { Mean = s; Diagonal = diagonal; Cross = cross; Weight = area; return; }
            Weight += area;
            float f = area / Weight, spread = 1.5f * f * (1 - f);
            var p = Mean.Transform.Origin; var delta = s.Transform.Origin - p;
            Diagonal = Diagonal.Lerp(diagonal, f) + delta * delta * spread;
            Cross = Cross.Lerp(cross, f) + new Vector3(delta.X * delta.Y, delta.X * delta.Z, delta.Y * delta.Z) * spread;
            Mean = Mean with {
                Transform = new Transform3D(b, p + delta * f), Normal = Mean.Normal.Lerp(s.Normal, f),
                Light = Mathf.Lerp(Mean.Light, s.Light, f), Open = Mathf.Lerp(Mean.Open, s.Open, f), Moon = Mathf.Lerp(Mean.Moon, s.Moon, f),
                Lamp = Mathf.Lerp(Mean.Lamp, s.Lamp, f), Bounce = Mathf.Lerp(Mean.Bounce, s.Bounce, f), Bend = Mathf.Lerp(Mean.Bend, s.Bend, f),
                Slope = Mean.Slope.Lerp(s.Slope, f)
            };
        }

        public readonly Splat Finish() => Mean with {
            Transform = new Transform3D(Factor(Diagonal, Cross), Mean.Transform.Origin), Normal = Mean.Normal.Normalized()
        };
    }

    /// Merges splats that share a cell, a material and a facing. With `above` (the water's level), keeps only what the
    /// water mirrors.
    static List<Splat> Coarsen(IReadOnlyList<Splat> splats, float cell, float? above = null)
    {
        var grid = new Dictionary<(Vector3I, int), Cluster>();
        foreach (var s in splats)
        {
            var p = s.Transform.Origin;
            if (above is { } level && (p.Y < level - 0.2f || s.Kind == Solid && s.Normal.Y > 0.8f)) continue;
            // What glows is fine work: lines and runes keep more of their drawing. A blade of grass merges root to tip.
            float spacing = s.Kind == Glow ? cell * 0.5f : cell;
            var key = (Vector3I)(new Vector3(0.8f * p.X + 0.6f * p.Z, s.Kind == Foliage ? p.Y * 0.2f : p.Y, 0.8f * p.Z - 0.6f * p.X) / spacing).Floor();
            int axis = (int)s.Normal.Abs().MaxAxisIndex();
            int face = axis * 2 + (s.Normal[axis] < 0 ? 1 : 0);
            int tag = s.Row + 256 * (s.Kind + 4 * (face + (s.Paved ? 6 : 0)));
            CollectionsMarshal.GetValueRefOrAddDefault(grid, (key, tag), out _).Add(s);
        }
        return grid.Values.Select(c => c.Finish()).ToList();
    }

    // Lower triangular square root of a covariance. Cross holds xy, xz, yz.
    static Basis Factor(Vector3 d, Vector3 cross)
    {
        float xx = Mathf.Sqrt(Mathf.Max(1e-12f, d.X)), yx = cross.X / xx, zx = cross.Y / xx;
        float yy = Mathf.Sqrt(Mathf.Max(1e-12f, d.Y - yx * yx)), zy = (cross.Z - zx * yx) / yy;
        float zz = Mathf.Sqrt(Mathf.Max(1e-12f, d.Z - zx * zx - zy * zy));
        return new Basis(new Vector3(xx, yx, zx), new Vector3(0, yy, zy), new Vector3(0, 0, zz));
    }

    void Ground(Node3D parent, List<Splat> splats)
    {
        if (splats.Count == 0) return;
        MultiMeshInstance3D Add(MultiMeshInstance3D land)
        {
            land.SetInstanceShaderParameter("land", true);
            parent.AddChild(land);
            return land;
        }
        Add(Detailed(Draw(Land), Levels(splats, out var coarsest)));
        if (mirror != null && Coarsen(coarsest, 0.16f, waterLevel) is { Count: > 0 } reflected) Add(Draw(Mirrored, Pack(reflected)));
    }

    protected static MultiMeshInstance3D Model(string key, bool creature = false)
    {
        if (!Models.TryGetValue(key, out var levels)) Models[key] = levels = Levels(Catalog[key], out _, creature, key == "wisp");
        return Detailed(Draw(Movers), levels);
    }

    // A splat is its covariance, so a stamped one is stored as that covariance's lower-triangular factor: the shader
    // recovers a model's rotation (to turn its normals) from the triangular form, and finds none here.
    static void Stamp(List<Splat> target, string key, Transform3D matrix, float shade, bool paved = false)
    {
        var turn = matrix.Basis.Inverse().Transposed();
        var spin = matrix.Basis.Orthonormalized();
        foreach (var s in Catalog[key])
        {
            var m = matrix.Basis * s.Transform.Basis;
            Vector3 r0 = m.Row0, r1 = m.Row1, r2 = m.Row2;
            target.Add(s with {
                Transform = new Transform3D(Factor(new(r0.Dot(r0), r1.Dot(r1), r2.Dot(r2)), new(r1.Dot(r0), r2.Dot(r0), r2.Dot(r1))), matrix * s.Transform.Origin),
                Normal = (turn * s.Normal).Normalized(), Slope = spin * s.Slope, Light = Mathf.Min(0.999f, s.Light * shade), Paved = paved
            });
        }
    }

    static void Stamp(List<Splat> target, string key, Vector3 at, Vector3 scale, float yaw = 0, float shade = 1f) =>
        Stamp(target, key, new Transform3D(new Basis(Vector3.Up, yaw) * Basis.FromScale(scale), at), shade);

    static void Stamp(List<Splat> target, string key, Vector3 at, float scale = 1, float yaw = 0, float shade = 1f) =>
        Stamp(target, key, at, Vector3.One * scale, yaw, shade);

    // Lantern light baked into each splat; the shader adds it as warm, flickering light.
    static void Lamps(IEnumerable<List<Splat>> chunks, List<Vector3> lamps)
    {
        const float reach = 3.1f;
        foreach (var chunk in chunks)
            for (int i = 0; i < chunk.Count; i++)
            {
                var s = chunk[i];
                if (s.Kind == Glow) continue;
                float gain = 0;
                foreach (var lamp in lamps)
                {
                    var to = lamp - s.Transform.Origin;
                    float d = to.Length() / reach;
                    if (d < 1) gain += (1 - d) * (1 - d) * (0.3f + 0.7f * Mathf.Max(0, s.Normal.Dot(to) / (d * reach + 1e-4f))) * (0.5f + 0.5f * s.Open);
                }
                if (gain > 0) chunk[i] = s with { Lamp = gain };
            }
    }

    public static readonly Vector3 Moon = new Vector3(-0.60f, 0.64f, -0.48f).Normalized();

    // Moonlight on the land, cast once. Sculptures are closed, so only faces turned from the moon go into the depth map
    // along its rays (a lit face then never shadows itself); each splat keeps how much of the moon it sees, and the map
    // goes to the GPU for whatever moves. A second, live view of the same frame holds the depth of the movers.
    void Moonlight(Node3D root, ICollection<List<Splat>> chunks, Aabb bounds)
    {
        const int size = 2048;
        var basis = Basis.LookingAt(-Moon, Vector3.Up);
        var center = bounds.GetCenter();
        float span = 0;
        for (int i = 0; i < 8; i++)
        {
            var corner = bounds.GetEndpoint(i) - center;
            span = Mathf.Max(span, 2 * Mathf.Max(Mathf.Abs(corner.Dot(basis.X)), Mathf.Abs(corner.Dot(basis.Y))));
        }
        var eye = new Transform3D(basis, center + Moon * 32);
        // World to map: xy + 0.5 is the texture coordinate, z the depth along the ray.
        var toMap = new Transform3D(Basis.FromScale(new Vector3(1 / span, -1 / span, -1)), Vector3.Zero) * eye.AffineInverse();
        var depth = new float[size * size];
        Array.Fill(depth, 64);
        foreach (var chunk in chunks)
            foreach (var s in chunk)
            {
                if (s.Kind == Solid && s.Normal.Dot(Moon) > 0.15f) continue;
                var m = toMap * s.Transform.Origin;
                var b = s.Transform.Basis;
                float r = Mathf.Clamp(1.2f * Mathf.Max(b.Row0.Length(), Mathf.Max(b.Row1.Length(), b.Row2.Length())) / span * size, 0.8f, 5);
                float cx = (m.X + 0.5f) * size, cy = (m.Y + 0.5f) * size;
                for (int y = Math.Max(0, (int)(cy - r)); y <= Math.Min(size - 1, (int)(cy + r)); y++)
                    for (int x = Math.Max(0, (int)(cx - r)); x <= Math.Min(size - 1, (int)(cx + r)); x++)
                        if ((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy) <= r * r && m.Z < depth[y * size + x])
                            depth[y * size + x] = m.Z;
            }
        Parallel.ForEach(chunks, chunk =>
        {
            for (int i = 0; i < chunk.Count; i++)
            {
                var s = chunk[i];
                if (s.Kind == Glow) continue;
                var m = toMap * (s.Transform.Origin + s.Normal * 0.05f);
                float cx = (m.X + 0.5f) * size, cy = (m.Y + 0.5f) * size, turn = Noise.H01(i, chunk.Count, 5) * Mathf.Tau, seen = 0;
                // Sixteen taps on a turned spiral: a penumbra a few texels wide.
                for (int k = 0; k < 16; k++)
                {
                    float a = turn + k * 2.39996f, d = 3.2f * Mathf.Sqrt((k + 0.5f) / 16);
                    int x = Math.Clamp((int)(cx + Mathf.Cos(a) * d), 0, size - 1), y = Math.Clamp((int)(cy + Mathf.Sin(a) * d), 0, size - 1);
                    if (depth[y * size + x] > m.Z - 0.06f) seen++;
                }
                chunk[i] = s with { Moon = seen / 16 };
            }
        });
        var bytes = new byte[depth.Length * 4];
        Buffer.BlockCopy(depth, 0, bytes, 0, bytes.Length);
        using var image = Image.CreateFromData(size, size, false, Image.Format.Rf, bytes);
        var cast = View(root, new Vector2I(1024, 1024), Movers | ShadowView, Distant, out var movers);
        cast.Transform = eye;
        (cast.Size, cast.Near, cast.Far) = (span, 0.5f, 64);
        var land = ImageTexture.CreateFromImage(image);
        foreach (var material in new[] { gaussian, inkPost })
        {
            material.SetShaderParameter("u_shadow", toMap);
            material.SetShaderParameter("u_shadow_land", land);
            material.SetShaderParameter("u_moon_dir", Moon);
        }
        gaussian.SetShaderParameter("u_shadow_movers", movers.GetTexture());
        inkPost.SetShaderParameter("u_water", waterLevel);
        inkPost.SetShaderParameter("u_mist", waterMat == null ? 0f : 1.42f);
    }

    // Top-down height of the banks, which the water shoals and foams against.
    static void Shore(ICollection<List<Splat>> chunks, ShaderMaterial water, Vector2 origin, int width, int depth)
    {
        const int density = 9;
        int w = width * density, h = depth * density;
        var top = new byte[w * h];
        foreach (var chunk in chunks)
            foreach (var s in chunk)
            {
                var p = s.Transform.Origin;
                int cell = Math.Clamp((int)((p.Z - origin.Y) * density), 0, h - 1) * w + Math.Clamp((int)((p.X - origin.X) * density), 0, w - 1);
                top[cell] = Math.Max(top[cell], (byte)Math.Clamp((int)((p.Y + 0.6f) * 42), 1, 255));
            }
        using var image = Image.CreateFromData(w, h, false, Image.Format.R8, top);
        water.SetShaderParameter("land", ImageTexture.CreateFromImage(image));
        water.SetShaderParameter("land_bounds", new Vector4(origin.X, origin.Y, width, depth));
    }

    // Scatter pools; repeats weight the draw.
    static readonly string[] Meadow = ["grass0", "grass0", "grass1", "grass1", "flowers0", "flowers0", "flowers1", "flowers1", "flowers2", "bush0", "bush1",
        "mushroom0", "mushroom1", "fern1", "pebbles", "boulder0", "boulder1", "stump", "reeds", "foxfire"];
    static readonly string[] Shoreline = ["cattail", "cattail", "iris", "iris", "reeds", "pebbles", "boulder0", "boulder1", "flowers2", "grass0"];
    static readonly string[] Ruins = ["fern0", "fern1", "mushroom2", "flowers2", "masonry", "foxfire", "grass1", "boulder2", "pebbles"];
    static readonly string[] Undergrowth = ["fern0", "fern1", "mushroom0", "mushroom1", "log", "stump", "grass1", "bush0"];

    static Camera3D Camera(Node3D root, bool horizontal = false)
    {
        var cam = new Camera3D {
            Projection = Fov > 0 ? Camera3D.ProjectionType.Perspective : Camera3D.ProjectionType.Orthogonal, Fov = Mathf.Max(Fov, 1),
            Near = 0.5f, Far = 160, Current = true, Environment = Night, CullMask = Land | Movers | Effect | Screen
        };
        if (horizontal) cam.KeepAspect = Camera3D.KeepAspectEnum.Width;
        // The resolve pass rides on the camera as a fullscreen quad.
        cam.AddChild(new MeshInstance3D {
            Mesh = PostQuad, MaterialOverride = inkPost, ExtraCullMargin = 16384f, Layers = Screen,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        root.AddChild(cam);
        return cam;
    }

    ShaderMaterial Water(Node3D root, Vector3 at, Vector2 size, bool cold = false)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(Assets + "water.gdshader") };
        material.SetShaderParameter("focal", new Vector2(at.X, at.Z - 1.5f));
        material.SetShaderParameter("island", island);
        if (cold)
        {
            material.SetShaderParameter("deep", new Color("030712"));
            material.SetShaderParameter("shoal", new Color("0a1c36"));
            material.SetShaderParameter("sheen", new Color("478cb5"));
            material.SetShaderParameter("shallows", new Color("103256"));
        }
        root.AddChild(new MeshInstance3D {
            Mesh = new PlaneMesh { Size = size }, MaterialOverride = material, Position = at, Layers = Screen,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        waterMat = material;
        waterLevel = at.Y;
        mirror = View(root, new Vector2I(2, 2), Mirrored | Movers | Effect | MirrorView, Plain, out mirrorView);
        material.SetShaderParameter("mirror", mirrorView.GetTexture());
        material.SetShaderParameter("u_moon_dir", Moon);
        gaussian.SetShaderParameter("u_water", at.Y);
        Reflect();
        return material;
    }

    // The mirror camera is the main one reflected in the water plane and turned upside down (so it stays right-handed);
    // the water reads its picture flipped back.
    void Reflect()
    {
        if (mirror == null || !IsInstanceValid(mirror)) return;
        var size = (Vector2I)(GetViewport().GetVisibleRect().Size / 2).Max(Vector2.One * 2);
        if (mirrorView!.Size != size) mirrorView.Size = size;
        var t = camera.GlobalTransform;
        static Vector3 Flip(Vector3 v) => new(v.X, -v.Y, v.Z);
        mirror.Transform = new Transform3D(new Basis(Flip(t.Basis.X), -Flip(t.Basis.Y), Flip(t.Basis.Z)), t.Origin with { Y = 2 * waterLevel - t.Origin.Y });
        (mirror.Projection, mirror.Size, mirror.Fov, mirror.Near, mirror.Far, mirror.KeepAspect, mirror.HOffset, mirror.VOffset) =
            (camera.Projection, camera.Size, camera.Fov, camera.Near, camera.Far, camera.KeepAspect, camera.HOffset, -camera.VOffset);
    }

    static Vector4 island;
    static void Island(Vector2 center, Vector2 radius)
    {
        island = new Vector4(center.X, center.Y, 1 / radius.X, 1 / radius.Y);
        gaussian.SetShaderParameter("u_island", island);
        inkPost.SetShaderParameter("u_island", island);
    }

    static Vector3 Center(int x, int y) => new(x + 0.5f, 0, y + 0.5f);
    public Vector3 Tile(int t) => Center(t % level.W, t / level.W);
    protected static Vector3 FloorAt(int x, int y) => new(x / (float)Content.Tile, 0, y / (float)Content.Tile);
    public Vector2 Project(Vector3 p) => camera.UnprojectPosition(p) * pixelScale;
    Vector3 Ground(Vector2 pixel)
    {
        var origin = camera.ProjectRayOrigin(pixel / pixelScale);
        var ray = camera.ProjectRayNormal(pixel / pixelScale);
        return origin - ray * (origin.Y / ray.Y);
    }

    public int Pick(Vector2 pixel, bool towers, Board board)
    {
        var p = Ground(pixel);
        int x = Mathf.FloorToInt(p.X), z = Mathf.FloorToInt(p.Z);
        int tile = x >= 0 && z >= 0 && x < level.W && z < level.H ? z * level.W + x : -1;
        if (!towers) return tile;
        var ray = camera.ProjectRayNormal(pixel / pixelScale);
        var dir = new Vector2(ray.X, ray.Z) / ray.Y;
        float nearest = -1;
        foreach (int t in board.Pedestals.Keys)
        {
            var baseAt = Tile(t);
            var offset = new Vector2(baseAt.X - p.X, baseAt.Z - p.Z);
            float h = Mathf.Clamp(offset.Dot(dir) / dir.LengthSquared(), 0.1f, 1.75f);
            if ((dir * h - offset).LengthSquared() < 0.36f * 0.36f && h > nearest) { nearest = h; tile = t; }
        }
        return tile;
    }

    public void ResetCamera()
    {
        focus = targetFocus = new Vector3(level.W * 0.5f, 0.55f, level.H * 0.5f);
        yaw = targetYaw = -0.19f; pitch = targetPitch = 0.78f; zoom = targetZoom = 1f;
        FrameCamera();
    }

    public void SetView(float y, float p, float z, Vector3? at = null)
    {
        if (at is { } f) focus = targetFocus = f;
        yaw = targetYaw = y;
        pitch = targetPitch = Mathf.Clamp(p, level == null ? 0.10f : 0.22f, 1.36f);
        zoom = targetZoom = Mathf.Clamp(z, 0.26f, 1.35f);
        FrameCamera();
    }

    public void Orbit(Vector2 delta)
    {
        targetYaw -= delta.X * 0.006f;
        targetPitch = Mathf.Clamp(targetPitch + delta.Y * 0.005f, level == null ? 0.10f : 0.22f, 1.36f);
    }

    public void ZoomAt(Vector2 pixel, float factor)
    {
        var before = Ground(pixel);
        zoom = targetZoom = Mathf.Clamp(targetZoom * factor, 0.26f, 1.35f);
        FrameCamera();
        MoveFocus(before - Ground(pixel));
    }

    public void Pan(Vector2 from, Vector2 to) => MoveFocus(Ground(from) - Ground(to));
    void MoveFocus(Vector3 delta)
    {
        targetFocus.X = Mathf.Clamp(targetFocus.X + delta.X, 0, level.W);
        targetFocus.Z = Mathf.Clamp(targetFocus.Z + delta.Z, 0, level.H);
        focus = targetFocus;
        FrameCamera();
    }

    protected void UpdateCamera(float dt)
    {
        if (camera == null) return;
        float k = 1f - Mathf.Exp(-18f * dt);
        bool moved = Mathf.Abs(targetYaw - yaw) > 1e-4f || Mathf.Abs(targetPitch - pitch) > 1e-4f
            || Mathf.Abs(targetZoom - zoom) > 1e-4f || focus.DistanceSquaredTo(targetFocus) > 1e-6f;
        if (!moved) return;
        yaw = Mathf.Lerp(yaw, targetYaw, k);
        pitch = Mathf.Lerp(pitch, targetPitch, k);
        zoom = Mathf.Lerp(zoom, targetZoom, k);
        focus = focus.Lerp(targetFocus, k);
        FrameCamera();
    }

    // How much of the world the view spans at the focus, along the camera's kept axis.
    float span = 16;

    /// Aims the camera from its orbit angles. A lens stands back far enough to see the span an orthographic view would.
    public void FrameCamera()
    {
        if (camera == null) return;
        var size = GetViewport().GetVisibleRect().Size;
        if (level != null)
        {
            float s = Mathf.Abs(Mathf.Sin(yaw)), c = Mathf.Abs(Mathf.Cos(yaw));
            float width = c * level.W + s * level.H + 1;
            float height = (s * level.W + c * level.H) * Mathf.Sin(pitch) + 2.3f * Mathf.Cos(pitch) + 0.7f;
            float aspect = size.Y / Mathf.Max(size.X, 1);
            float fit = Mathf.Max(width * aspect, height);
            float inspection = Mathf.Max(level.W * aspect, level.H * 0.7f + 2);
            span = Mathf.Lerp(inspection, fit, Mathf.SmoothStep(0.62f, 1, zoom)) * zoom * (Fov > 0 ? 1.06f : 1);
        }
        float away = Fov > 0 ? span / (2 * Mathf.Tan(Mathf.DegToRad(Fov) / 2)) : 60;
        var eye = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch));
        SetDetail(span / Mathf.Max(1, camera.KeepAspect == Camera3D.KeepAspectEnum.Width ? size.X : size.Y));
        camera.Size = span;
        camera.Position = focus + eye * away;
        camera.LookAt(focus);
        if (level == null) camera.TranslateObjectLocal(Vector3.Left * sideShift);
        Reflect();
    }

    public void Load(Level lv)
    {
        LoadCatalog();
        level = lv;
        stage?.QueueFree();
        preview = null;
        previewSpell = null;
        stage = new Node3D { Name = "Battlefield" };
        AddChild(stage);
        sockets.Clear();
        walls.Clear();
        actors.Clear();
        actorPool.Clear();
        fallen.Clear();
        spinners.Clear();
        portals.Clear();
        lanterns.Clear();
        Effects(stage, new Aabb(new Vector3(-8, -2, -8), new Vector3(lv.W + 16, 12, lv.H + 16)));
        camera = Camera(stage);
        Island(new Vector2(lv.W * 0.5f, lv.H * 0.5f), new Vector2(lv.W * 0.56f, lv.H * 0.64f));
        ResetCamera();
        BuildMap(lv, Water(stage, new Vector3(focus.X, -0.47f, focus.Z), new Vector2(150, 150)));
    }

    void BuildMap(Level lv, ShaderMaterial water)
    {
        var chunks = new Dictionary<(int, int), List<Splat>>();
        List<Splat> Chunk(int x, int y)
        {
            var key = (x / 4, y / 4);
            if (!chunks.TryGetValue(key, out var list)) chunks[key] = list = [];
            return list;
        }
        var random = new Random(413 + lv.W * lv.H);
        var lamps = new List<Vector3>();
        float Roll() => random.NextSingle();
        var terrain = string.Concat(lv.Rows).ToCharArray();
        for (int i = 0; i < terrain.Length; i++)
        {
            if (terrain[i] != 'T') continue;
            int x = i % lv.W, z = i / lv.W;
            float dx = Mathf.Abs((x + 0.5f) * 2 / lv.W - 1), dz = Mathf.Abs((z + 0.5f) * 2 / lv.H - 1);
            if (Mathf.Pow(dx, 4) + Mathf.Pow(dz, 4) > 0.59f + 0.52f * Noise.Value(x, z, 2.7f, 81))
                terrain[i] = 'w';
        }
        bool sunkenHead = false;
        char At(int x, int y) => x >= 0 && y >= 0 && x < lv.W && y < lv.H ? terrain[y * lv.W + x] : 'w';
        bool Road(int x, int y) => At(x, y) is '.' or '~' or 'S' or 'G';
        Vector3? Lane(int x, int y) => Road(x + 1, y) ? Vector3.Right : Road(x - 1, y) ? Vector3.Left : Road(x, y + 1) ? Vector3.Back : Road(x, y - 1) ? Vector3.Forward : null;
        // Where the far bank has room, a hall of the old precinct stands on it: the abbey's arch, or the war standard.
        int[] halls = lv.H >= 11 && lv.W >= 19
            ? new[] { 3, 7, lv.W - 6 }.Where(x => !Enumerable.Range(x - 1, 3).Any(i => Enumerable.Range(0, 2).Any(y => Road(i, y) || At(i, y) == 'o'))).ToArray() : [];
        // Ground away from the lanes stands in terraces, climbing toward the back of the island.
        var rise = new int[lv.W * lv.H];
        int Rise(int x, int y) => x >= 0 && y >= 0 && x < lv.W && y < lv.H ? rise[y * lv.W + x] : 0;
        for (int y = 0; y < lv.H; y++)
            for (int x = 0; x < lv.W; x++)
            {
                if (At(x, y) is 'w' or 'o' or 'H' || Road(x, y)) continue;
                int clear = 3;
                for (int j = -2; j <= 2; j++)
                    for (int i = -2; i <= 2; i++)
                        if (Road(x + i, y + j) || At(x + i, y + j) is 'o' or 'H') clear = Math.Min(clear, Math.Max(Math.Abs(i), Math.Abs(j)));
                rise[y * lv.W + x] = Math.Clamp((int)(1.5f * (1 - (y + 0.5f) / lv.H) + 0.9f * Noise.Value(x, y, 3.1f, 57)), 0, clear - 1);
            }
        const float step = 0.4f;
        for (int y = 0; y < lv.H; y++)
            for (int x = 0; x < lv.W; x++)
            {
                char tile = At(x, y);
                var ground = Center(x, y);
                var p = ground + Vector3.Up * (step * Rise(x, y));
                var ink = Chunk(x, y);
                float distance = new Vector2((x + 0.5f) / lv.W - 0.50f, (y + 0.5f) / lv.H - 0.56f).Length();
                float moody = 1.04f - 0.32f * distance + (Roll() - 0.5f) * 0.08f;
                int variant = random.Next(5);
                float yaw = (Roll() - 0.5f) * 0.8f;
                bool lane = Road(x, y);
                if (tile == 'w')
                {
                    if (Roll() < 0.46f) Stamp(ink, "lilies", p + Vector3.Up * -0.455f, 0.75f + 0.42f * Roll(), yaw, moody);
                    if (!sunkenHead && Roll() < 0.1f && At(x, y - 1) != 'w' && At(x, y + 1) == 'w')
                    {
                        sunkenHead = true;
                        Stamp(ink, "colossus_head", p + Vector3.Up * -0.62f, 1.15f, 0.5f + yaw);
                    }
                    continue;
                }
                if (lane)
                {
                    var rotation = new Basis(Vector3.Up, random.Next(4) * Mathf.Pi / 2);
                    var transform = new Transform3D(rotation, p);
                    Stamp(ink, "road" + variant, transform, moody * 1.22f, paved: true);
                    if (!Road(x, y + 1)) Stamp(ink, "kerb", p + new Vector3(0, 0, 0.495f), 1, 0, moody);
                    if (!Road(x, y - 1)) Stamp(ink, "kerb", p + new Vector3(0, 0, -0.495f), 1, Mathf.Pi, moody * 0.87f);
                    if (!Road(x + 1, y)) Stamp(ink, "kerb", p + new Vector3(0.495f, 0, 0), 1, Mathf.Pi / 2, moody);
                    if (!Road(x - 1, y)) Stamp(ink, "kerb", p + new Vector3(-0.495f, 0, 0), 1, -Mathf.Pi / 2, moody * 0.9f);
                }
                // A pad's sod is pressed flat: long grass would bury the slab.
                else Stamp(ink, "bank" + variant, p, new Vector3(1, tile == 'o' ? 0.25f : 1, 0.88f), random.Next(2) * Mathf.Pi, moody * 1.25f);
                // Edges. A bank meets the water as basalt, as a quay where the place is built up, here and there as a stair;
                // a terrace is held by a wall for each step it stands above its neighbour.
                for (int side = 0; side < 4; side++)
                {
                    int dx = side == 2 ? -1 : side == 3 ? 1 : 0, dz = side == 0 ? 1 : side == 1 ? -1 : 0;
                    var outward = new Vector3(dx, 0, dz);
                    float facing = Mathf.Atan2(dx, dz), tone = 0.78f + 0.1f * Noise.H01(x, y, side);
                    if (At(x + dx, y + dz) == 'w')
                    {
                        bool built = lane || tile is 'o' or 'R' or 'I' or 'H';
                        string edge = !built && At(x + 2 * dx, y + 2 * dz) == 'w' && Noise.H01(x * 7 + side, y, 91) < 0.07f ? "steps"
                            : built || Noise.H01(x, y * 5 + side, 93) < 0.22f ? "quay" : "shore";
                        Stamp(ink, edge, ground + outward * (edge == "quay" ? 0.42f : 0.47f), 1, facing, tone);
                    }
                    for (int k = Rise(x + dx, y + dz); k < Rise(x, y); k++)
                        Stamp(ink, "terrace", ground + outward * 0.44f + Vector3.Up * (step * k - 0.02f), 1, facing, tone + 0.12f);
                }
                void Scatter(string[] pool, int count)
                {
                    for (int i = 0; i < count; i++)
                    {
                        string key = pool[random.Next(pool.Length)];
                        Stamp(ink, key, p + new Vector3((Roll() - 0.5f) * 0.8f, -0.08f, (Roll() - 0.5f) * 0.8f),
                            0.75f + 0.45f * Roll(), Roll() * Mathf.Tau, moody * 1.1f);
                    }
                }
                bool Beside(string kinds) => Enumerable.Range(0, 9).Any(n => kinds.Contains(At(x + n % 3 - 1, y + n / 3 - 1)));
                if (tile is '#' or 'I' or 'R' or 'H')
                    Scatter(Beside("w") ? Shoreline : Beside("IRH") ? Ruins : Meadow, tile == '#' ? 2 + random.Next(3) : 2);
                else if (lane && Lane(x, y) == null && Roll() < 0.06f) Scatter(["pebbles"], 1);
                switch (tile)
                {
                    case 'o':
                        Stamp(ink, "pad", p); break;
                    case 'I':
                        Stamp(ink, variant == 0 ? "obelisk" : "pillar", p + Vector3.Up * -0.06f, (Road(x, y - 1) ? 0.55f : 0.88f) * (variant == 0 ? 0.8f : 1), yaw);
                        break;
                    case 'R':
                        if (variant == 0 && Lane(x, y) is { } facing)
                        {
                            Stamp(ink, "shrine", p + Vector3.Up * -0.08f, 0.72f, Mathf.Atan2(facing.X, facing.Z));
                            lamps.Add(p + Vector3.Up * 0.3f + facing * 0.3f);
                        }
                        else if (variant == 1) Stamp(ink, "sarcophagus", p + Vector3.Up * -0.08f, 0.6f, yaw * 2);
                        else Stamp(ink, "ruin", p + Vector3.Up * -0.10f, Road(x, y - 1) ? 0.51f : 0.72f, yaw);
                        break;
                    case 'H':
                        Stamp(ink, "drake", p + Vector3.Up * -0.08f, 0.65f, 0.25f);
                        lamps.Add(p + new Vector3(0.1f, 0.25f, 0.55f));
                        break;
                    case 'T':
                        if (Roll() < 0.84f)
                        {
                            bool nearLane = false;
                            for (int j = -2; j <= 2; j++)
                                for (int i = -2; i <= 2; i++)
                                    if (i * i + j * j <= 5 && (Road(x + i, y + j) || At(x + i, y + j) == 'o')) nearLane = true;
                            // No tree grows into masonry.
                            if (Beside("RIH") || y <= 1 && halls.Any(h => Math.Abs(h - x) <= 1)) break;
                            var offset = new Vector3((Roll() - 0.5f) * 0.57f, -0.10f, (Roll() - 0.5f) * 0.52f);
                            float treeSize = nearLane ? 0.32f + Roll() * 0.30f : 0.70f + Roll() * 0.43f;
                            string species = nearLane && variant < 3 ? "cypress" : variant == 4 && Roll() < 0.6f ? "vesper" : variant == 3 && Roll() < 0.4f ? "emberleaf" : variant < 3 ? "alder" : "spiretree";
                            Stamp(ink, species, p + offset, treeSize, yaw * 6, moody);
                        }
                        Scatter(Undergrowth, 1);
                        break;
                    case 'G':
                    case 'S':
                        float gateYaw = x == 0 ? 0.42f : tile == 'G' ? -0.65f : 0;
                        float size = tile == 'G' ? 1.33f : 1.06f;
                        var iris = p + Vector3.Up * size;
                        Stamp(ink, "gate", p + Vector3.Up * -0.03f, size, gateYaw);
                        Portal(stage, iris, 1.02f * size, gateYaw, tile == 'G' ? Ramp.Astral : Ramp.Rift, tile == 'G' ? 0.28f : -0.35f);
                        break;
                    case '#':
                        if (Lane(x, y) is { } side && (x * 3 + y * 5) % 7 == 0)
                        {
                            var at = p + side * 0.34f + new Vector3(0, -0.06f, 0);
                            Stamp(ink, "lantern", at, 0.82f, yaw, moody);
                            lamps.Add(at + Vector3.Up * 0.8f);
                        }
                        break;
                }
            }
        foreach (int x in halls)
            Stamp(Chunk(x, 1), x == 7 ? "standard" : "abbey", Center(x, 1) + Vector3.Up * (step * Rise(x, 1) - 0.07f), x == 7 ? 1.15f : 0.82f, 0, 0.87f);
        // Beyond the banks: a broken aqueduct along the far side, drowned gateways framing the near corners, lone piers.
        // Each level seats them its own way.
        int seat = string.Concat(lv.Rows).Aggregate(17, (a, c) => unchecked(a * 31 + c)) & 0xffff, bays = 3 + seat % 2;
        bool east = seat % 2 == 0;
        for (int i = 0; i <= bays; i++)
        {
            // A bay owns its left pier; turned about, the run marches (and breaks off) the other way.
            float x = east ? 3.5f + seat % 5 + 2 * i : lv.W - 3.5f - seat % 5 - 2 * i;
            Stamp(Chunk((int)x, -2), i == bays ? "aqueduct_end" : "aqueduct", new Vector3(x, 0, -1.45f), 1, east ? 0 : Mathf.Pi, 0.8f);
        }
        Stamp(Chunk(0, lv.H), "sunken_arch", new Vector3(0.6f + seat % 3 * 0.4f, 0, lv.H + 1.7f), 1, 0.55f, 0.8f);
        Stamp(Chunk(lv.W - 1, lv.H), "sunken_arch", new Vector3(lv.W - 0.9f - seat % 2 * 0.5f, 0, lv.H + 1.3f), 0.85f, Mathf.Pi - 0.7f, 0.75f);
        for (int i = 0; i < 4; i++)
        {
            float a = seat + i * 1.9f;
            var at = new Vector3(lv.W * 0.5f + Mathf.Cos(a) * (lv.W * 0.5f + 1.6f), -0.3f, lv.H * 0.5f + Mathf.Sin(a) * (lv.H * 0.5f + 1.5f));
            Stamp(Chunk((int)at.X, (int)at.Z), "pillar", at, 0.85f + 0.3f * Noise.H01(i, seat, 3), a, 0.75f);
        }
        Lamps(chunks.Values, lamps);
        lanterns.AddRange(lamps);
        // Water throws its light back up under banks, arches and overhangs.
        Parallel.ForEach(chunks.Values, chunk =>
        {
            for (int i = 0; i < chunk.Count; i++)
            {
                var s = chunk[i];
                var p = s.Transform.Origin;
                float lift = 1 - (p.Y - waterLevel) / 1.4f, near = 9;
                if (s.Kind == Glow || lift <= 0) continue;
                int tx = Mathf.FloorToInt(p.X), tz = Mathf.FloorToInt(p.Z);
                for (int z = tz - 2; z <= tz + 2; z++)
                    for (int x = tx - 2; x <= tx + 2; x++)
                        if (At(x, z) == 'w')
                            near = Mathf.Min(near, new Vector2(p.X - Mathf.Clamp(p.X, x, x + 1), p.Z - Mathf.Clamp(p.Z, z, z + 1)).LengthSquared());
                float reach = 1 - Mathf.Sqrt(near) / 1.5f;
                if (reach > 0) chunk[i] = s with { Bounce = reach * reach * Mathf.Min(1, lift) * (0.25f + 0.75f * Mathf.Clamp(0.7f - s.Normal.Y, 0, 1)) };
            }
        });
        Moonlight(stage, chunks.Values, new Aabb(new Vector3(-3, -1.2f, -3), new Vector3(lv.W + 6, 6.5f, lv.H + 6)));
        Shore(chunks.Values, water, new Vector2(-3, -3), lv.W + 6, lv.H + 6);
        foreach (var chunk in chunks.Values) Ground(stage, chunk);
    }

    float titleClock;
    protected static void BindSurfaceMap(ImageTexture texture) => gaussian.SetShaderParameter("surface_map", texture);

    /// Dev view: catalog models in a row on flagstones under a warm and a cool lamp.
    public static SplatScene Gallery(string[] keys, float yaw, float pitch, float span = 0)
    {
        LoadCatalog();
        var root = new SplatScene();
        root.Ready += () =>
        {
            float width = keys.Length * 1.6f;
            Island(new Vector2(0, 0), new Vector2(width, 6));
            root.focus = root.targetFocus = new Vector3(0, keys.Any(k => k.StartsWith("tower_")) ? 1.0f : 0.55f, 0);
            root.camera = Camera(root, true);
            root.span = span > 0 ? span : width + 0.6f;
            if (span > 0) root.focus = root.targetFocus = new Vector3(0, span * 0.24f, 0);
            root.yaw = root.targetYaw = yaw; root.pitch = root.targetPitch = pitch; root.zoom = root.targetZoom = 1;
            root.FrameCamera();
            var ink = new List<Splat>();
            for (int x = -(int)(width / 2) - 1; x <= width / 2; x++)
                for (int z = -1; z <= 1; z++)
                    Stamp(ink, "road" + Math.Abs(x * 3 + z) % 5, Center(x, z), 1);
            for (int i = 0; i < keys.Length; i++)
            {
                var at = new Vector3((i - (keys.Length - 1) * 0.5f) * 1.6f, 0, 0);
                if (Enum.TryParse<Spell>(keys[i], true, out var spell)) Focus(root, spell, 1).Position = at + Vector3.Up * 0.8f;
                else if (keys[i].StartsWith("tower_") && Enum.TryParse(keys[i][6..], true, out spell))
                {
                    var plinth = Model("plinth");
                    plinth.Position = at;
                    root.AddChild(plinth);
                    Focus(root, spell, 0.98f).Position = at + new Vector3(0, 1.44f, -0.06f);
                }
                else if (keys[i] == "gate")
                {
                    Stamp(ink, "gate", at);
                    root.Portal(root, at + Vector3.Up, 1.02f, 0, Ramp.Rift, -0.35f);
                }
                else
                {
                    var model = Model(keys[i], keys[i] is "hollow" or "juggernaut" or "warden" or "tideborn" or "king" or "wisp");
                    model.Position = at;
                    root.AddChild(model);
                }
            }
            root.Moonlight(root, [ink], new Aabb(new Vector3(-width / 2 - 2, -0.5f, -3), new Vector3(width + 4, 5, 6)));
            root.Ground(root, ink);
            root.ClearLights();
            root.AddLight(new Vector3(-width * 0.3f, 1.6f, 1.2f), 4.5f, new Color(1.0f, 0.55f, 0.18f), 1.0f);
            root.AddLight(new Vector3(width * 0.3f, 1.4f, 1.0f), 4.5f, new Color(0.3f, 0.7f, 1.0f), 0.9f);
            root.FlushLights();
            if (root.portals.Count > 0) root.Effects(root, new Aabb(new Vector3(-width, -1, -3), new Vector3(2 * width, 6, 6)));
        };
        return root;
    }

    /// A spell's crest alone and square on, for its HUD icon (Main --icons renders one on black and one on white).
    public static SplatScene Icon(Spell spell, Color background)
    {
        LoadCatalog();
        var root = new SplatScene();
        root.Ready += () =>
        {
            Island(Vector2.Zero, new Vector2(4, 4));
            root.camera = Camera(root, true);
            var env = (Godot.Environment)Night.Duplicate();
            env.BackgroundColor = background;
            env.GlowEnabled = false;
            root.camera.Environment = env;
            root.focus = root.targetFocus = Vector3.Zero;
            root.span = 2.05f; root.zoom = root.targetZoom = 1;
            root.pitch = root.targetPitch = 0.05f;
            root.FrameCamera();
            Focus(root, spell, 1).MaterialOverlay = null; // the icon is the crest alone, without its aura
            root.Moonlight(root, [new List<Splat>()], new Aabb(new Vector3(-2, -2, -2), new Vector3(4, 4, 4)));
            root.ClearLights();
            root.AddLight(new Vector3(-0.9f, 1.0f, 1.5f), 4.5f, new Color(1.0f, 0.82f, 0.58f), 0.95f);
            root.AddLight(new Vector3(1.1f, -0.5f, 1.3f), 4.0f, new Color(0.45f, 0.65f, 1.0f), 0.55f);
            root.FlushLights();
        };
        return root;
    }

    public static SplatScene Reliquary()
    {
        LoadCatalog();
        var root = new SplatScene();
        root.Ready += () =>
        {
            Island(new Vector2(0, -1.2f), new Vector2(5.8f, 4.6f));
            root.focus = root.targetFocus = new Vector3(0, 1.80f, 0);
            root.camera = Camera(root, true);
            root.span = 12.2f;
            root.yaw = root.targetYaw = 0.18f; root.pitch = root.targetPitch = 0.25f; root.zoom = root.targetZoom = 1f;
            root.sideShift = 2.55f;
            root.FrameCamera();
            var water = root.Water(root, new Vector3(-1.45f, -0.38f, 0), new Vector2(36, 42), true);
            var ink = new List<Splat>();
            Stamp(ink, "reliquary", Vector3.Zero, 1.04f, 0.08f);
            Stamp(ink, "abbey", new Vector3(0.7f, -0.25f, -2.9f), new Vector3(1.45f, 1.62f, 1.4f), 0, 0.65f);
            Stamp(ink, "abbey", new Vector3(-3.15f, -0.25f, -3.3f), 1.15f, 0.11f, 0.48f);
            Stamp(ink, "ruin", new Vector3(3.7f, -0.2f, -1.7f), 1.37f, -0.28f, 0.68f);
            root.Portal(root, new Vector3(0.68f, 2.82f, -2.72f), 1.92f, 0, Ramp.Tide, 0.24f);
            Stamp(ink, "vesper", new Vector3(3.38f, -0.30f, -1.76f), 1.68f, 0.68f);
            Stamp(ink, "alder", new Vector3(-2.9f, -0.30f, -2.0f), 1.35f);
            var random = new Random(781);
            for (int i = 0; i < 42; i++)
            {
                float x = -5.4f + 10 * random.NextSingle(), z = -5.8f + 8.4f * random.NextSingle();
                if (new Vector2(x, z).LengthSquared() < 4.2f) continue;
                bool wooded = z < -2.3f || x > 2.65f;
                var p = new Vector3(x, -0.30f, z);
                var key = wooded && i % 3 == 0 ? "spiretree" : i % 7 == 0 ? "lantern" : i % 3 == 1 ? "masonry" : i % 5 == 0 ? "foxfire" : "reeds";
                Stamp(ink, key, p, 0.55f + 0.65f * random.NextSingle(), -1 + 2 * random.NextSingle(), wooded ? 0.66f : 0.84f);
            }
            for (int i = 0; i < 6; i++)
                Stamp(ink, "road" + (i % 3), new Vector3(-0.7f - 0.23f * i, -0.08f - 0.036f * i, 1.8f + 0.42f * i), 1, 0.04f * i, 0.68f);
            root.Moonlight(root, [ink], new Aabb(new Vector3(-9, -1, -9), new Vector3(18, 9, 18)));
            Shore([ink], water, new Vector2(-9, -9), 18, 18);
            root.Ground(root, ink);

            root.Effects(root, new Aabb(new Vector3(-10, -2, -10), new Vector3(20, 12, 20)));
        };
        return root;
    }

    public override void _Process(double dt)
    {
        if (level != null || portals.Count == 0) return; // Battlefield updates in WorldView._Process
        float fdt = (float)dt;
        titleClock += fdt;
        UpdateCamera(fdt);
        UpdateSpinners(fdt);
        if (waterMat == null) { DrawPortals(titleClock); FlushEffects(); return; }
        ClearLights();
        float pulse = 0.85f + 0.15f * Mathf.Sin(titleClock * 2.2f);
        AddLight(new Vector3(0.68f, 2.82f, -2.5f), 5.7f, new Color(0.10f, 0.64f, 0.86f), 1.02f * pulse, 10);
        AddLight(new Vector3(-0.85f, 2.95f, 1.20f), 2.85f, new Color(0.52f, 0.77f, 0.95f), 0.98f, 8);
        AddLight(new Vector3(0.85f, 2.62f, -0.12f), 2.65f, new Color(1.0f, 0.54f, 0.21f), 0.89f, 7);
        float flicker = 0.9f + 0.1f * Mathf.Sin(titleClock * 11) * Mathf.Sin(titleClock * 7.3f);
        AddLight(new Vector3(-1.1f, 0.35f, 1.0f), 2.4f, new Color(1.0f, 0.5f, 0.16f), 0.9f * flicker, 6);
        AddLight(new Vector3(1.2f, 0.35f, 0.9f), 2.4f, new Color(1.0f, 0.5f, 0.16f), 0.8f * flicker, 6);
        for (int i = 0; i < 36; i++)
        {
            float k = Mathf.PosMod(titleClock * 0.22f + i / 36f, 1f);
            float a = i * 2.399f + titleClock * 0.35f;
            float r = 0.9f + 2.8f * Noise.H01(i, 3, 7);
            var p = new Vector3(Mathf.Cos(a) * r, 0.15f + k * 4.4f, Mathf.Sin(a) * r - 0.6f);
            ink.Dot(p, 0.008f + 0.004f * (i % 2), SplatLight.Ink(i % 3 == 0 ? Ramp.Astral : Ramp.Tide, 0.45f + 0.5f * Mathf.Sin(k * Mathf.Pi), 2));
        }
        Motes(new Aabb(new Vector3(-5, 0, -4), new Vector3(10, 5, 6)), titleClock, 160);
        DrawPortals(titleClock);
        FlushLights();
        FlushEffects();
    }

    // Dust adrift in the air over a region: the shader shows a mote only where the moon reaches it, so the motes
    // trace the shafts between the ruins and trees.
    protected void Motes(Aabb region, float time, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float k = Mathf.PosMod(time * (0.012f + 0.02f * Noise.H01(i, 5, 1)) + Noise.H01(i, 7, 2), 1), a = i * 2.4f + time * 0.17f;
            var p = region.Position + region.Size * new Vector3(Noise.H01(i, 1, 3), 1 - k, Noise.H01(i, 2, 4))
                + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a * 1.3f)) * 0.3f - Moon * (k * 1.5f);
            ink.Dot(p, 0.006f + 0.004f * Noise.H01(i, 3, 5), SplatLight.Mote(0.55f + 0.4f * Mathf.Sin(a * 3), 2 * Mathf.Sin(k * Mathf.Pi)));
        }
    }

    protected void UpdateSpinners(float dt)
    {
        foreach (var (ring, speed) in spinners)
            if (IsInstanceValid(ring)) ring.RotateObjectLocal(Vector3.Back, dt * speed);
    }

    static MultiMeshInstance3D Focus(Node3D parent, Spell spell, float size)
    {
        var school = spell.SchoolOf();
        var model = Model(spell.Key());
        model.Scale = Vector3.One * size;
        model.SetInstanceShaderParameter("tint", Pal.Of(school, 1).Lerp(Pal.Of(school, 2), 0.25f));
        Aura(model, Pal.Of(school, 2).SrgbToLinear() with { A = CrestAura });
        parent.AddChild(model);
        return model;
    }

    MultiMeshInstance3D? preview;
    Spell? previewSpell;

    protected void Preview(int tile, Spell? spell)
    {
        if (previewSpell != spell || preview != null && !IsInstanceValid(preview))
        {
            if (IsInstanceValid(preview)) preview!.QueueFree();
            previewSpell = spell;
            preview = spell is { } s ? Focus(stage, s, 0.88f) : null;
        }
        if (preview != null) preview.Position = Tile(tile) + Vector3.Up * 1.18f;
    }

    protected Vector3 CamRight => camera.GlobalBasis.X;
    protected Vector3 CamUp => camera.GlobalBasis.Y;
    protected Vector3 CamBack => camera.GlobalBasis.Z;
    /// The infusion crest keeps station at the viewer's upper right of the carrier, wherever the camera orbits.
    protected Vector3 InfusionAt(int tile, float clock) =>
        Tile(tile) + new Vector3(0, 1.78f + 0.05f * Mathf.Sin(clock * 1.9f + tile), -0.06f) + CamRight * 0.56f + CamBack * 0.2f;

    protected virtual void PedestalChanged(int tile, Socket? socket) { }
    protected void UpdateBoard(Board board, float clock)
    {
        foreach (var (t, socket) in board.Pedestals)
        {
            if (!sockets.TryGetValue(t, out var tower) || tower.Socket != socket)
            {
                tower?.Root.QueueFree();
                var root = new Node3D { Name = $"Pedestal_{t}", Position = Tile(t) };
                stage.AddChild(root);
                root.AddChild(Model("plinth"));
                var focus = Focus(root, socket.Carrier, socket.Mastery ? 1.18f : 0.98f);
                var infusion = socket.Infusion is { } inf && !socket.Mastery ? Focus(root, inf, 0.52f) : null;
                MultiMeshInstance3D? halo = null;
                if (socket.Mastery || socket.Resonance)
                {
                    // Mastery wears a broad halo; Resonance a narrower one.
                    halo = Model("rune_ring");
                    halo.Scale = Vector3.One * (socket.Mastery ? 0.56f : 0.42f);
                    halo.SetInstanceShaderParameter("tint", Pal.Of(socket.School, 2));
                    root.AddChild(halo);
                }
                sockets[t] = tower = new Pedestal(root, socket, focus, infusion, halo);
                PedestalChanged(t, socket);
            }
            float phase = clock * 1.65f + t * 0.84f;
            float hover = 0.08f * Mathf.Sin(phase);
            tower.Focus.Position = new Vector3(0, 1.44f + hover, -0.06f);
            // A slow sway that keeps the crest turned toward the viewer.
            tower.Focus.Rotation = new Vector3(0.08f * Mathf.Sin(phase * 0.5f), yaw + Mathf.Sin(phase * 0.45f) * 0.32f, Mathf.Sin(phase * 0.8f) * 0.05f);
            if (tower.Infusion is { } rune)
            {
                rune.Position = InfusionAt(t, clock) - tower.Root.Position;
                rune.Rotation = new Vector3(0, yaw + Mathf.Sin(phase * 0.45f + 1) * 0.2f, 0);
            }
            if (tower.Halo is { } ring)
            {
                ring.Position = new Vector3(0, 0.78f + hover * 0.4f, 0);
                ring.Rotation = new Vector3(0.12f * Mathf.Sin(phase * 0.7f), clock * 0.65f + t, 0);
            }
        }
        foreach (int t in board.Walls)
        {
            if (walls.ContainsKey(t)) continue;
            var model = Model("wall");
            model.Position = Tile(t);
            stage.AddChild(model);
            walls.Add(t, model);
        }
        expired.Clear();
        foreach (var (t, socket) in sockets)
            if (!board.Pedestals.ContainsKey(t)) { socket.Root.QueueFree(); expired.Add(t); }
        foreach (int t in expired) { sockets.Remove(t); PedestalChanged(t, null); }
        expired.Clear();
        foreach (var (key, model) in walls)
            if (!board.Walls.Contains(key)) { model.QueueFree(); expired.Add(key); }
        foreach (int key in expired) walls.Remove(key);
    }

    Actor AcquireActor(string key)
    {
        if (actorPool.TryGetValue(key, out var stack) && stack.Count > 0)
        {
            var reused = stack.Pop();
            reused.Root.Show();
            reused.Ice.Hide();
            return reused;
        }
        var root = new Node3D();
        var model = Model(key, true);
        model.SetInstanceShaderParameter("rim", HostileRim);
        Aura(model, HostileRim with { A = FoeAura });
        var ice = Model("ice_shard");
        ice.SetInstanceShaderParameter("tint", Pal.Of(School.Frost, 2));
        ice.Hide();
        root.AddChild(model);
        root.AddChild(ice);
        stage.AddChild(root);
        return new Actor(key, root, model, ice);
    }

    void ReleaseActor(Actor actor)
    {
        actor.Root.Hide();
        if (!actorPool.TryGetValue(actor.Key, out var stack)) actorPool[actor.Key] = stack = new();
        stack.Push(actor);
    }

    public void ResetActors()
    {
        foreach (var actor in actors.Values) ReleaseActor(actor);
        foreach (var (body, _) in fallen) body.QueueFree();
        actors.Clear();
        fallen.Clear();
    }

    public void Fall(int id)
    {
        if (actors.Remove(id, out var actor))
        {
            actor.Ice.Hide();
            fallen.Add((actor.Root, 0));
        }
    }

    static float Size(Enemy e) => e.Def.Key switch { "king" => 1.48f, "juggernaut" => 1.12f, "wisp" => 0.90f, _ => 0.86f };
    static float Lift(Enemy e, float clock) => e.Flying ? 0.60f + 0.12f * Mathf.Sin(clock * 4 + e.Id) : 0.01f;
    public static float EnemyHeight(Enemy e, float clock) =>
        Size(e) * (e.Def.Key switch { "king" => 1.46f, "wisp" => 0.88f, "hollow" => 1.06f, _ => 1.22f }) + Lift(e, clock);

    public static Vector3 EnemyAt(Enemy e, float alpha)
    {
        var p = FloorAt(e.PX, e.PY).Lerp(FloorAt(e.X, e.Y), alpha);
        return p + new Vector3((e.Id * 7 % 5 - 2) * 0.047f, 0, (e.Id * 13 % 7 - 3) * 0.038f);
    }

    protected void UpdateActors(World? world, float alpha, float clock, float step, Vector2 shake)
    {
        if (camera.HOffset != shake.X || camera.VOffset != shake.Y)
        {
            camera.HOffset = shake.X;
            camera.VOffset = shake.Y;
            Reflect();
        }
        frame++;
        if (world != null)
            foreach (var e in world.Enemies)
            {
                if (e.Doll) continue;
                if (!actors.TryGetValue(e.Id, out var actor))
                    actors[e.Id] = actor = AcquireActor(e.Def.Key);
                actor.Frame = frame;
                var p = EnemyAt(e, alpha);
                float size = Size(e);
                float stride = e.Frozen == 0 && (e.Flying || e.X != e.PX || e.Y != e.PY) ? clock * (e.Flying ? 9 : 11) + e.Id * 1.95f : 0;
                if (e.X != e.PX || e.Y != e.PY)
                    actor.Angle = Mathf.Atan2(e.X - e.PX, e.Y - e.PY);
                actor.Root.Position = p;
                actor.Model.Position = new Vector3(0, Lift(e, clock) + Mathf.Abs(Mathf.Sin(stride)) * 0.049f, 0);
                actor.Model.Rotation = new Vector3(0, actor.Angle, 0.10f * Mathf.Sin(stride));
                float swing = Mathf.Sin(stride) * size;
                var gait = new Vector4(Mathf.Sin(actor.Angle) * swing, swing, Mathf.Cos(actor.Angle) * swing, e.Flying ? 1 : 0);
                if (actor.Gait != gait) { actor.Model.SetInstanceShaderParameter("gait", gait); actor.Gait = gait; }
                actor.Model.Scale = Vector3.One * size;
                shade.Ellipsoid(p + new Vector3(0.05f, 0.07f, 0.06f), new Vector3(0.16f, 0.004f, 0.14f) * size, new Color(0.16f, 0.17f, 0.30f, 0.9f));
                // A thin hostile ring where it stands (icy when frozen) says whose side it is on without painting over the sculpture.
                if (!e.Flying) ink.Ring(p + Vector3.Up * 0.075f, 0.21f * size, 0.007f, SplatLight.Ink(e.Frozen > 0 ? Ramp.Frost : Ramp.Blood, 0.62f), 14);
                // A frozen foe stands in a cluster of ice.
                actor.Ice.Visible = e.Frozen > 0;
                if (e.Frozen > 0)
                {
                    actor.Ice.Position = new Vector3(0, Lift(e, clock) - 0.02f, 0);
                    actor.Ice.Scale = Vector3.One * (size * 1.35f);
                    actor.Ice.Rotation = new Vector3(0, e.Id * 1.3f, 0);
                }
                var tint = e.Frozen > 0 ? new Color("88d9ff") : e.RedHot ? new Color("ff9270") :
                    e.Blighted > 0 ? new Color("b9cd81") : e.Chill > 0 ? new Color("bcdbfa") : Colors.White;
                if (actor.Tint != tint)
                {
                    // Light on and around the silhouette says whose side it is on: ember red, or ice once frozen.
                    var rim = e.Frozen > 0 ? FrozenRim : HostileRim;
                    actor.Model.SetInstanceShaderParameter("rim", rim);
                    actor.Model.SetInstanceShaderParameter("aura", rim with { A = FoeAura });
                    actor.Model.SetInstanceShaderParameter("tint", tint);
                    actor.Tint = tint;
                }
            }
        expired.Clear();
        foreach (var (id, actor) in actors)
            if (actor.Frame != frame) { ReleaseActor(actor); expired.Add(id); }
        foreach (int id in expired) actors.Remove(id);
        for (int i = fallen.Count - 1; i >= 0; i--)
        {
            var (model, age) = fallen[i];
            age += step;
            if (age >= 0.48f) { model.QueueFree(); fallen.RemoveAt(i); continue; }
            model.Rotation = new Vector3(0, 0, age * 2.7f);
            model.Scale = Vector3.One * (1 - age * 1.9f);
            fallen[i] = (model, age);
        }
    }
}
