using Microsoft.UI.Xaml;

namespace ScrollIntoViewRepro;

[Microsoft.UI.Xaml.Data.Bindable]
public sealed partial class Row(int number)
{
    public string Text { get; } = $"Row {number}";

    public Visibility DetailVisibility { get; } = number % 3 is 0 ? Visibility.Visible : Visibility.Collapsed;

    public Visibility NoDetailVisibility => Visibility.Collapsed;
}
