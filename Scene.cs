using OpenTK.Mathematics;
using static MiniaBus.Shapes;

namespace MiniaBus;

/// <summary>
/// The whole world: sky, sun, moon, stars, clouds, two layers of city
/// buildings, sidewalk with trees and lamps, a bus station with passengers,
/// a two-lane road, the bus, a passing car, and the on-screen buttons.
///
/// WHO MOVES WHAT
///   Journey  (State Machine) decides the speed of the world, the position of
///            the bus and the station, and the passengers.
///   Scene    only moves the layers by that speed, draws everything in the right
///            order and moves the red car.
///
/// Transformations (all done by a matrix in the vertex shader):
///   Translation : scrolling layers, car, bus, station, walking passengers
///   Rotation    : wheels, sun and moon, the legs of the passengers
///   Scaling     : sun glow, lamp glow, passengers appearing in the bus windows
///   Shearing    : tree crowns sway left and right
///   Reflection  : the red car (driving left) and the whole bus when it turns around
///
/// Draw order is back to front (painter's algorithm), so the buttons are
/// drawn last and the vehicles pass BEHIND them.
/// </summary>
public sealed class Scene
{
    // size of the scene in scene units (the window keeps this aspect ratio)
    public const float W = 680f;
    public const float H = 380f;

    private const float Base = 262f;        // ground line of the buildings
    private const float CarSpeed = 330f;    // car speed relative to the road

    // The sun and the moon turn around this point (hidden behind the buildings).
    private static readonly Vector2 SunPivot = new Vector2(340f, 190f);
    private const float SunRadius = 140f;

    private readonly DayNight _dayNight = new DayNight();
    private readonly Journey _journey = new Journey();

    // meshes
    private readonly Mesh _sky;
    private readonly Mesh[] _stars;
    private readonly Mesh _sunHalo, _sunCore, _moon;
    private readonly Mesh _clouds, _far, _near;
    private readonly Mesh _sidewalk, _props, _crown, _lampHalo;
    private readonly Mesh _road, _dashes;
    private readonly Mesh _playButton, _pauseButton;

    private readonly Station _station;
    private readonly Bus _bus;
    private readonly Vehicle _car;

    // animation state
    private float _time;           // seconds since start
    private float _distance;       // how far the world has moved (negative = moved the other way)
    private float _busTravel;      // total distance of the bus, only for the bounce

    private readonly Random _random = new Random();
    private bool _carActive;
    private bool _carMovesLeft;
    private float _carX;
    private float _carTimer = 1.5f;
    private CarMode _lastCarMode = CarMode.FromRight;

    public string Stage => _dayNight.Stage;
    public string Status => _dayNight.Stage + " | " + _journey.Current;

    public Scene()
    {
        _sky = BuildSky();
        _stars = BuildStars();
        _sunHalo = BuildDisc(46f, Paint.Fade("#FFE08A", 0.6f, 0.6f));
        _sunCore = BuildDisc(34f, Paint.Uniform(Kind.Sun));
        _moon = BuildMoon();
        _clouds = BuildClouds();
        _far = BuildFar();
        _near = BuildNear();
        _sidewalk = BuildSidewalk();
        _props = BuildProps();
        _crown = BuildCrown();
        _lampHalo = BuildDisc(22f, Paint.Fade("#FFE9A0", 0f, 0.25f, Kind.Lamp));
        _road = BuildRoad();
        _dashes = BuildDashes();
        _playButton = BuildPlayButton();
        _pauseButton = BuildPauseButton();

        _station = new Station();
        _bus = new Bus();
        _car = Vehicle.CreateCar();
    }

    // ================================================================ UPDATE

