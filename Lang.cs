using System.Globalization;

namespace HalfMoon;

static class Lang
{
    static bool Spanish => Config.Current.Language == ""
        ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es"
        : Config.Current.Language == "es";

    public static string T(string es, string en) => Spanish ? es : en;
}
