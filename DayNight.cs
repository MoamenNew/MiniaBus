using OpenTK.Mathematics;

namespace MiniaBus;

/// <summary>
/// The day / night cycle. It is driven by TIME, not by the bus: the sun keeps
/// moving even if the bus is stopped.
///
/// Progress goes from 0 to 100 and then starts again (a full day = 40 seconds).
/// From it we compute one angle. The sun sits at that angle on a circle
/// and the moon sits on the opposite side. The "night" value (0..1) is made
/// from the height of the sun and it controls all the color mixing.
/// </summary>
public sealed class DayNight
{
    /// <summary>Seconds that make one full day.</summary>
    private const float CycleSeconds = 40f;

    /// <summary>0..100. Starts at 10 (noon).</summary>
    public float Progress { get; private set; } = 10f;

    /// <summary>Moves the day forward. Called every frame with deltaTime.</summary>
    public void AdvanceTime(float seconds)
    {
        Progress = (Progress + seconds / CycleSeconds * 100f) % 100f;
    }

    /// <summary>Angle of the sun around its pivot (radians).</summary>
    public float Angle => MathF.Tau * (Progress / 100f - 0.1f);

    // 1 = sun at the top, -1 = sun at the bottom
    private float SunHeight => MathF.Cos(Angle);

    /// <summary>0 = full day, 1 = full night.</summary>
    public float Night => Smooth((0.35f - SunHeight) / 0.7f);

    /// <summary>Peaks at 1 during sunset / sunrise (orange sky).</summary>
    public float Dusk => 4f * Night * (1f - Night);

    /// <summary>Lamps and lit windows turn on a bit later than the sky darkens.</summary>
    public float Lamp => Smooth((Night - 0.3f) / 0.4f);

    /// <summary>Stars appear in the deep night.</summary>
    public float Stars => Smooth((Night - 0.4f) / 0.6f);

    public string Stage
    {
        get
        {
            float s = SunHeight;
            if (s > 0.35f) return "Day";
            if (s < -0.35f) return "Night";
            return MathF.Sin(Angle) > 0f ? "Sunset" : "Sunrise";
        }
    }

    // Sky colors are mixed here because the sky is a flat quad whose color
    // also changes with the orange tint of the sunset.
    private static readonly Vector4 DayTop = V("#8EC9F0");
    private static readonly Vector4 NightTop = V("#0B1230");
    private static readonly Vector4 DuskTop = V("#6B5B9A");
    private static readonly Vector4 DayBottom = V("#B9E0F5");
    private static readonly Vector4 NightBottom = V("#16204A");
    private static readonly Vector4 DuskBottom = V("#F29A5E");
    private static readonly Vector4 SunDay = V("#FFC83D");
    private static readonly Vector4 SunDusk = V("#FF7A3D");

    public Vector4 SkyTop =>
        Vector4.Lerp(Vector4.Lerp(DayTop, NightTop, Night), DuskTop, 0.35f * Dusk);

    public Vector4 SkyBottom =>
        Vector4.Lerp(Vector4.Lerp(DayBottom, NightBottom, Night), DuskBottom, 0.6f * Dusk);

    public Vector4 SunColor => Vector4.Lerp(SunDay, SunDusk, Dusk);

    private static Vector4 V(string hex)
    {
        Color4 c = Paint.Hex(hex);
        return new Vector4(c.R, c.G, c.B, 1f);
    }

    // smoothstep: 0 below 0, 1 above 1, smooth in between
    private static float Smooth(float x)
    {
        if (x <= 0f) return 0f;
        if (x >= 1f) return 1f;
        return x * x * (3f - 2f * x);
    }
}
