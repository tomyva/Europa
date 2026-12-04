namespace FreightCore.Desktop.ViewModels;

public sealed class PlaceholderViewModel(string title, string description)
{
    public string Title { get; } = title;
    public string Description { get; } = description;
}
