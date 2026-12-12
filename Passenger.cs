using OpenTK.Mathematics;
using static MiniaBus.Shapes;

namespace MiniaBus;

public enum PassengerState
{
    Waiting,    // standing near the station
    Walking,    // walking to the bus
    Hidden,     // behind the bus body (he is "getting in")
    Entering,   // appears in a window and grows (Scaling)
    Seated,     // sitting in the window
}

/// <summary>
/// One passenger. He is drawn in two different ways:
///   1. on the sidewalk: a standing figure (body mesh + two legs that rotate)
///   2. inside the bus: only head and shoulders, drawn in a window
/// </summary>
public sealed class Passenger
{
    private const float WalkSpeed = 55f;    // scene units per second
    private const float HiddenTime = 0.7f;  // seconds behind the bus
    private const float EnterTime = 0.5f;   // seconds to grow in the window

    /// <summary>Horizontal position relative to the station.</summary>
    public float OffsetX { get; private set; }

    /// <summary>Seconds after the boarding starts before he starts walking.</summary>
    public float Delay { get; }

    /// <summary>Index (0..5) of the bus window where he sits.</summary>
    public int Window { get; }

    public PassengerState State { get; private set; } = PassengerState.Waiting;

    /// <summary>0..1 while he grows in the window.</summary>
    public float Appear { get; private set; }

    /// <summary>Phase of the walking cycle (radians).</summary>
    public float StepPhase { get; private set; }

    private float _hiddenTimer;

    private readonly Mesh _body;
    private readonly Mesh _leg;
    private readonly Mesh _bust;

    public Passenger(float offsetX, float delay, int window, string shirtHex, bool bag)
    {
        OffsetX = offsetX;
        Delay = delay;
        Window = window;
        _body = BuildBody(shirtHex, bag);
        _leg = BuildLeg();
        _bust = BuildBust(shirtHex, false);
    }

    public bool OnSidewalk => State == PassengerState.Waiting || State == PassengerState.Walking;
    public bool InBus => State == PassengerState.Entering || State == PassengerState.Seated;
    public bool Seated => State == PassengerState.Seated;

    /// <summary>Scale used while he appears in the window (smooth 0 to 1).</summary>
    public float WindowScale => Appear * Appear * (3f - 2f * Appear);

    public Mesh Bust => _bust;

    // ============================================================== UPDATE

    /// <param name="boardClock">Seconds since the boarding started.</param>
    /// <param name="targetOffset">Offset (from the station) where he is behind the bus.</param>
    public void Update(float deltaTime, float boardClock, float targetOffset)
    {
        switch (State)
        {
            case PassengerState.Waiting:
                if (boardClock >= Delay)
                    State = PassengerState.Walking;
                break;

            case PassengerState.Walking:
                OffsetX += WalkSpeed * deltaTime;           // Translation
                StepPhase += deltaTime * 9f;                // legs swing
                if (OffsetX >= targetOffset)
                {
                    OffsetX = targetOffset;
                    State = PassengerState.Hidden;
                    _hiddenTimer = 0f;
                }
                break;

            case PassengerState.Hidden:
                _hiddenTimer += deltaTime;
                if (_hiddenTimer >= HiddenTime)
                {
                    State = PassengerState.Entering;
                    Appear = 0f;
                }
                break;

            case PassengerState.Entering:
                Appear = MathF.Min(1f, Appear + deltaTime / EnterTime);
                if (Appear >= 1f)
                    State = PassengerState.Seated;
                break;
        }
    }

    // =============================================================== DRAW

