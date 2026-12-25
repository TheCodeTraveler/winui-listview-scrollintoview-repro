using System.Text;
using Microsoft.UI.Xaml.Controls;

namespace ScrollIntoViewRepro;

public sealed class ReproResults(ReproOptions options)
{
    readonly SortedDictionary<int, (int Total, int Missed)> byDelay = [];
    readonly SortedDictionary<int, int> distances = [];
    readonly List<string> misses = [];
    int repaired;

    public void Add(int delay, bool isAtTop, int distance, bool wasRepaired, string description)
    {
        var count = byDelay.GetValueOrDefault(delay);
        byDelay[delay] = (count.Total + 1, count.Missed + (isAtTop ? 0 : 1));
        if (isAtTop)
        {
            return;
        }

        distances[distance] = distances.GetValueOrDefault(distance) + 1;
        repaired += wasRepaired ? 1 : 0;
        misses.Add($"MISS after {delay} ms: {description}");
    }

    public void Save(string path)
    {
        StringBuilder text = new();
        var winUIVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(ListView).Assembly.Location).FileVersion;
        text.AppendLine($"ARM {options.Scenario} {options.Template} {options.Variant} WinUI {winUIVersion} OS {Environment.OSVersion.Version}");
        text.AppendLine($"RESULT {options.Scenario} {options.Template} {options.Variant}: missed {byDelay.Values.Sum(static item => item.Missed)} of {byDelay.Values.Sum(static item => item.Total)}, a second scroll repaired {repaired}");
        text.AppendLine("DELAYS " + string.Join(", ", byDelay.Select(static item => $"{item.Key} ms {item.Value.Missed}/{item.Value.Total}")));
        text.AppendLine("WHERE " + string.Join(", ", distances.Select(static item => $"{item.Key:+0;-0;0} rows: {item.Value}")));
        foreach (var miss in misses.Take(12))
        {
            text.AppendLine(miss);
        }

        File.WriteAllText(path, text.ToString());
    }
}
