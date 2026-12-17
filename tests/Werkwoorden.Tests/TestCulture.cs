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

        // bUnit waits 1 s by default for timers (auto-next) and async renders. On a slow laptop, while the other
        // tests run in parallel, that is not always enough; a wait that succeeds still returns at once.
        Bunit.BunitContext.DefaultWaitTimeout = TimeSpan.FromSeconds(10);
    }
}
