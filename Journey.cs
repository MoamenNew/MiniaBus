namespace MiniaBus;

/// <summary>The stages of the journey. The bus is in exactly ONE stage at a time.</summary>
public enum Phase
{
    Cruise,           // bus in the middle, the world moves left (like the first version)
    StationApproach,  // the station appears, the world slows down, the bus drives out of the screen
    OffScreen,        // short wait outside the screen
    Returning,        // the bus comes back from the right, mirrored, in the upper lane, and stops
    Boarding,         // passengers walk to the bus and appear in its windows
    Departing,        // the world starts moving to the right, the bus speeds up
    CruiseBack,       // like Cruise, but in the opposite direction. It never ends.
}

/// <summary>Where the red car may appear from.</summary>
public enum CarMode
{
    None,
    FromRight,   // before the station: upper lane, drives to the left
    FromLeft,    // after the station: lower lane, drives to the right
}

/// <summary>
/// A State Machine. Every frame Update() does the work of the current phase,
/// and when the phase is finished it moves to the next one. It happens only once.
///
/// It decides four things:
///   WorldVelocity : how fast the world (buildings, road, station) moves.
///                   Positive = to the LEFT (the bus goes right), negative = to the RIGHT.
///   BusGroundSpeed: how fast the bus moves relative to the ground (the wheels use it).
///   BusX          : where the bus is on the screen.
///   Station and passengers: their positions and states.
///
/// Time of the journey runs only while the bus is "running" (play button).
/// </summary>
public sealed class Journey
{
    public const float CruiseSpeed = 200f;

    /// <summary>The station appears this many seconds after the program starts running.</summary>
    public const float StationStartTime = 27.5f;

    public const float StationRestX = 82f;     // where the station stops (left of the screen)
    public const float BusCenterX = 340f;      // the middle of the screen

    private const float ApproachTime = 8f;     // seconds for the world to stop
    private const float OffScreenTime = 0.3f;
    private const float ReturnTime = 5f;       // seconds for the bus to come back and stop
    private const float DepartHold = 0.6f;     // pause after the last passenger sits
    private const float DepartTime = 2.5f;     // seconds for the world to start moving
    private const float CarStopBefore = 3f;    // no new cars in the last seconds before the station
    private const float CarResumeAfter = 3f;   // cars come back this long after the departure

    public Phase Current { get; private set; } = Phase.Cruise;

    public float WorldVelocity { get; private set; }
    public float BusGroundSpeed { get; private set; }
    public float BusX { get; private set; } = BusCenterX;
    public bool BusFacingRight { get; private set; } = true;
    public bool BusInUpperLane { get; private set; }

    public bool StationActive { get; private set; }
    public float StationX { get; private set; }

    public Passenger[] Passengers { get; }

    private float _clock;   // running time before the station (seconds)
    private float _t;       // time inside the current phase
    private float _v0;      // world speed at the moment the approach starts
    private float _hold;

    public Journey()
    {
        // offset from the station, delay before walking, window index, shirt color, bag
        Passengers = new[]
        {
            new Passenger(30f, 1.4f, 2, "#E04545", false),
            new Passenger(68f, 0.7f, 3, "#F2B632", true),
            new Passenger(111f, 0f, 4, "#2F6DB5", false),
        };
    }

    public CarMode CarMode
    {
        get
        {
            if (Current == Phase.Cruise && _clock < StationStartTime - CarStopBefore)
                return CarMode.FromRight;
            if (Current == Phase.CruiseBack && _t > CarResumeAfter)
                return CarMode.FromLeft;
            return CarMode.None;
        }
    }

    // ================================================================ UPDATE

    public void Update(float deltaTime, bool running)
    {
        // The scripted phases freeze completely when the pause button is pressed.
        bool scripted = Current != Phase.Cruise && Current != Phase.CruiseBack;
        if (scripted && !running)
        {
            WorldVelocity = 0f;
            BusGroundSpeed = 0f;
            return;
        }

        switch (Current)
        {
            case Phase.Cruise: UpdateCruise(deltaTime, running); break;
            case Phase.StationApproach: UpdateApproach(deltaTime); break;
            case Phase.OffScreen: UpdateOffScreen(deltaTime); break;
            case Phase.Returning: UpdateReturning(deltaTime); break;
            case Phase.Boarding: UpdateBoarding(deltaTime); break;
            case Phase.Departing: UpdateDeparting(deltaTime); break;
            case Phase.CruiseBack: UpdateCruiseBack(deltaTime, running); break;
        }
    }

    // Normal driving: the speed eases toward the target (easing).
    private void UpdateCruise(float dt, bool running)
    {
        float target = running ? CruiseSpeed : 0f;
        WorldVelocity += (target - WorldVelocity) * MathF.Min(1f, dt * 2f);
        if (!running && WorldVelocity < 0.01f)
            WorldVelocity = 0f;

        BusGroundSpeed = WorldVelocity;     // the bus is fixed on the screen, the ground moves

        if (running)
            _clock += dt;

        if (_clock >= StationStartTime && WorldVelocity > 190f)
            BeginApproach();
    }

