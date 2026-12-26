using System.Globalization;

namespace ScrollIntoViewRepro;

/// <summary>The settings of an automatic run. Without REPRO_RESULTS, the app waits for a click on its button.</summary>
public sealed record ReproOptions(string? ResultsPath, string Template, string Variant, int[] Rows, TimeSpan Delay, TimeSpan Duration, bool IsScrollingAtLaunch)
{
    public static ReproOptions FromEnvironment() => new(
        Environment.GetEnvironmentVariable("REPRO_RESULTS"),
        Read("REPRO_TEMPLATE", "HiddenDetailRow"),
        Read("REPRO_VARIANT", "Default"),
        [.. Read("REPRO_ROWS", "75").Split(',').Select(static text => int.Parse(text, CultureInfo.InvariantCulture))],
        TimeSpan.FromMilliseconds(int.Parse(Read("REPRO_DELAY", "200"), CultureInfo.InvariantCulture)),
        TimeSpan.FromSeconds(int.Parse(Read("REPRO_SECONDS", "60"), CultureInfo.InvariantCulture)),
        Read("REPRO_SCROLL_AT_LAUNCH", "false") is "true");

    static string Read(string name, string fallback) => Environment.GetEnvironmentVariable(name) is string value && value.Length > 0 ? value : fallback;
}