    /// <summary>Moves everything. deltaTime is in seconds.</summary>
    public void Update(float deltaTime, Input input)
    {
        _time += deltaTime;

        // 1. the State Machine decides the world speed, the bus and the station
        _journey.Update(deltaTime, input.Running);

        // 2. the world moves by that speed (negative speed = the other direction)
        _distance += _journey.WorldVelocity * deltaTime;

        // 3. the day moves with TIME, so the sun moves even if the bus is stopped
        _dayNight.AdvanceTime(deltaTime);

        // 4. wheels. When the bus is drawn mirrored (facing left) the picture of
        //    the wheel is mirrored too, so the sign of the speed is flipped.
        float g = _journey.BusGroundSpeed;
        _busTravel += MathF.Abs(g) * deltaTime;
        _bus.Chassis.Update(_journey.BusFacingRight ? g : -g, deltaTime);

        UpdateCar(deltaTime);
    }

    // Before the station: the car comes from the RIGHT in the upper lane and drives left.
    // After the station : the car comes from the LEFT in the lower lane and drives right.
    // In between there are no cars, so nobody crosses the passengers.
    private void UpdateCar(float deltaTime)
    {
        float wv = _journey.WorldVelocity;
        CarMode mode = _journey.CarMode;

        if (mode != _lastCarMode)
        {
            _lastCarMode = mode;
            _carTimer = 2f;
        }

        if (_carActive)
        {
            if (_carMovesLeft)
            {
                _carX -= (CarSpeed + wv) * deltaTime;      // _carX = right edge
                if (_carX < 0f)
                    EndCar();
            }
            else
            {
                _carX += (CarSpeed - wv) * deltaTime;      // _carX = left edge
                if (_carX > W + 20f)
                    EndCar();
            }

            _car.Update(CarSpeed, deltaTime);
        }
        else if (mode != CarMode.None)
        {
            _carTimer -= deltaTime;
            if (_carTimer <= 0f)
            {
                _carActive = true;
                _carMovesLeft = mode == CarMode.FromRight;
                _carX = _carMovesLeft ? W + 100f : -100f;  // just outside the screen
            }
        }
    }

    private void EndCar()
    {
        _carActive = false;
        _carTimer = 5f + (float)_random.NextDouble() * 7f;   // wait 5 to 12 seconds
    }

    // ================================================================== DRAW