    private void BeginApproach()
    {
        _v0 = WorldVelocity;
        _t = 0f;
        Current = Phase.StationApproach;

        // The world slows down at a constant rate and stops after ApproachTime seconds.
        // Distance covered = v0 * T / 2, so the station must start that far to the right
        // of its final place. With v0 = 200 and T = 8 it starts at x = 82 + 800 = 882,
        // just outside the right edge of the screen.
        StationActive = true;
        StationX = StationRestX + _v0 * ApproachTime * 0.5f;
    }

    // The world slows down, but the bus keeps its speed relative to the ground,
    // so it slides to the right and leaves the screen.
    private void UpdateApproach(float dt)
    {
        _t += dt;

        float k = MathF.Max(0f, 1f - _t / ApproachTime);
        WorldVelocity = _v0 * k;                 // linear slow down: v(t) = v0 (1 - t / T)
        BusGroundSpeed = _v0;                    // the bus does not slow down

        StationX -= WorldVelocity * dt;          // the station is part of the ground
        BusX += (BusGroundSpeed - WorldVelocity) * dt;   // screen speed = ground speed - world speed

        if (_t >= ApproachTime)
        {
            WorldVelocity = 0f;
            StationX = StationRestX;
            _t = 0f;
            Current = Phase.OffScreen;
        }
    }

    private void UpdateOffScreen(float dt)
    {
        WorldVelocity = 0f;
        BusGroundSpeed = 0f;

        _t += dt;
        if (_t >= OffScreenTime)
        {
            // The bus comes back from the RIGHT side of the screen, facing LEFT (Reflection),
            // in the UPPER lane (the one next to the sidewalk and the station).
            // It starts as far from the stop as it will travel while slowing down:
            // distance = speed * time / 2.
            BusFacingRight = false;
            BusInUpperLane = true;
            BusX = BusCenterX + CruiseSpeed * ReturnTime * 0.5f;     // 840
            _t = 0f;
            Current = Phase.Returning;
        }
    }

    private void UpdateReturning(float dt)
    {
        _t += dt;

        float k = MathF.Max(0f, 1f - _t / ReturnTime);
        WorldVelocity = 0f;                          // the camera is still
        BusGroundSpeed = -CruiseSpeed * k;           // negative = driving to the left
        BusX += BusGroundSpeed * dt;

        if (_t >= ReturnTime)
        {
            BusX = BusCenterX;
            BusGroundSpeed = 0f;
            _t = 0f;
            _hold = 0f;
            Current = Phase.Boarding;
        }
    }

    private void UpdateBoarding(float dt)
    {
        WorldVelocity = 0f;
        BusGroundSpeed = 0f;
        _t += dt;

        // Where the passengers stop: behind the front end of the bus body.
        float target = BusCenterX - Bus.HalfWidth + 10f - StationRestX;

        bool allSeated = true;
        foreach (var p in Passengers)
        {
            p.Update(dt, _t, target);
            if (!p.Seated)
                allSeated = false;
        }

        if (allSeated)
        {
            _hold += dt;
            if (_hold >= DepartHold)
            {
                _t = 0f;
                Current = Phase.Departing;
            }
        }
    }

    // The bus stays in the middle, the world starts moving to the RIGHT,
    // so the bus seems to drive to the left.
    private void UpdateDeparting(float dt)
    {
        _t += dt;

        float s = Smooth(_t / DepartTime);
        WorldVelocity = -CruiseSpeed * s;            // negative = the world moves right
        BusGroundSpeed = WorldVelocity;

        MoveStation(dt);

        if (_t >= DepartTime)
        {
            _t = 0f;
            Current = Phase.CruiseBack;
        }
    }

    private void UpdateCruiseBack(float dt, bool running)
    {
        float target = running ? -CruiseSpeed : 0f;
        WorldVelocity += (target - WorldVelocity) * MathF.Min(1f, dt * 2f);
        if (!running && MathF.Abs(WorldVelocity) < 0.01f)
            WorldVelocity = 0f;

        BusGroundSpeed = WorldVelocity;

        if (running)
            _t += dt;

        MoveStation(dt);
    }

    // After the departure the station slides to the right, behind the bus, and disappears.
    private void MoveStation(float dt)
    {
        if (!StationActive)
            return;

        StationX -= WorldVelocity * dt;
        if (StationX > 820f)
            StationActive = false;
    }

    // smoothstep
    private static float Smooth(float x)
    {
        if (x <= 0f) return 0f;
        if (x >= 1f) return 1f;
        return x * x * (3f - 2f * x);
    }
}
