using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using FreightCore.Application.Services;
using FreightCore.Domain.Entities;

namespace FreightCore.Desktop.ViewModels;

public partial class ShipmentListViewModel : ObservableObject
{
    public ShipmentListViewModel(IShipmentService shipmentService)
    {
        Shipments = new ObservableCollection<Shipment>(shipmentService.GetShipments());
    }

    public ObservableCollection<Shipment> Shipments { get; }

    [ObservableProperty]
    private Shipment? selectedShipment;
}
