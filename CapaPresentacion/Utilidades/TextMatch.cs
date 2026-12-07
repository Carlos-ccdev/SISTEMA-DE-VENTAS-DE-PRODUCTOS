using System.Globalization;

namespace CapaPresentacion.Utilidades
{
    internal static class TextMatch
    {
        // Matches anywhere, ignoring case and accents
        public static bool Contains(object value, string text)
        {
            return CultureInfo.InvariantCulture.CompareInfo.IndexOf(value?.ToString() ?? "", text.Trim(),
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
        }
    }
}
