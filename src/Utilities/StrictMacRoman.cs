using System.Text;
using MacOSRoman;

namespace MfsReader.Utilities;

/// <summary>
/// Converts the Mac OS Roman strings stored in MFS structures. Encoding refuses NUL and characters Mac OS Roman
/// doesn't have, rather than replacing them.
/// </summary>
internal static class StrictMacRoman
{
    public static string GetString(ReadOnlySpan<byte> value) => MacRoman.GetString(value);

    public static int GetChars(ReadOnlySpan<byte> value, Span<char> destination) => MacRoman.GetChars(value, destination);

    public static int GetBytes(ReadOnlySpan<char> value, Span<byte> destination)
    {
        Validate(value);
        return MacRoman.GetBytes(value, destination);
    }

    public static int GetByteCount(ReadOnlySpan<char> value)
    {
        Validate(value);
        return value.Length;
    }

    private static void Validate(ReadOnlySpan<char> value)
    {
        if (value.Contains('\0'))
        {
            throw new ArgumentException("Value must not contain a null character.", nameof(value));
        }

        int index = MacRoman.IndexOfUnencodable(value);
        if (index >= 0)
        {
            throw new EncoderFallbackException($"Mac OS Roman has no character U+{(int)value[index]:X4}, at index {index}.");
        }
    }
}
