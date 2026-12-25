using System.Diagnostics;
using System.Globalization;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace ScrollIntoViewRepro;

/// <summary>Records the scroll offset, and the position and height of every row in view, each time the layout changes.</summary>
public sealed class LayoutTrace
{
    readonly ListView list;
    readonly ScrollViewer viewer;
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly List<string> lines = [];
    string lastLayout = string.Empty;

    public LayoutTrace(ListView list)
    {
        this.list = list;
        viewer = FindScrollViewer(list) ?? throw new InvalidOperationException("The list has no ScrollViewer yet.");
        AddLayout();
        list.LayoutUpdated += OnLayoutUpdated;
    }

    public IReadOnlyList<string> Lines => lines;

    public void Stop() => list.LayoutUpdated -= OnLayoutUpdated;

    static ScrollViewer? FindScrollViewer(Microsoft.UI.Xaml.DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if ((child as ScrollViewer ?? FindScrollViewer(child)) is ScrollViewer viewer)
            {
                return viewer;
            }
        }

        return null;
    }

    void OnLayoutUpdated(object? sender, object args) => AddLayout();

    void AddLayout()
    {
        List<string> rows = [];
        for (var row = 0; row < list.Items.Count; row++)
        {
            if (list.ContainerFromIndex(row) is ListViewItem container
                && container.TransformToVisual(list).TransformPoint(default).Y is var top && top > -200 && top < 520)
            {
                rows.Add(string.Create(CultureInfo.InvariantCulture, $"{row}@{top:F0}+{container.ActualHeight:F0}"));
            }
        }

        var layout = string.Create(CultureInfo.InvariantCulture, $"offset {viewer.VerticalOffset:F0} of {viewer.ScrollableHeight:F0}: {string.Join(' ', rows)}");
        if (layout != lastLayout)
        {
            lastLayout = layout;
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"{clock.Elapsed.TotalMilliseconds,6:F1} ms {layout}"));
        }
    }
}
