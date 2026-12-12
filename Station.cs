using OpenTK.Mathematics;
using static MiniaBus.Shapes;

namespace MiniaBus;

/// <summary>
/// The bus station on the sidewalk: glass back wall, two posts, a roof,
/// a bench and a blue sign with the word BUS drawn with Line Strips.
///
/// The station is part of the GROUND. It moves with the world: when the world
/// slows down the station slows down with it and stops at the left of the screen.
/// </summary>
public sealed class Station
{
    /// <summary>x of the middle of the shelter in the mesh coordinates.</summary>
    public const float Anchor = 82f;

    private readonly Mesh _mesh;

    public Station()
    {
        _mesh = Build();
    }

    /// <summary>stationX = screen x of the middle of the shelter.</summary>
    public void Draw(Shader sh, float stationX)
    {
        sh.SetMatrix4("uModel", Matrix4.CreateTranslation(stationX - Anchor, 0f, 0f));
        _mesh.Draw();
    }

    private static Mesh Build()
    {
        var b = new MeshBuilder();

        // 1. glass back wall
        b.Rect(36, 236, 94, 48, Paint.Duo("#CFE8F2", "#27425A"));
        b.FrameRect(36, 236, 94, 48, Paint.Duo("#7FA3B8", "#0F1B2B"));

        // 2. two posts
        var post = Paint.Auto("#4A5568");
        b.Rect(34, 230, 4, 56, post);
        b.Rect(128, 230, 4, 56, post);

        // 3. roof (a 4-point polygon) and its edge
        b.Polygon(Paint.Auto("#1F9E9A"), V(26, 234), V(138, 234), V(130, 222), V(34, 222));
        b.Rect(26, 234, 112, 4, Paint.Auto("#157A77"));

        // 4. two small supports and the sign board
        b.Rect(66, 220, 3, 4, post);
        b.Rect(97, 220, 3, 4, post);
        b.RoundedRect(56, 204, 54, 16, 3, Paint.Duo("#2F6DB5", "#5B9BFF", Kind.Lamp));

        // 5. the word BUS: Line Strips (3 letters, 1 to 2 strips each)
        b.Text("BUS", 73.6f, 208.5f, 9f, Paint.Duo("#FFFFFF", "#FFF3B8", Kind.Lamp));

        // 6. bench: seat, back, two legs
        var wood = Paint.Auto("#8B5E3C");
        b.Rect(46, 272, 54, 5, wood);
        b.Rect(46, 264, 54, 3, wood);
        b.Rect(50, 277, 3, 9, Paint.Auto("#6B4A3A"));
        b.Rect(93, 277, 3, 9, Paint.Auto("#6B4A3A"));

        return b.Build();
    }
}
