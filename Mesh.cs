using OpenTK.Graphics.OpenGL4;

namespace MiniaBus;

/// <summary>
/// Collects vertices on the CPU. Each vertex is 11 floats:
///   position (2) | day color (4) | night color (4) | kind (1)
/// Consecutive shapes that use the same simple primitive (Triangles, Lines,
/// Points) are merged into one draw call. Fans, strips and loops are kept as
/// separate segments.
/// </summary>
public sealed class MeshBuilder
{
    private readonly List<float> _data = new();
    private readonly List<(PrimitiveType Type, int First, int Count)> _segments = new();
    private PrimitiveType? _current;
    private int _first;

    public int VertexCount => _data.Count / Mesh.FloatsPerVertex;

    /// <summary>Start a new primitive (or continue the current one if it can be merged).</summary>
    public void Begin(PrimitiveType type)
    {
        bool mergeable = type == PrimitiveType.Triangles
                      || type == PrimitiveType.Lines
                      || type == PrimitiveType.Points;

        if (_current == type && mergeable)
            return;

        End();
        _current = type;
        _first = VertexCount;
    }

    /// <summary>Close the current primitive segment.</summary>
    public void End()
    {
        if (_current.HasValue)
        {
            int count = VertexCount - _first;
            if (count > 0)
                _segments.Add((_current.Value, _first, count));
            _current = null;
        }
    }

    public void Vertex(float x, float y, in Paint p)
    {
        _data.Add(x);
        _data.Add(y);

        _data.Add(p.Day.R);
        _data.Add(p.Day.G);
        _data.Add(p.Day.B);
        _data.Add(p.Day.A);

        _data.Add(p.Night.R);
        _data.Add(p.Night.G);
        _data.Add(p.Night.B);
        _data.Add(p.Night.A);

        _data.Add(p.Kind);
    }

    /// <summary>Upload the collected vertices to the GPU.</summary>
    public Mesh Build()
    {
        End();
        return new Mesh(_data.ToArray(), _segments.ToArray());
    }
}

/// <summary>
/// A VAO + VBO that can be drawn with any model matrix.
/// The vertex array holds the color attributes that the vertex shader
/// passes on to the fragment shader.
/// </summary>
public sealed class Mesh : IDisposable
{
    public const int FloatsPerVertex = 11;

    private readonly int _vao;
    private readonly int _vbo;
    private readonly (PrimitiveType Type, int First, int Count)[] _segments;

    public Mesh(float[] data, (PrimitiveType Type, int First, int Count)[] segments)
    {
        _segments = segments;

        _vao = GL.GenVertexArray();
        _vbo = GL.GenBuffer();

        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, data.Length * sizeof(float), data, BufferUsageHint.StaticDraw);

        int stride = FloatsPerVertex * sizeof(float);

        // location 0: position (x, y)
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, 0);
        GL.EnableVertexAttribArray(0);

        // location 1: day color (r, g, b, a)
        GL.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, stride, 2 * sizeof(float));
        GL.EnableVertexAttribArray(1);

        // location 2: night color (r, g, b, a)
        GL.VertexAttribPointer(2, 4, VertexAttribPointerType.Float, false, stride, 6 * sizeof(float));
        GL.EnableVertexAttribArray(2);

        // location 3: kind
        GL.VertexAttribPointer(3, 1, VertexAttribPointerType.Float, false, stride, 10 * sizeof(float));
        GL.EnableVertexAttribArray(3);

        GL.BindVertexArray(0);
    }

    public void Draw()
    {
        GL.BindVertexArray(_vao);
        foreach (var s in _segments)
            GL.DrawArrays(s.Type, s.First, s.Count);
    }

    public void Dispose()
    {
        GL.DeleteBuffer(_vbo);
        GL.DeleteVertexArray(_vao);
    }
}
