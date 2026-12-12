using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace MiniaBus;

/// <summary>
/// Drawing functions (extension methods of MeshBuilder).
/// Every function receives a center / position, a size and a Paint (color).
///
/// Primitives used in the project:
///   Points         -> stars
///   Lines          -> wheel spokes
///   Line Strip     -> the letters of the BUS sign
///   Line Loop      -> window and door frames, steering wheel
///   Triangles      -> rectangles, buildings, mountains of the city, car body
///   Triangle Fan   -> circles and ellipses (sun, moon, wheels, clouds, lamps)
/// </summary>
public static class Shapes
{
    public static Vector2 V(float x, float y) => new Vector2(x, y);

    // ---------------------------------------------------------------- lines

    /// <summary>Line (GL_LINES).</summary>
    public static void Line(this MeshBuilder b, float x1, float y1, float x2, float y2, Paint p)
    {
        b.Begin(PrimitiveType.Lines);
        b.Vertex(x1, y1, p);
        b.Vertex(x2, y2, p);
    }

    /// <summary>Connected lines (GL_LINE_STRIP).</summary>
    public static void LineStrip(this MeshBuilder b, Paint p, params Vector2[] points)
    {
        b.Begin(PrimitiveType.LineStrip);
        foreach (var v in points)
            b.Vertex(v.X, v.Y, p);
    }

    /// <summary>Closed outline (GL_LINE_LOOP).</summary>
    public static void LineLoop(this MeshBuilder b, Paint p, params Vector2[] points)
    {
        b.Begin(PrimitiveType.LineLoop);
        foreach (var v in points)
            b.Vertex(v.X, v.Y, p);
    }

    /// <summary>Rectangle outline (uses a Line Loop).</summary>
    public static void FrameRect(this MeshBuilder b, float x, float y, float w, float h, Paint p) =>
        b.LineLoop(p, V(x, y), V(x + w, y), V(x + w, y + h), V(x, y + h));

    /// <summary>Circle outline (center, radius, color) drawn as a Line Loop.</summary>
    public static void CircleOutline(this MeshBuilder b, float cx, float cy, float r, Paint p, int segments = 16)
    {
        b.Begin(PrimitiveType.LineLoop);
        for (int i = 0; i < segments; i++)
        {
            float a = MathF.Tau * i / segments;
            b.Vertex(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r, p);
        }
    }

    /// <summary>Single points (GL_POINTS).</summary>
    public static void PointSet(this MeshBuilder b, Paint p, params Vector2[] points)
    {
        b.Begin(PrimitiveType.Points);
        foreach (var v in points)
            b.Vertex(v.X, v.Y, p);
    }

    // ------------------------------------------------------------ triangles

    public static void Triangle(this MeshBuilder b, float x1, float y1, float x2, float y2, float x3, float y3, Paint p)
    {
        b.Begin(PrimitiveType.Triangles);
        b.Vertex(x1, y1, p);
        b.Vertex(x2, y2, p);
        b.Vertex(x3, y3, p);
    }

    /// <summary>Rectangle made of two triangles. (x, y) is the top-left corner.</summary>
    public static void Rect(this MeshBuilder b, float x, float y, float w, float h, Paint p)
    {
        b.Begin(PrimitiveType.Triangles);
        b.Vertex(x, y, p);
        b.Vertex(x + w, y, p);
        b.Vertex(x + w, y + h, p);

        b.Vertex(x, y, p);
        b.Vertex(x + w, y + h, p);
        b.Vertex(x, y + h, p);
    }

    /// <summary>Convex polygon, split into triangles.</summary>
    public static void Polygon(this MeshBuilder b, Paint p, params Vector2[] pts)
    {
        b.Begin(PrimitiveType.Triangles);
        for (int i = 1; i < pts.Length - 1; i++)
        {
            b.Vertex(pts[0].X, pts[0].Y, p);
            b.Vertex(pts[i].X, pts[i].Y, p);
            b.Vertex(pts[i + 1].X, pts[i + 1].Y, p);
        }
    }

    /// <summary>Rectangle with rounded corners (triangles only).</summary>
    public static void RoundedRect(this MeshBuilder b, float x, float y, float w, float h, float r, Paint p, int segments = 6)
    {
        b.Rect(x + r, y, w - 2 * r, h, p);
        b.Rect(x, y + r, r, h - 2 * r, p);
        b.Rect(x + w - r, y + r, r, h - 2 * r, p);

        Corner(b, x + r, y + r, r, MathF.PI, p, segments);            // top-left
        Corner(b, x + w - r, y + r, r, 1.5f * MathF.PI, p, segments); // top-right
        Corner(b, x + w - r, y + h - r, r, 0f, p, segments);          // bottom-right
        Corner(b, x + r, y + h - r, r, 0.5f * MathF.PI, p, segments); // bottom-left
    }

