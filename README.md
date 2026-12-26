# WinUI 3: `ListView.ScrollIntoView` stops at the wrong row when rows have no minimum height

`ListView.ScrollIntoView(item, ScrollIntoViewAlignment.Leading)` can leave the requested row far from the top when the `ListViewItem` style sets `MinHeight="0"`. A second call repairs it.

Reported as [microsoft/microsoft-ui-xaml#13713](https://github.com/microsoft/microsoft-ui-xaml/issues/13713), with the root cause and workarounds.

| Row 75 requested, `MinHeight="0"` | Same, with `ShowsScrollingPlaceholders="False"` |
|---|---|
| ![The list shows row 46 at the top](pictures/default.png) | ![The list shows row 75 at the top](pictures/no-placeholders.png) |

## See it

On Windows x64 with the .NET 10 SDK:

```powershell
git clone https://github.com/TheCodeTraveler/winui-listview-scrollintoview-repro
cd winui-listview-scrollintoview-repro
dotnet run -c Release
```

Click the button. It shows a new list and, 200 ms later, scrolls row 75 to the top.

## Measure it

[The workflow](.github/workflows/repro.yml) scrolls for a minute per job. It is green only when the `bug` jobs miss and the `control` jobs don't. [Run 51868845454](https://github.com/TheCodeTraveler/winui-listview-scrollintoview-repro/actions/runs/51868845454):

| Case | Setting | Missed on Windows App SDK 2.7.2 | Missed on 1.8.260529003 |
|---|---|---|---|
| `OneScroll`: row 75, 200 ms after the list loads. A `{Binding}` hides part of each row | `MinHeight="0"` | **61 of 61** | **62 of 62** |
| | `MinHeight="0"`, `ShowsScrollingPlaceholders="False"` | 0 of 216 | 0 of 211 |
| | default `MinHeight` | 0 of 217 | 0 of 220 |
| `ScrollSeries`: rows 0, 50, 0, 75, 20, 75, 33, each as soon as the last scroll is done. One `TextBlock` per row | `MinHeight="0"` | **41 of 686** | **29 of 784** |
| | `MinHeight="0"`, `ShowsScrollingPlaceholders="False"` | 0 of 1,253 | 0 of 1,330 |
| | default `MinHeight` | 0 of 1,316 | 0 of 1,337 |

The `OneScroll` case depends on the wait before the scroll ([timing run](https://github.com/TheCodeTraveler/winui-listview-scrollintoview-repro/actions/runs/51870063770)):

| Wait before the scroll | 0 ms | 50 ms | 100 ms | 200 ms | 300 ms | 400 ms | 500 ms | 1,000 ms |
|---|---|---|---|---|---|---|---|---|
| Missed on 2.7.2 | 0 of 754 | 0 of 444 | 68 of 71 | 61 of 61 | 56 of 56 | 14 of 103 | 1 of 102 | 0 of 56 |

Each job prints the scroll offset and every row near the viewport as `row@top+height` after each layout change.

To run one case yourself:

```powershell
dotnet build -c Release
./eng/run.ps1 -App ./bin/Release/net10.0-windows10.0.19041.0/win-x64/ScrollIntoViewRepro.exe -Case OneScroll -Template HiddenDetailRow -Variant Default -Expect Misses
```
