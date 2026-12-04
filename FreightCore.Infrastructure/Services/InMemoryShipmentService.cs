using FreightCore.Application.Services;
using FreightCore.Domain.Entities;

namespace FreightCore.Infrastructure.Services;

/// <summary>Phase 1 sample data. Phase 3 will add a LocalDB-backed implementation.</summary>
public sealed class InMemoryShipmentService : IShipmentService
{
    private readonly IReadOnlyList<Shipment> _shipments =
    [
        new() { ShipmentNumber = "FC-2604128", Customer = "Northstar Retail Ltd", Origin = "Birmingham, UK", Destination = "Rotterdam, NL", WeightKg = 8420m, PalletCount = 18, Status = ShipmentStatus.InTransit, BookingDate = new(2026, 12, 2) },
        new() { ShipmentNumber = "FC-2604127", Customer = "Meridian Components", Origin = "Coventry, UK", Destination = "Lyon, FR", WeightKg = 5260m, PalletCount = 12, Status = ShipmentStatus.AtDepot, BookingDate = new(2026, 12, 2) },
        new() { ShipmentNumber = "FC-2604126", Customer = "Greenfield Foods plc", Origin = "Leeds, UK", Destination = "Dublin, IE", WeightKg = 11240m, PalletCount = 24, Status = ShipmentStatus.CustomsHold, BookingDate = new(2026, 12, 1) },
        new() { ShipmentNumber = "FC-2604125", Customer = "Aster Homeware", Origin = "Manchester, UK", Destination = "Antwerp, BE", WeightKg = 3640m, PalletCount = 8, Status = ShipmentStatus.Booked, BookingDate = new(2026, 12, 1) },
        new() { ShipmentNumber = "FC-2604124", Customer = "BluePeak Medical", Origin = "Bristol, UK", Destination = "Paris, FR", WeightKg = 2180m, PalletCount = 6, Status = ShipmentStatus.Delivered, BookingDate = new(2026, 11, 30) },
        new() { ShipmentNumber = "FC-2604123", Customer = "Oak & Iron Trade", Origin = "Nottingham, UK", Destination = "Hamburg, DE", WeightKg = 9780m, PalletCount = 20, Status = ShipmentStatus.InTransit, BookingDate = new(2026, 11, 30) },
        new() { ShipmentNumber = "FC-2604122", Customer = "Silverline Electronics", Origin = "Glasgow, UK", Destination = "Cork, IE", WeightKg = 4310m, PalletCount = 10, Status = ShipmentStatus.Delivered, BookingDate = new(2026, 11, 29) },
        new() { ShipmentNumber = "FC-2604121", Customer = "Cedar Lane Textiles", Origin = "Sheffield, UK", Destination = "Cologne, DE", WeightKg = 6850m, PalletCount = 15, Status = ShipmentStatus.InTransit, BookingDate = new(2026, 11, 28) }
    ];

    public IReadOnlyList<Shipment> GetShipments() => _shipments;
}
