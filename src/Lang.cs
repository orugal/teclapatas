using System.Globalization;

namespace Teclapatas
{
    internal static class Lang
    {
        private static readonly bool Spanish =
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";

        public static string T(string es, string en) { return Spanish ? es : en; }
    }
}
