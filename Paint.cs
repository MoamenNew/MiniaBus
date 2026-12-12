using OpenTK.Mathematics;

namespace MiniaBus;

/// <summary>
/// Tells the vertex shader which cycle value controls the color of a vertex.
/// The numbers must match the "kind" branches in the vertex shader.
/// </summary>
public static class Kind
{
    public const float Normal    = 0f;  // changes with the night value
    public const float Lamp      = 1f;  // lamps / lit windows / headlight beams
    public const float Stars     = 2f;  // stars
    public const float SkyTop    = 3f;  // sky color (uniform from the CPU)
    public const float SkyBottom = 4f;  // horizon color (uniform from the CPU)
    public const float Sun       = 5f;  // sun color (uniform from the CPU)
}

/// <summary>
/// The color information stored in every vertex:
/// a day color, a night color and a kind.
/// </summary>
public readonly struct Paint
{
    public readonly Color4 Day;
    public readonly Color4 Night;
    public readonly float Kind;

    public Paint(Color4 day, Color4 night, float kind = 0f)
    {
        Day = day;
        Night = night;
        Kind = kind;
    }

    // "#RRGGBB" -> Color4
    public static Color4 Hex(string hex, float alpha = 1f)
    {
        int v = Convert.ToInt32(hex.TrimStart('#'), 16);
        return new Color4(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, alpha);
    }

    public static Color4 Mix(Color4 a, Color4 b, float t) =>
        new Color4(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);

    private static readonly Color4 NightTint = Hex("#0F1630");

    /// <summary>Same color all the time.</summary>
    public static Paint Same(string hex, float alpha = 1f) =>
        new Paint(Hex(hex, alpha), Hex(hex, alpha));

    /// <summary>Two explicit colors: one for the day, one for the night.</summary>
    public static Paint Duo(string dayHex, string nightHex, float kind = 0f) =>
        new Paint(Hex(dayHex), Hex(nightHex), kind);

    /// <summary>The night color is made automatically by darkening the day color.</summary>
    public static Paint Auto(string dayHex, float kind = 0f)
    {
        Color4 d = Hex(dayHex);
        return new Paint(d, Mix(d, NightTint, 0.78f), kind);
    }

    /// <summary>Like Auto, but the day color is first made a little darker (roofs, edges).</summary>
    public static Paint AutoShaded(string dayHex, float shade, float kind = 0f)
    {
        Color4 d = Mix(Hex(dayHex), new Color4(0f, 0f, 0f, 1f), shade);
        return new Paint(d, Mix(d, NightTint, 0.78f), kind);
    }

    /// <summary>One color whose transparency changes between day and night.</summary>
    public static Paint Fade(string hex, float dayAlpha, float nightAlpha, float kind = 0f) =>
        new Paint(Hex(hex, dayAlpha), Hex(hex, nightAlpha), kind);

    /// <summary>Color comes entirely from a shader uniform (sky, sun).</summary>
    public static Paint Uniform(float kind) =>
        new Paint(Hex("#000000"), Hex("#000000"), kind);
}
