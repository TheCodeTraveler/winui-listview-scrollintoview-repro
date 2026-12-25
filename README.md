# WinUI 3: `ListView.ScrollIntoView` can leave the requested row away from the top

Work in progress. A plain WinUI 3 `ListView` with 100 rows and `MinHeight="0"` on its `ListViewItem`s is asked to scroll row 75 to the top with `ScrollIntoView(item, ScrollIntoViewAlignment.Leading)`.
