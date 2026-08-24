using System.Text;

namespace LevelDbManaged.Chromium;

/// <summary>Provides <see cref="Encoding.GetEncoding(string)"/>-based Latin-1 on target frameworks without <c>Encoding.Latin1</c> (added in .NET 5).</summary>
internal static class EncodingCompat
{
#if NET
    public static Encoding Latin1 => Encoding.Latin1;
#else
    public static Encoding Latin1 { get; } = Encoding.GetEncoding("ISO-8859-1");
#endif
}