    public void Draw(Shader sh, Input input)
    {
        var dn = _dayNight;

        // values from the day/night cycle -> shader
        sh.SetFloat("uNight", dn.Night);
        sh.SetFloat("uLamp", dn.Lamp);
        sh.SetFloat("uStars", dn.Stars);
        sh.SetVector4("uSkyTop", dn.SkyTop);
        sh.SetVector4("uSkyBot", dn.SkyBottom);
        sh.SetVector4("uSun", dn.SunColor);
        sh.SetFloat("uAlpha", 1f);
        sh.SetFloat("uPointSize", 1f);
        sh.SetMatrix4("uModel", Matrix4.Identity);

        // 1. sky
        _sky.Draw();

        // 2. stars (Points). The size changes with time so they twinkle.
        for (int i = 0; i < _stars.Length; i++)
        {
            sh.SetFloat("uPointSize", 2.2f + 1.6f * MathF.Sin(_time * 3f + i * 2.1f));
            _stars[i].Draw();
        }
        sh.SetFloat("uPointSize", 1f);

        // 3. sun and moon: ROTATION around a pivot.
        //    Order: move up to the orbit radius, rotate, move to the pivot.
        Matrix4 sunOrbit = Matrix4.CreateTranslation(0f, -SunRadius, 0f)
                         * Matrix4.CreateRotationZ(dn.Angle)
                         * Matrix4.CreateTranslation(SunPivot.X, SunPivot.Y, 0f);
        Matrix4 moonOrbit = Matrix4.CreateTranslation(0f, -SunRadius, 0f)
                          * Matrix4.CreateRotationZ(dn.Angle + MathF.PI)   // opposite side
                          * Matrix4.CreateTranslation(SunPivot.X, SunPivot.Y, 0f);

        float pulse = 1f + 0.06f * MathF.Sin(_time * 2f);                   // SCALING
        sh.SetMatrix4("uModel", Matrix4.CreateScale(pulse) * sunOrbit);
        _sunHalo.Draw();
        sh.SetMatrix4("uModel", sunOrbit);
        _sunCore.Draw();
        sh.SetMatrix4("uModel", moonOrbit);
        _moon.Draw();

        // 4. clouds drift slowly (TRANSLATION)
        DrawTiled(sh, _clouds, Mod(_distance * 0.08f + _time * 4f, 800f), 800f);

        // 5. city: far layer is slow, near layer is faster (PARALLAX)
        DrawTiled(sh, _far, Mod(_distance * 0.25f, W), W);
        DrawTiled(sh, _near, Mod(_distance * 0.60f, W), W);

        // 6. sidewalk, then trees and lamps (they move with the road)
        sh.SetMatrix4("uModel", Matrix4.Identity);
        _sidewalk.Draw();

        float propsOffset = Mod(_distance, W);
        DrawTiled(sh, _props, propsOffset, W);

        for (int copy = 0; copy < 2; copy++)
        {
            float shift = copy * W - propsOffset;

            // tree crowns sway: SHEARING (x grows with y)
            int treeIndex = 0;
            foreach (float treeX in new[] { 40f, 400f })
            {
                float sway = 0.1f * MathF.Sin(_time * 2f + treeIndex + copy * 2f);
                sh.SetMatrix4("uModel", Shear(sway) * Matrix4.CreateTranslation(treeX + shift, 256f, 0f));
                _crown.Draw();
                treeIndex++;
            }

            // lamp glow pulses: SCALING
            float glow = 1f + 0.05f * MathF.Sin(_time * 3f);
            foreach (float lampX in new[] { 215f, 620f })
            {
                sh.SetMatrix4("uModel", Matrix4.CreateScale(glow) * Matrix4.CreateTranslation(lampX + shift, 224f, 0f));
                _lampHalo.Draw();
            }
        }

        // 7. the bus station and the passengers waiting or walking on the sidewalk
        if (_journey.StationActive)
        {
            _station.Draw(sh, _journey.StationX);
            foreach (var p in _journey.Passengers)
            {
                if (p.OnSidewalk)
                    p.Draw(sh, _journey.StationX, _time);
            }
        }

        // 8. road with scrolling dashes
        sh.SetMatrix4("uModel", Matrix4.Identity);
        _road.Draw();
        sh.SetMatrix4("uModel", Matrix4.CreateTranslation(-Mod(_distance, 60f), 0f, 0f));
        _dashes.Draw();

        // 9. the two vehicles. The one in the UPPER lane is farther, so it is drawn first.
        if (_journey.BusInUpperLane)
        {
            DrawBus(sh);
            DrawCar(sh);
        }
        else
        {
            DrawCar(sh);
            DrawBus(sh);
        }

        // 10. buttons on top of everything. The active one is brighter.
        sh.SetMatrix4("uModel", Matrix4.Identity);
        sh.SetFloat("uAlpha", input.Running ? 0.45f : 1f);
        _playButton.Draw();
        sh.SetFloat("uAlpha", input.Running ? 1f : 0.45f);
        _pauseButton.Draw();
        sh.SetFloat("uAlpha", 1f);
    }

    private void DrawBus(Shader sh)
    {
        float x = _journey.BusX;
        if (x + 140f < 0f || x - 140f > W)
            return;                                         // outside the screen

        // tiny bounce while the bus drives
        float bob = MathF.Abs(_journey.BusGroundSpeed) > 5f ? MathF.Sin(_busTravel * 0.35f) * 0.8f : 0f;
        float laneY = (_journey.BusInUpperLane ? 9f : 30f) + bob;

        Matrix4 model;
        if (_journey.BusFacingRight)
        {
            model = Matrix4.CreateTranslation(x - Bus.CenterX, laneY, 0f);
        }
        else
        {
            // REFLECTION around the middle of the bus:
            // 1) move the middle of the bus to (0, 0)
            // 2) mirror it (x becomes -x)
            // 3) move it to its place on the screen
            model = Matrix4.CreateTranslation(-Bus.CenterX, 0f, 0f)
                  * Matrix4.CreateScale(-1f, 1f, 1f)
                  * Matrix4.CreateTranslation(x, laneY, 0f);
        }

        _bus.Draw(sh, model, _journey.BusFacingRight, _journey.Passengers);
    }

