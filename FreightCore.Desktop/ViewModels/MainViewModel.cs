using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FreightCore.Desktop.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboard;
    private readonly ShipmentListViewModel _shipments;

    public MainViewModel(DashboardViewModel dashboard, ShipmentListViewModel shipments)
    {
        _dashboard = dashboard;
        _shipments = shipments;
        NavigationItems =
        [
            new("dashboard", "Dashboard", "▦") { IsSelected = true },
            new("road-freight", "Road Freight", "⇄"),
            new("finance", "Finance", "¤"),
            new("warehouse", "Warehouse", "▤"),
            new("customs", "Customs", "▣"),
            new("cross-border", "Cross-Border Operations", "⇢"),
            new("air-freight", "Air Freight", "✈"),
            new("sea-freight", "Sea Freight", "≋"),
            new("fleet", "Fleet Management", "▰"),
            new("customer-portal", "Customer Portal", "◎"),
            new("core-services", "Core Services", "⚙"),
            new("integration", "Integration", "⇌")
        ];
        CurrentPage = _dashboard;
        CurrentPageTitle = "Operations overview";
    }

    public IReadOnlyList<NavigationItem> NavigationItems { get; }

    [ObservableProperty]
    private object currentPage = null!;

    [ObservableProperty]
    private string currentPageTitle = string.Empty;

    [RelayCommand]
    private void Navigate(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return;

        foreach (var item in NavigationItems)
            item.IsSelected = item.Key == key;

        switch (key)
        {
            case "dashboard":
                CurrentPage = _dashboard;
                CurrentPageTitle = "Operations overview";
                break;
            case "road-freight":
                CurrentPage = _shipments;
                CurrentPageTitle = "Road Freight";
                break;
            default:
                var navigationItem = NavigationItems.First(item => item.Key == key);
                CurrentPage = new PlaceholderViewModel(
                    navigationItem.Title,
                    $"The {navigationItem.Title} workspace is planned for a later FreightCore phase.");
                CurrentPageTitle = navigationItem.Title;
                break;
        }
    }
}
