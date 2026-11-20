using System;
using Godot;

// Unsorted additive 3D Gaussian splats rebuilt every frame and drawn depth-tested in one batch.
public partial class SplatLight : MultiMeshInstance3D
{
    float[] buffer = new float[256 * 16];
    int count, lowFrames;

    public SplatLight()
    {
        Multimesh = new MultiMesh {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true,
            Mesh = SplatScene.SplatMesh, InstanceCount = 256, VisibleInstanceCount = 0
        };
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://splats/radiance.gdshader"), RenderPriority = 5 };
        CastShadow = ShadowCastingSetting.Off;
    }

    public void Ellipsoid(Vector3 p, Vector3 axes, Color c) => Add(Basis.FromScale(axes), p, c);
    public void Dot(Vector3 p, float radius, Color c) => Ellipsoid(p, Vector3.One * radius, c);

    public void Stroke(Vector3 a, Vector3 b, float width, Color c)
    {
        var delta = b - a;
        float length = delta.Length();
        if (length < 0.0001f) return;
        var y = delta / length;
        var x = (Mathf.Abs(y.Y) < 0.96f ? y.Cross(Vector3.Up) : y.Cross(Vector3.Right)).Normalized();
        Add(new Basis(x * width, delta * 0.54f, x.Cross(y) * width), (a + b) * 0.5f, c);
    }

    void Add(Basis b, Vector3 p, Color c)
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