    private static void Corner(MeshBuilder b, float cx, float cy, float r, float start, Paint p, int segments)
    {
        b.Begin(PrimitiveType.Triangles);
        for (int i = 0; i < segments; i++)
        {
            float a0 = start + 0.5f * MathF.PI * i / segments;
            float a1 = start + 0.5f * MathF.PI * (i + 1) / segments;
            b.Vertex(cx, cy, p);
            b.Vertex(cx + MathF.Cos(a0) * r, cy + MathF.Sin(a0) * r, p);
            b.Vertex(cx + MathF.Cos(a1) * r, cy + MathF.Sin(a1) * r, p);
        }
    }

    // ----------------------------------------------------- circle / ellipse

    /// <summary>Ellipse (center, two radii, color) drawn as a Triangle Fan.</summary>
    public static void Ellipse(this MeshBuilder b, float cx, float cy, float rx, float ry, Paint p, int segments = 32)
    {
        b.Begin(PrimitiveType.TriangleFan);
        b.Vertex(cx, cy, p);
        for (int i = 0; i <= segments; i++)
        {
            float a = MathF.Tau * i / segments;
            b.Vertex(cx + MathF.Cos(a) * rx, cy + MathF.Sin(a) * ry, p);
        }
    }

    /// <summary>Circle (center, radius, color) drawn as a Triangle Fan.</summary>
    public static void Circle(this MeshBuilder b, float cx, float cy, float r, Paint p, int segments = 32) =>
        b.Ellipse(cx, cy, r, r, p, segments);

    // ------------------------------------------------------------------ text
    // A tiny stroke font. Every letter lives in a 4 x 6 grid and is drawn
    // with one or more Line Strips. Only the letters we need are defined.

    private static readonly Dictionary<char, float[][]> Font = new()
    {
        ['M'] = new[] { new float[] { 0, 6, 0, 0, 2, 3, 4, 0, 4, 6 } },
        ['I'] = new[] { new float[] { 1, 0, 3, 0 }, new float[] { 2, 0, 2, 6 }, new float[] { 1, 6, 3, 6 } },
        ['N'] = new[] { new float[] { 0, 6, 0, 0, 4, 6, 4, 0 } },
        ['B'] = new[] { new float[] { 0, 6, 0, 0, 3, 0, 4, 1, 4, 2, 3, 3, 0, 3 }, new float[] { 3, 3, 4, 4, 4, 5, 3, 6, 0, 6 } },
        ['A'] = new[] { new float[] { 0, 6, 2, 0, 4, 6 }, new float[] { 1, 3.6f, 3, 3.6f } },
        ['U'] = new[] { new float[] { 0, 0, 0, 5, 1, 6, 3, 6, 4, 5, 4, 0 } },
        ['V'] = new[] { new float[] { 0, 0, 2, 6, 4, 0 } },
        ['E'] = new[] { new float[] { 4, 0, 0, 0, 0, 6, 4, 6 }, new float[] { 0, 3, 3, 3 } },
        ['R'] = new[] { new float[] { 0, 6, 0, 0, 3, 0, 4, 1, 4, 2, 3, 3, 0, 3 }, new float[] { 2, 3, 4, 6 } },
        ['S'] = new[] { new float[] { 4, 1, 3, 0, 1, 0, 0, 1, 0, 2, 1, 3, 3, 3, 4, 4, 4, 5, 3, 6, 1, 6, 0, 5 } },
        ['T'] = new[] { new float[] { 0, 0, 4, 0 }, new float[] { 2, 0, 2, 6 } },
        ['Y'] = new[] { new float[] { 0, 0, 2, 3, 4, 0 }, new float[] { 2, 3, 2, 6 } },
    };

    /// <summary>Width of a text in scene units for a given letter height.</summary>
    public static float TextWidth(string text, float height)
    {
        float k = height / 6f;
        return text.Length * 5.6f * k - 1.6f * k;
    }

    /// <summary>Draws text with Line Strips. (x, y) is the top-left corner.</summary>
    public static void Text(this MeshBuilder b, string text, float x, float y, float height, Paint p)
    {
        float k = height / 6f;
        foreach (char ch in text)
        {
            if (Font.TryGetValue(char.ToUpperInvariant(ch), out var strokes))
            {
                foreach (var stroke in strokes)
                {
                    // drawn twice with a tiny offset, so the thin line looks bolder
                    for (int pass = 0; pass < 2; pass++)
                    {
                        b.Begin(PrimitiveType.LineStrip);
                        for (int i = 0; i < stroke.Length; i += 2)
                            b.Vertex(x + stroke[i] * k, y + stroke[i + 1] * k + pass * 0.5f, p);
                    }
                }
            }
            x += 5.6f * k;
        }
    }
}
