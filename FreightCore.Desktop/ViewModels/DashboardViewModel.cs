using CommunityToolkit.Mvvm.ComponentModel;
using FreightCore.Application.Services;
using FreightCore.Domain.Entities;
using FreightCore.Desktop.Learning;

namespace FreightCore.Desktop.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    public DashboardViewModel(IShipmentService shipmentService)
    {
        var summary = shipmentService.GetSummary();
        TotalShipments = summary.Total;
        InTransitShipments = summary.InTransit;
        DeliveredShipments = summary.Delivered;
        TotalPallets = summary.Pallets;
    }

    [ObservableProperty] private int totalShipments;
    [ObservableProperty] private int inTransitShipments;
    [ObservableProperty] private int deliveredShipments;
    [ObservableProperty] private int totalPallets;

    public ManualCounterViewModel ManualCounter { get; } = new();
    public ToolkitCounterViewModel ToolkitCounter { get; } = new();
}