    /// <summary>Draws the standing figure on the sidewalk.</summary>
    public void Draw(Shader sh, float stationX, float time)
    {
        float x = stationX + OffsetX;

        // small bounce: bigger while walking, tiny while waiting
        float bob = State == PassengerState.Walking
            ? MathF.Abs(MathF.Sin(StepPhase)) * 1.2f
            : 0.5f * MathF.Sin(time * 2f + Window);

        Matrix4 model = Matrix4.CreateTranslation(x, 285f - bob, 0f);   // feet on the sidewalk

        sh.SetMatrix4("uModel", model);
        _body.Draw();

        // ROTATION of each leg around its hip. The two legs swing in opposite directions.
        float swing = State == PassengerState.Walking ? 0.6f * MathF.Sin(StepPhase) : 0f;

        sh.SetMatrix4("uModel", Matrix4.CreateRotationZ(swing)
                              * Matrix4.CreateTranslation(-1.6f, -7f, 0f) * model);
        _leg.Draw();

        sh.SetMatrix4("uModel", Matrix4.CreateRotationZ(-swing)
                              * Matrix4.CreateTranslation(1.6f, -7f, 0f) * model);
        _leg.Draw();
    }

    // ============================================================ BUILDERS

    // Standing figure with its feet on (0, 0). y grows downward, so the head is at y < 0.
    private static Mesh BuildBody(string shirtHex, bool bag)
    {
        var b = new MeshBuilder();
        var shirt = Paint.Auto(shirtHex);
        var skin = Paint.Auto("#F1C9A0");
        var hair = Paint.Auto("#3B2A20");

        // arms: thin slanted quads (OpenGL 3.3 core draws lines only 1 pixel wide)
        b.Polygon(shirt, V(-5.5f, -19), V(-3.5f, -19), V(-5.5f, -10), V(-7.5f, -10));
        b.Polygon(shirt, V(3.5f, -19), V(5.5f, -19), V(7.5f, -10), V(5.5f, -10));

        // torso
        b.RoundedRect(-4.8f, -22f, 9.6f, 15.5f, 3f, shirt);

        if (bag)
            b.Rect(3f, -15f, 6f, 8f, Paint.Auto("#8B5E3C"));

        // head and hair (Triangle Fans)
        b.Circle(0f, -27f, 4.6f, skin, 20);
        b.Ellipse(0f, -29.4f, 4.9f, 3f, hair, 16);

        return b.Build();
    }

    // One leg hanging from the hip, which is (0, 0) of this mesh.
    private static Mesh BuildLeg()
    {
        var b = new MeshBuilder();
        b.Rect(-1.3f, 0f, 2.6f, 8f, Paint.Auto("#2B3A55"));
        b.Rect(-1.8f, 7f, 3.6f, 1.8f, Paint.Same("#1B1B1B"));
        return b.Build();
    }

    /// <summary>
    /// Head and shoulders for a bus window, centered on (0, 0).
    /// The window is 32 x 20, so everything stays inside +-16 and +-10.
    /// The driver also has a cap and a steering wheel (Line Loop).
    /// </summary>
    public static Mesh BuildBust(string shirtHex, bool driver)
    {
        var b = new MeshBuilder();
        var skin = Paint.Auto("#F1C9A0");
        var hair = Paint.Auto(driver ? "#1F2A44" : "#3B2A20");
        var shirt = Paint.Auto(shirtHex);

        // shoulders
        b.Polygon(shirt, V(-10, 10), V(-8, 3.5f), V(-3, 2), V(3, 2), V(8, 3.5f), V(10, 10));

        // head
        b.Circle(0f, -2f, 5.2f, skin, 20);

        if (driver)
        {
            b.Polygon(hair, V(-6, -4), V(-5, -9), V(5, -9), V(6, -4));   // cap
            b.Rect(2.5f, -5f, 7f, 1.8f, hair);                           // brim (to the front)
            b.CircleOutline(11f, 5.5f, 3.6f, Paint.Same("#222222"), 12); // steering wheel
            b.Line(11f, 5.5f, 8f, 9f, Paint.Same("#222222"));            // steering column
        }
        else
        {
            b.Ellipse(0f, -5.6f, 5.4f, 3f, hair, 16);
        }

        return b.Build();
    }
}
