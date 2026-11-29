using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GamepadOverlay.Core.Appearance;

/// <summary>
/// Platform-independent 32-bit color stored as four bytes. The canonical text
/// form is <c>#AARRGGBB</c>; <c>#RGB</c> and <c>#RRGGBB</c> are accepted on
/// input and treated as fully opaque. Parsing never throws for user input.
/// </summary>
[JsonConverter(typeof(RgbaColorJsonConverter))]
public readonly struct RgbaColor : IEquatable<RgbaColor>
{
    public RgbaColor(byte r, byte g, byte b, byte a = 255)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }

    public byte R { get; }

    public byte G { get; }

    public byte B { get; }

    public byte A { get; }

    public bool IsOpaque => A == 255;

    public bool IsTransparent => A == 0;

    public static RgbaColor Transparent => new(0, 0, 0, 0);

    public static RgbaColor White => new(255, 255, 255);

    public static RgbaColor Black => new(0, 0, 0);

    /// <summary>Returns the same RGB color with a different alpha byte.</summary>
    public RgbaColor WithAlpha(byte alpha) => new(R, G, B, alpha);

    /// <summary>Multiplies the stored alpha by <paramref name="opacity"/> (0–1).</summary>
    public RgbaColor ScaleAlpha(double opacity)
    {
        if (!double.IsFinite(opacity))
        {
            opacity = 1.0;
        }

        opacity = Math.Clamp(opacity, 0.0, 1.0);
        byte alpha = (byte)Math.Clamp(Math.Round(A * opacity), 0.0, 255.0);
        return new RgbaColor(R, G, B, alpha);
    }

    public static bool TryParse(string? text, out RgbaColor color)
    {
        color = default;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        ReadOnlySpan<char> span = text.AsSpan().Trim();
        if (!span.IsEmpty && span[0] == '#')
        {
            span = span[1..];
        }

        if (span.Length is not (3 or 6 or 8))
        {
            return false;
        }

        uint value = 0;
        foreach (char character in span)
        {
            int digit = HexValue(character);
            if (digit < 0)
            {
                return false;
            }

            value = (value << 4) | (uint)digit;
        }

        switch (span.Length)
        {
            case 3:
            {
                byte r = (byte)(((value >> 8) & 0xF) * 17);
                byte g = (byte)(((value >> 4) & 0xF) * 17);
                byte b = (byte)((value & 0xF) * 17);
                color = new RgbaColor(r, g, b);
                return true;
            }

            case 6:
                color = new RgbaColor(
                    (byte)((value >> 16) & 0xFF),
                    (byte)((value >> 8) & 0xFF),
                    (byte)(value & 0xFF));
                return true;

            default:
                color = new RgbaColor(
                    (byte)((value >> 16) & 0xFF),
                    (byte)((value >> 8) & 0xFF),
                    (byte)(value & 0xFF),
                    (byte)((value >> 24) & 0xFF));
                return true;
        }
    }

    public static RgbaColor Parse(string text)
    {
        if (!TryParse(text, out RgbaColor color))
        {
            throw new FormatException($"'{text}' is not a valid #RGB, #RRGGBB or #AARRGGBB color.");
        }

        return color;
    }

    public override string ToString() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"#{A:X2}{R:X2}{G:X2}{B:X2}");

    public bool Equals(RgbaColor other) =>
        R == other.R && G == other.G && B == other.B && A == other.A;

    public override bool Equals(object? obj) => obj is RgbaColor other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(R, G, B, A);

    public static bool operator ==(RgbaColor left, RgbaColor right) => left.Equals(right);

    public static bool operator !=(RgbaColor left, RgbaColor right) => !left.Equals(right);

    private static int HexValue(char character) => character switch
    {
        >= '0' and <= '9' => character - '0',
        >= 'a' and <= 'f' => character - 'a' + 10,
        >= 'A' and <= 'F' => character - 'A' + 10,
        _ => -1,
    };
}

/// <summary>Serializes <see cref="RgbaColor"/> as a canonical color string.</summary>
public sealed class RgbaColorJsonConverter : JsonConverter<RgbaColor>
{
    public override RgbaColor Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Expected a color string such as #AARRGGBB.");
        }

        string? text = reader.GetString();
        if (!RgbaColor.TryParse(text, out RgbaColor color))
        {
            throw new JsonException($"'{text}' is not a valid color.");
        }

        return color;
    }

    public override void Write(
        Utf8JsonWriter writer,
        RgbaColor value,
        JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}
