using CommunityToolkit.Mvvm.ComponentModel;

namespace FreightCore.Desktop.ViewModels;

public partial class NavigationItem(string key, string title, string glyph) : ObservableObject
{
    public string Key { get; } = key;
    public string Title { get; } = title;
    public string Glyph { get; } = glyph;

    [ObservableProperty]
    private bool isSelected;
}