    private void DrawCar(Shader sh)
    {
        if (!_carActive)
            return;

        Matrix4 model;
        if (_carMovesLeft)
        {
            // REFLECTION: the car is drawn facing right, so mirror it and drive it to the left
            model = Matrix4.CreateScale(-1f, 1f, 1f) * Matrix4.CreateTranslation(_carX, 284f, 0f);
        }
        else
        {
            // lower lane, drives to the right, no mirror
            model = Matrix4.CreateTranslation(_carX, 307f, 0f);
        }

        _car.Draw(sh, model);
    }

    /// <summary>Draws a mesh twice side by side so the layer can scroll forever.</summary>
    private static void DrawTiled(Shader sh, Mesh mesh, float offset, float period)
    {
        sh.SetMatrix4("uModel", Matrix4.CreateTranslation(-offset, 0f, 0f));
        mesh.Draw();
        sh.SetMatrix4("uModel", Matrix4.CreateTranslation(period - offset, 0f, 0f));
        mesh.Draw();
    }

    /// <summary>Remainder that is never negative (the world can move in both directions).</summary>
    private static float Mod(float x, float m)
    {
        float r = x % m;
        return r < 0f ? r + m : r;
    }

    /// <summary>Shear matrix: x' = x + k * y.</summary>
    private static Matrix4 Shear(float k) =>
        new Matrix4(1f, 0f, 0f, 0f,
                    k, 1f, 0f, 0f,
                    0f, 0f, 1f, 0f,
                    0f, 0f, 0f, 1f);

    // =============================================================== BUILDERS

    private static Mesh BuildSky()
    {
        var b = new MeshBuilder();
        b.Rect(0, 0, W, Base, Paint.Uniform(Kind.SkyTop));
        b.Rect(0, 160, W, Base - 160, Paint.Uniform(Kind.SkyBottom));
        return b.Build();
    }

    private static readonly Vector2[] StarPositions =
    {
        V(60, 40), V(130, 110), V(200, 50), V(260, 95), V(320, 35), V(390, 80),
        V(440, 45), V(480, 120), V(560, 60), V(620, 115), V(90, 150), V(350, 140),
        V(520, 25), V(640, 30), V(170, 90), V(590, 150),
    };

    // Stars are split in 3 groups; each group twinkles with a different phase.
    private static Mesh[] BuildStars()
    {
        var meshes = new Mesh[3];
        var paint = Paint.Fade("#FFFFFF", 0f, 1f, Kind.Stars);
        for (int g = 0; g < 3; g++)
        {
            var b = new MeshBuilder();
            for (int i = g; i < StarPositions.Length; i += 3)
                b.PointSet(paint, StarPositions[i]);
            meshes[g] = b.Build();
        }
        return meshes;
    }

    // A disc centered on (0, 0). The model matrix moves it.
    private static Mesh BuildDisc(float radius, Paint paint)
    {
        var b = new MeshBuilder();
        b.Circle(0, 0, radius, paint);
        return b.Build();
    }

    // The moon is a disc with a second disc (sky color) that cuts the crescent.
    private static Mesh BuildMoon()
    {
        var b = new MeshBuilder();
        b.Circle(0, 0, 34, Paint.Same("#F3F1DC"));
        b.Circle(14, -9, 30, Paint.Uniform(Kind.SkyTop));
        return b.Build();
    }

    private static Mesh BuildClouds()
    {
        var b = new MeshBuilder();
        var white = Paint.Fade("#FFFFFF", 1f, 0.15f);
        b.Ellipse(110, 60, 40, 13, white);
        b.Ellipse(134, 49, 26, 13, white);
        b.Ellipse(350, 100, 34, 11, white);
        b.Ellipse(372, 90, 22, 11, white);
        b.Ellipse(640, 40, 30, 10, white);
        b.Ellipse(520, 120, 28, 9, white);
        return b.Build();
    }

