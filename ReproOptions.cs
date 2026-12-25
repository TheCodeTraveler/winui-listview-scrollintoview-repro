using System.Globalization;

namespace ScrollIntoViewRepro;

/// <summary>The settings of an automatic run. Without REPRO_RESULTS, the app waits for a click on its button.</summary>
public sealed record ReproOptions(string? ResultsPath, string Scenario, string Template, string Variant, int[] Delays, TimeSpan Duration)
{
    public static ReproOptions FromEnvironment() => new(
        Environment.GetEnvironmentVariable("REPRO_RESULTS"),
        Read("REPRO_SCENARIO", "First"),
        Read("REPRO_TEMPLATE", "TextRow"),
        Read("REPRO_VARIANT", "Default"),
        [.. Read("REPRO_DELAYS", "200").Split(',').Select(static text => int.Parse(text, CultureInfo.InvariantCulture))],
        TimeSpan.FromSeconds(int.Parse(Read("REPRO_SECONDS", "60"), CultureInfo.InvariantCulture)));

    static string Read(string name, string fallback) => Environment.GetEnvironmentVariable(name) is string value && value.Length > 0 ? value : fallback;
}
