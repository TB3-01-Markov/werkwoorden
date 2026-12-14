using System.Globalization;
using System.Runtime.CompilerServices;

namespace Werkwoorden.Tests;

internal static class TestCulture
{
    /// <summary>Tests assert English interface texts unless a test switches the culture itself.</summary>
    [ModuleInitializer]
    internal static void UseEnglish()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en");
    }
}