    // Far buildings: simple muted blocks behind the near ones.
    private static Mesh BuildFar()
    {
        var b = new MeshBuilder();
        var list = new (float X, float W, float Top, string Color)[]
        {
            (0, 70, 120, "#B9C6D6"), (70, 70, 90, "#C8BFD3"), (140, 75, 130, "#CFC3B0"),
            (215, 75, 100, "#B5CBC3"), (290, 70, 125, "#D6BFC0"), (360, 80, 95, "#AEBFD8"),
            (440, 70, 130, "#B9C6D6"), (510, 80, 105, "#C8BFD3"), (590, 90, 115, "#CFC3B0"),
        };
        foreach (var f in list)
            b.Rect(f.X, f.Top, f.W, Base - f.Top, Paint.Auto(f.Color));
        return b.Build();
    }

    // Near buildings: colorful, with an awning, a shop window, upper windows
    // (some lit at night), a roof, and a DOOR in some of them.
    private static Mesh BuildNear()
    {
        var b = new MeshBuilder();

        var list = new (float X, float W, float Top, string Color, string Awning, bool HasDoor, string DoorColor)[]
        {
            (0,   100, 150, "#E07A5F", "#C0392B", true,  "#6B4A3A"),
            (100, 115, 110, "#6BA3BE", "#E9A23B", false, ""),
            (215, 105, 165, "#F2CC8F", "#2C7A7B", true,  "#2F5D62"),
            (320, 120, 120, "#D98BA0", "#3D5A99", false, ""),
            (440, 110, 170, "#81B29A", "#8E4585", true,  "#7A3B3B"),
            (550, 130, 135, "#B8A9C9", "#C0392B", false, ""),
        };

        for (int bi = 0; bi < list.Length; bi++)
        {
            var (x, w, top, color, awning, hasDoor, doorColor) = list[bi];

            // body and roof
            var roof = Paint.AutoShaded(color, 0.2f);
            b.Rect(x, top, w, Base - top, Paint.Auto(color));
            b.Rect(x - 2, top - 5, w + 4, 6, roof);
            if (bi == 1 || bi == 4)
                b.Rect(x + 8, top - 14, 14, 9, roof);          // roof tank

            // striped awning above the shop
            b.Rect(x, Base - 38, w, 8, Paint.Auto(awning));
            for (float sx = x + 10; sx < x + w; sx += 20)
                b.Rect(sx, Base - 38, MathF.Min(10f, x + w - sx), 8, Paint.Auto("#F4F4F4"));

            // shop window (narrower when the building has a door)
            bool shopLit = bi != 1 && bi != 4;
            var shop = shopLit ? Paint.Duo("#CBE0EC", "#FFD97A", Kind.Lamp)
                               : Paint.Duo("#CBE0EC", "#2A3556");
            float shopW = hasDoor ? w - 42f : w - 16f;
            b.Rect(x + 8, Base - 28, shopW, 20, shop);
            b.FrameRect(x + 8, Base - 28, shopW, 20, Paint.Duo("#5A6670", "#10162A"));

            // the door at the bottom of the building
            if (hasDoor)
            {
                float dx = x + w - 28f;
                float dy = Base - 26f;
                b.Rect(dx - 2, Base - 2, 24, 2, Paint.Auto("#9A9486"));                    // step
                b.Rect(dx, dy, 20, 26, Paint.Auto(doorColor));                              // door
                b.Rect(dx + 4, dy + 4, 12, 8, Paint.Duo("#CBE0EC", "#FFD97A", Kind.Lamp)); // door glass
                b.FrameRect(dx, dy, 20, 26, Paint.Same("#2B1D14"));                         // frame (line loop)
                b.Circle(dx + 16, dy + 16, 1.8f, Paint.Same("#E9C46A"), 10);                // knob
            }

            // upper windows in rows and columns
            for (float wy = top + 12f; wy < Base - 52f; wy += 24f)
            {
                for (float wx = x + 10f; wx + 14f <= x + w - 4f; wx += 24f)
                {
                    int col = (int)((wx - x) / 24f);
                    int row = (int)((wy - top) / 24f);
                    bool lit = ((bi * 5 + col * 3 + row * 7) % 5) < 2;

                    var paint = lit ? Paint.Duo("#CBE0EC", "#FFD97A", Kind.Lamp)
                                    : Paint.Duo("#CBE0EC", "#2A3556");
                    b.Rect(wx, wy, 14, 16, paint);
                }
            }
        }

        return b.Build();
    }

