using System.Diagnostics;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ScrollIntoViewRepro;

public sealed partial class MainWindow : Window
{
    static readonly TimeSpan settleTime = TimeSpan.FromMilliseconds(700);

    readonly ReproOptions options = ReproOptions.FromEnvironment();

    public MainWindow()
    {
        InitializeComponent();
        if (options.ResultsPath is not null)
        {
            Root.Loaded += async (_, _) => await RunAutomatically(options.ResultsPath);
        }
    }

    async void OnScrollClicked(object sender, RoutedEventArgs args)
    {
        var list = await ShowNewList();
        await Task.Delay(200);
        ScrollToTop(list, 75);
        await Task.Delay(settleTime);
        Status.Text = $"Requested row 75. {Describe(list, 75)}";
    }

    async Task<ListView> ShowNewList()
    {
        var list = new ListView
        {
            SelectionMode = ListViewSelectionMode.None,
            ItemTemplate = (DataTemplate)Root.Resources[options.Template],
            ItemsSource = Enumerable.Range(0, 100).Select(static number => new Row(number)).ToList(),
            ShowsScrollingPlaceholders = options.Variant is not "NoPlaceholders"
        };

        if (options.Variant is not ("DefaultMinHeight" or "KeepScrollOffsetDefaultMinHeight"))
        {
            list.ItemContainerStyle = (Style)Root.Resources["CompactRow"];
        }

        if (options.Variant is "KeepScrollOffset" or "KeepScrollOffsetDefaultMinHeight")
        {
            list.ItemsPanel = (ItemsPanelTemplate)Root.Resources["KeepScrollOffsetPanel"];
        }

        var loadedSource = new TaskCompletionSource();
        list.Loaded += (_, _) => loadedSource.TrySetResult();
        ListHost.Children.Clear();
        ListHost.Children.Add(list);
        await loadedSource.Task;
        list.UpdateLayout();

        return list;
    }

    static void ScrollToTop(ListView list, int row) => list.ScrollIntoView(list.Items[row], ScrollIntoViewAlignment.Leading);

    static double? GetTop(ListView list, int row) => list.ContainerFromIndex(row) is ListViewItem container ? container.TransformToVisual(list).TransformPoint(default).Y : null;

    static bool IsAtTop(ListView list, int row) => GetTop(list, row) is double top && Math.Abs(top) < 1.5;

    static string Describe(ListView list, int row)
    {
        var panel = (ItemsStackPanel)list.ItemsPanelRoot;
        var top = GetTop(list, row) is double value ? value.ToString("F0", CultureInfo.InvariantCulture) + " px from the top" : "not realized";
        return $"First visible row: {panel.FirstVisibleIndex}, row {row}: {top}";
    }

    static async Task<bool> WaitUntilAtTop(ListView list, int row)
    {
        var clock = Stopwatch.StartNew();
        var checksInARow = 0;
        while (clock.Elapsed < settleTime && checksInARow < 2)
        {
            await Task.Delay(15);
            checksInARow = IsAtTop(list, row) ? checksInARow + 1 : 0;
        }

        return checksInARow is 2;
    }

    async Task RunAutomatically(string resultsPath)
    {
        var results = new ReproResults(options);
        var end = DateTime.UtcNow + options.Duration;
        try
        {
            while (DateTime.UtcNow < end)
            {
                var list = await ShowNewList();
                foreach (var row in options.Rows)
                {
                    await Task.Delay(options.Delay);
                    var trace = new LayoutTrace(list);
                    ScrollToTop(list, row);
                    var isAtTop = await WaitUntilAtTop(list, row);
                    trace.Stop();
                    var firstVisibleRow = ((ItemsStackPanel)list.ItemsPanelRoot).FirstVisibleIndex;
                    var description = Describe(list, row);
                    var isRepaired = false;
                    if (!isAtTop)
                    {
                        ScrollToTop(list, row);
                        isRepaired = await WaitUntilAtTop(list, row);
                    }

                    results.Add(row, isAtTop, firstVisibleRow - row, isRepaired, description, trace);
                }
            }

            results.Save(resultsPath);
            Environment.Exit(0);
        }
        catch (Exception exception)
        {
            File.WriteAllText(resultsPath, $"CRASH {exception}");
            Environment.Exit(3);
        }
    }
}
