using OpenTK.Mathematics;
using static MiniaBus.Shapes;

namespace MiniaBus;

/// <summary>
/// The bus = chassis (body + wheels) + door OR seventh window + driver +
/// passengers in the windows.
///
/// The door exists on ONE side only (the side that faces the sidewalk).
/// When the bus drives to the right we see the door side, so the door is drawn.
/// After the bus turns around and drives to the left we see the other side,
/// which has no door: a seventh window is drawn in its place.
/// </summary>
public sealed class Bus
{
    /// <summary>x of the middle of the body in the mesh coordinates (body is 200..462).</summary>
    public const float CenterX = 331f;

    /// <summary>Half of the body width.</summary>
    public const float HalfWidth = 131f;

    private const float WindowY = 252f;     // vertical center of the windows

    public Vehicle Chassis { get; }

    private readonly Mesh _door;
    private readonly Mesh _seventhWindow;
    private readonly Mesh _driver;

    public Bus()
    {
        Chassis = Vehicle.CreateBusChassis();
        _door = BuildDoor();
        _seventhWindow = BuildSeventhWindow();
        _driver = Passenger.BuildBust("#3A6EA5", true);
    }

    /// <summary>x of the center of window number index (0 = rear ... 5 = front).</summary>
    public static float WindowCenterX(int index) => 210f + 36f * index + 16f;

    /// <param name="model">Transformation of the whole bus (position and mirror).</param>
    public void Draw(Shader sh, Matrix4 model, bool facingRight, IReadOnlyList<Passenger> passengers)
    {
        Chassis.Draw(sh, model);

        // door on the passenger side, or a window when that side is not visible
        sh.SetMatrix4("uModel", model);
        if (facingRight)
            _door.Draw();
        else
            _seventhWindow.Draw();

        // the driver sits in window 5. Because he is drawn with the bus matrix,
        // he is mirrored with the bus and the steering wheel stays at the front.
        sh.SetMatrix4("uModel", Matrix4.CreateTranslation(WindowCenterX(5), WindowY, 0f) * model);
        _driver.Draw();

        // passengers grow from the center of their window: SCALING
        foreach (var p in passengers)
        {
            if (!p.InBus)
                continue;

            sh.SetMatrix4("uModel", Matrix4.CreateScale(MathF.Max(p.WindowScale, 0.001f))
                                  * Matrix4.CreateTranslation(WindowCenterX(p.Window), WindowY, 0f)
                                  * model);
            p.Bust.Draw();
        }
    }

    // ============================================================ BUILDERS

    private static Mesh BuildDoor()
    {
        var b = new MeshBuilder();
        b.Rect(426, 240, 32, 56, Paint.Duo("#DADAD4", "#6A7288"));
        b.Rect(430, 244, 24, 48, Paint.Duo("#5E7C94", "#26324F"));
        b.FrameRect(430, 244, 24, 48, Paint.Same("#2B3340"));
        return b.Build();
    }

    // Same size and spacing as the other six windows (426 = 210 + 36 * 6).
    private static Mesh BuildSeventhWindow()
    {
        var b = new MeshBuilder();
        b.Rect(426, 242, 32, 20, Paint.Duo("#5E7C94", "#26324F"));
        b.FrameRect(426, 242, 32, 20, Paint.Same("#2B3340"));
        return b.Build();
    }
}