    private static Mesh BuildSidewalk()
    {
        var b = new MeshBuilder();
        b.Rect(0, Base, W, 28, Paint.Duo("#B7B0A2", "#2B2D38"));
        b.Rect(0, 288, W, 2, Paint.Duo("#8E887C", "#1C1D26"));
        return b.Build();
    }

    // Tree trunks, lamp poles + bulbs, bushes. One tile is 680 units wide.
    private static Mesh BuildProps()
    {
        var b = new MeshBuilder();

        var trunk = Paint.Duo("#7A5230", "#2E2A22");
        b.Rect(36, 252, 8, 36, trunk);
        b.Rect(396, 252, 8, 36, trunk);

        var pole = Paint.Duo("#5A606E", "#3A3F4D");
        b.Rect(212, 226, 6, 62, pole);
        b.Rect(617, 226, 6, 62, pole);

        // bulbs are Triangle Fans; they turn on with the lamp value
        var bulb = Paint.Duo("#C9CDD6", "#FFE9A0", Kind.Lamp);
        b.Circle(215, 224, 7, bulb, 20);
        b.Circle(620, 224, 7, bulb, 20);

        var bush = Paint.Duo("#4FA043", "#2B6A47");
        b.Triangle(300, 288, 310, 268, 320, 288, bush);
        b.Triangle(314, 288, 323, 272, 332, 288, bush);
        b.Triangle(520, 288, 530, 268, 540, 288, bush);

        return b.Build();
    }

    // Crown of a tree, with its base on (0, 0). The model matrix shears it.
    private static Mesh BuildCrown()
    {
        var b = new MeshBuilder();
        b.Triangle(0, -42, -24, 0, 24, 0, Paint.Duo("#2F8F46", "#14402A"));
        return b.Build();
    }

    private static Mesh BuildRoad()
    {
        var b = new MeshBuilder();
        b.Rect(0, 290, W, 90, Paint.Duo("#4A4F57", "#20232B"));
        var edge = Paint.Duo("#D8D8D8", "#6A6F78");
        b.Rect(0, 292, W, 2, edge);
        b.Rect(0, 376, W, 2, edge);
        return b.Build();
    }

    // Dashes of the center line. The period is 60, so the scene can move
    // them by (distance % 60) and they repeat without a jump.
    private static Mesh BuildDashes()
    {
        var b = new MeshBuilder();
        var white = Paint.Duo("#F4F4F4", "#C9C9C9");
        for (float x = 0f; x <= 740f; x += 60f)
            b.Rect(x, 332, 36, 4, white);
        return b.Build();
    }

    private static Mesh BuildPlayButton()
    {
        var b = new MeshBuilder();
        b.RoundedRect(8, 292, 44, 44, 8, Paint.Same("#1F9E9A"));
        b.Triangle(22, 303, 22, 325, 40, 314, Paint.Same("#FFFFFF"));
        return b.Build();
    }

    private static Mesh BuildPauseButton()
    {
        var b = new MeshBuilder();
        b.RoundedRect(60, 292, 44, 44, 8, Paint.Same("#D64545"));
        b.Rect(71, 303, 7, 22, Paint.Same("#FFFFFF"));
        b.Rect(86, 303, 7, 22, Paint.Same("#FFFFFF"));
        return b.Build();
    }
}
