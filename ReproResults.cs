using System.Diagnostics;
using System.Text;

namespace ScrollIntoViewRepro;

public sealed class ReproResults(ReproOptions options)
{
    const int maximumTraces = 6;

    readonly SortedDictionary<int, (int Total, int Missed)> byRow = [];
    readonly SortedDictionary<int, int> distances = [];
    readonly HashSet<int> tracedDistances = [];
    readonly List<string> traces = [];
    int repaired;
    bool hasHitTrace;

    public void Add(int row, bool isAtTop, int distance, bool isRepaired, string description, LayoutTrace trace)
    {
        var count = byRow.GetValueOrDefault(row);
        byRow[row] = (count.Total + 1, count.Missed + (isAtTop ? 0 : 1));
        if (!isAtTop)
        {
            distances[distance] = distances.GetValueOrDefault(distance) + 1;
            repaired += isRepaired ? 1 : 0;
        }

        if (isAtTop ? !hasHitTrace && count.Total > 0 : traces.Count < maximumTraces && tracedDistances.Add(distance))
        {
            hasHitTrace |= isAtTop;
            traces.Add($"{(isAtTop ? "HIT" : "MISS")} {description}{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", trace.Lines)}");
        }
    }

    public void Save(string path)
    {
        var name = $"{options.Template} {options.Variant} rows {string.Join('-', options.Rows)} delay {options.Delay.TotalMilliseconds} ms";
        var winUIVersion = FileVersionInfo.GetVersionInfo(Path.Combine(AppContext.BaseDirectory, "Microsoft.UI.Xaml.dll")).FileVersion;
        StringBuilder text = new();
        text.AppendLine($"ARM {name} WinUI {winUIVersion} OS {Environment.OSVersion.Version}");
        text.AppendLine($"RESULT {name}: missed {byRow.Values.Sum(static item => item.Missed)} of {byRow.Values.Sum(static item => item.Total)}, a second scroll repaired {repaired}");
        text.AppendLine("JUMPS " + string.Join(", ", byRow.Select(static item => $"to {item.Key} {item.Value.Missed}/{item.Value.Total}")));
        text.AppendLine("WHERE " + string.Join(", ", distances.Select(static item => $"{item.Key:+0;-0;0} rows: {item.Value}")));
        foreach (var trace in traces)
        {
            text.AppendLine(trace);
        }

        File.WriteAllText(path, text.ToString());
    }
}
