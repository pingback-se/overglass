using System.Globalization;

namespace Overglass
{
    // Svenska på svenska datorer, annars engelska.
    public static class Sprak
    {
        public static bool Svenska = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "sv";
        public static string S(string sv, string en) { return Svenska ? sv : en; }
        public static string Horn(int i) { return i < 0 ? S("egen plats", "own position") : (Svenska ? Hanterare.HornNamn[i] : Hanterare.HornNamnEn[i]); }
        public const string Version = "1.0.0";
    }
}
