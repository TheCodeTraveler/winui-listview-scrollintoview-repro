using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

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

        if (options.Variant is not "DefaultMinHeight")
        {
            list.ItemContainerStyle = (Style)Root.Resources["CompactRow"];
        }

        var loadedSource = new TaskCompletionSource();
        list.Loaded += (_, _) => loadedSource.TrySetResult();
        ListHost.Children.Clear();
        ListHost.Children.Add(list);
        await loadedSource.Task;

        if (options.Variant is "KeepScrollOffset")
        {
            ((ItemsStackPanel)list.ItemsPanelRoot).ItemsUpdatingScrollMode = ItemsUpdatingScrollMode.KeepScrollOffset;
        }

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

    async Task RunAutomatically(string resultsPath)
    {
        var results = new ReproResults(options);
        var end = DateTime.UtcNow + options.Duration;
        try
        {
            for (var run = 0; DateTime.UtcNow < end; run++)
            {
                var delay = options.Delays[run % options.Delays.Length];
                var list = await ShowNewList();
                var row = 75;

                if (options.Scenario is "Second")
                {
                    await Task.Delay(1500);
                    ScrollToTop(list, row);
                    row = 20;
                }

                await Task.Delay(delay);
                ScrollToTop(list, row);
                await Task.Delay(settleTime);
                var isAtTop = IsAtTop(list, row);
                var firstVisibleRow = ((ItemsStackPanel)list.ItemsPanelRoot).FirstVisibleIndex;
                var description = Describe(list, row);
                ScrollToTop(list, row);
                await Task.Delay(settleTime);
                results.Add(delay, isAtTop, firstVisibleRow - row, wasRepaired: IsAtTop(list, row), description);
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
