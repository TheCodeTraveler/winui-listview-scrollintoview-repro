using Microsoft.UI.Xaml;

namespace ScrollIntoViewRepro;

[Microsoft.UI.Xaml.Data.Bindable]
public sealed partial class Row(int number)
{
    public string Text { get; } = $"Row {number}";

    public Visibility DetailVisibility => Visibility.Collapsed;
}
