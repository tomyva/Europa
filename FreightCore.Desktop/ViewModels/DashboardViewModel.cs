using CommunityToolkit.Mvvm.ComponentModel;
using FreightCore.Application.Services;
using FreightCore.Domain.Entities;
using FreightCore.Desktop.Learning;

namespace FreightCore.Desktop.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    public DashboardViewModel(IShipmentService shipmentService)
    {
        var shipments = shipmentService.GetShipments();
        TotalShipments = shipments.Count;
        InTransitShipments = shipments.Count(shipment => shipment.Status == ShipmentStatus.InTransit);
        DeliveredShipments = shipments.Count(shipment => shipment.Status == ShipmentStatus.Delivered);
        TotalPallets = shipments.Sum(shipment => shipment.PalletCount);
    }

    [ObservableProperty] private int totalShipments;
    [ObservableProperty] private int inTransitShipments;
    [ObservableProperty] private int deliveredShipments;
    [ObservableProperty] private int totalPallets;

    public ManualCounterViewModel ManualCounter { get; } = new();
    public ToolkitCounterViewModel ToolkitCounter { get; } = new();
}
