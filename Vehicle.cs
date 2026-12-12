using OpenTK.Mathematics;
using static MiniaBus.Shapes;

namespace MiniaBus;

/// <summary>
/// A vehicle = one body mesh + one wheel mesh drawn once per wheel.
/// The bus chassis and the car are the same class with different data.
///
/// The wheels rotate by:   angle = distance / radius
/// so the rotation always matches the speed and stops when the vehicle stops.
/// </summary>
public sealed class Vehicle
{
    public Mesh Body { get; }
    public Mesh Wheel { get; }
    public Vector2[] WheelCenters { get; }
    public float WheelRadius { get; }

    /// <summary>Accumulated wheel angle in radians.</summary>
    public float Roll { get; private set; }

    public Vehicle(Mesh body, Mesh wheel, Vector2[] wheelCenters, float wheelRadius)
    {
        Body = body;
        Wheel = wheel;
        WheelCenters = wheelCenters;
        WheelRadius = wheelRadius;
    }

    /// <summary>
    /// groundSpeed in scene units per second, measured in the vehicle's own
    /// drawing direction: positive = the wheels turn like the vehicle goes forward.
    /// </summary>
    public void Update(float groundSpeed, float deltaTime)
    {
        Roll += groundSpeed * deltaTime / WheelRadius;
        Roll %= MathF.Tau;
    }

    /// <summary>Draws the body, then every wheel rotated around its own center.</summary>
    public void Draw(Shader shader, Matrix4 model)
    {
        shader.SetMatrix4("uModel", model);
        Body.Draw();

        foreach (var c in WheelCenters)
        {
            // Rotation about the wheel center, then move it to its place,
            // then apply the transformation of the whole vehicle.
            Matrix4 wheelModel = Matrix4.CreateRotationZ(Roll)
                               * Matrix4.CreateTranslation(c.X, c.Y, 0f)
                               * model;
            shader.SetMatrix4("uModel", wheelModel);
            Wheel.Draw();
        }
    }

    // ------------------------------------------------------------ factories

    /// <summary>
    /// A wheel centered on (0, 0): tire (Triangle Fan), three diagonal
    /// spokes (Lines), a hub and a red marker so the rotation is visible.
    /// </summary>
    private static Mesh BuildWheel(float r, string hubHex)
    {
        var b = new MeshBuilder();

        b.Circle(0f, 0f, r, Paint.Duo("#222222", "#0E0E12"));

        var spoke = Paint.Duo("#D8D8D8", "#8A8A96");
        for (int k = 0; k < 3; k++)
        {
            float a = k * MathF.PI / 3f;
            float hx = MathF.Cos(a) * r * 0.76f;
            float hy = MathF.Sin(a) * r * 0.76f;
            b.Line(-hx, -hy, hx, hy, spoke);
        }

        b.Circle(0f, 0f, r * 0.18f, Paint.Same(hubHex), 16);
        b.Circle(r * 0.65f, 0f, r * 0.15f, Paint.Same("#E04545"), 12);

        return b.Build();
    }

    /// <summary>
    /// The bus chassis: white body, blue stripes, six big windows, mirror,
    /// headlight, tail light and two wheels. It faces RIGHT.
    /// The door, the seventh window, the driver and the passengers are
    /// separate parts (see Bus.cs), because the door exists on one side only.
    /// Coordinates are in scene units; wheels are at y = 308.
    /// </summary>
    public static Vehicle CreateBusChassis()
    {
        var b = new MeshBuilder();

        // headlight beam (visible only at night, behind the body)
        b.Triangle(464, 288, 620, 256, 620, 322,
                   Paint.Fade("#FFE9A0", 0f, 0.30f, Kind.Lamp));

        // body
        b.RoundedRect(200, 236, 262, 64, 8, Paint.Duo("#EDEDE8", "#7C8499"));

        // six big windows with dark frames
        for (int i = 0; i < 6; i++)
        {
            float x = 210 + 36 * i;
            b.Rect(x, 242, 32, 20, Paint.Duo("#5E7C94", "#26324F"));
            b.FrameRect(x, 242, 32, 20, Paint.Same("#2B3340"));
        }

        // stripes under the windows
        b.Rect(200, 279, 262, 2, Paint.Duo("#1F2A44", "#0F1730"));
        b.Rect(200, 281, 262, 8, Paint.Duo("#9CC8E4", "#4A6A88"));
        b.Rect(200, 289, 262, 11, Paint.Duo("#2F6DB5", "#1C3A6A"));

        // mirror, headlight, tail light
        b.Rect(462, 256, 4, 16, Paint.Same("#2B3340"));
        b.Circle(458, 294, 4, Paint.Duo("#F4E9CF", "#FFF3B8"), 12);
        b.Rect(197, 282, 5, 9, Paint.Duo("#E04545", "#FF4A4A"));

        const float r = 17f;
        return new Vehicle(
            b.Build(),
            BuildWheel(r, "#2F6DB5"),
            new[] { new Vector2(262f, 308f), new Vector2(410f, 308f) },
            r);
    }

    /// <summary>
    /// The small red car. It is drawn facing RIGHT. When it drives to the
    /// left the scene mirrors it (Reflection, scale x by -1).
    /// </summary>
    public static Vehicle CreateCar()
    {
        var b = new MeshBuilder();

        // headlight beam
        b.Triangle(90, 26, 230, 8, 230, 44,
                   Paint.Fade("#FFE9A0", 0f, 0.30f, Kind.Lamp));

        var body = Paint.Duo("#D64545", "#9A3030");
        var glass = Paint.Duo("#BFE3F7", "#2A3A5C");

        b.RoundedRect(0, 14, 88, 22, 6, body);
        b.Polygon(body, V(14, 14), V(26, 0), V(58, 0), V(72, 14));
        b.Polygon(glass, V(20, 14), V(29, 4), V(40, 4), V(40, 14));
        b.Polygon(glass, V(45, 4), V(56, 4), V(66, 14), V(45, 14));

        b.Circle(86, 26, 3, Paint.Duo("#F4E9CF", "#FFF3B8"), 12);
        b.Rect(-2, 22, 4, 7, Paint.Duo("#E04545", "#FF4A4A"));

        const float r = 10f;
        return new Vehicle(
            b.Build(),
            BuildWheel(r, "#F2B632"),
            new[] { new Vector2(22f, 38f), new Vector2(68f, 38f) },
            r);
    }
}
