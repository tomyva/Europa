using FreightCore.Application.Services;
using FreightCore.Domain.Entities;

namespace FreightCore.Infrastructure.Services;

/// <summary>Phase 1–2 sample store. Phase 3 will introduce a LocalDB-backed implementation.</summary>
public sealed class InMemoryShipmentService : IShipmentService
{
    private readonly List<Shipment> _shipments =
    [
        CreateSample("FC-2604128", "Northstar Retail Ltd", "Birmingham, UK", "Rotterdam, NL", new(2026, 12, 2), 8420m, 18, ShipmentStatus.InTransit),
        CreateSample("FC-2604127", "Meridian Components", "Coventry, UK", "Lyon, FR", new(2026, 12, 2), 5260m, 12, ShipmentStatus.AtOriginDepot),
        CreateSample("FC-2604126", "Greenfield Foods plc", "Leeds, UK", "Dublin, IE", new(2026, 12, 1), 11240m, 24, ShipmentStatus.CustomsHold),
        CreateSample("FC-2604125", "Aster Homeware", "Manchester, UK", "Antwerp, BE", new(2026, 12, 1), 3640m, 8, ShipmentStatus.Booked),
        CreateSample("FC-2604124", "BluePeak Medical", "Bristol, UK", "Paris, FR", new(2026, 11, 30), 2180m, 6, ShipmentStatus.Delivered),
        CreateSample("FC-2604123", "Oak & Iron Trade", "Nottingham, UK", "Hamburg, DE", new(2026, 11, 30), 9780m, 20, ShipmentStatus.InTransit),
        CreateSample("FC-2604122", "Silverline Electronics", "Glasgow, UK", "Cork, IE", new(2026, 11, 29), 4310m, 10, ShipmentStatus.OutForDelivery),
        CreateSample("FC-2604121", "Cedar Lane Textiles", "Sheffield, UK", "Cologne, DE", new(2026, 11, 28), 6850m, 15, ShipmentStatus.AtDestinationDepot)
    ];

    public IReadOnlyList<Shipment> GetShipments() => _shipments.ToArray();

    public Shipment CreateShipment(Shipment shipment)
    {
        EnsureUniqueShipmentNumber(shipment.ShipmentNumber, exceptId: null);
        _shipments.Add(shipment);
        return shipment;
    }

    public Shipment UpdateShipment(Shipment shipment)
    {
        var index = _shipments.FindIndex(existing => existing.Id == shipment.Id);
        if (index < 0)
            throw new KeyNotFoundException($"Shipment {shipment.Id} was not found.");

        EnsureUniqueShipmentNumber(shipment.ShipmentNumber, shipment.Id);
        _shipments[index] = shipment;
        return shipment;
    }

    public Shipment TransitionShipment(Guid shipmentId, ShipmentStatus status, string? note, DateTime occurredAt)
    {
        var index = _shipments.FindIndex(existing => existing.Id == shipmentId);
        if (index < 0)
            throw new KeyNotFoundException($"Shipment {shipmentId} was not found.");

        var updated = _shipments[index].TransitionTo(status, occurredAt, note);
        _shipments[index] = updated;
        return updated;
    }

    private void EnsureUniqueShipmentNumber(string shipmentNumber, Guid? exceptId)
    {
        if (_shipments.Any(shipment => shipment.Id != exceptId &&
                string.Equals(shipment.ShipmentNumber, shipmentNumber, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Shipment number '{shipmentNumber}' is already in use.");
    }

    private static Shipment CreateSample(
        string number, string customer, string origin, string destination,
        DateTime booked, decimal weightKg, int pallets, ShipmentStatus status)
    {
        var collectionCity = origin.Split(',')[0];
        var deliveryParts = destination.Split(',', 2);
        var deliveryCity = deliveryParts[0].Trim();
        var deliveryCountry = deliveryParts.Length > 1 ? deliveryParts[1].Trim() : "NL";
        var shipment = Shipment.Book(
            number,
            customer,
            origin,
            destination,
            booked,
            new ShipmentAddress($"{customer} Goods In", $"{pallets} Industrial Way", null, collectionCity, null, GetUkPostcode(collectionCity), "GB", "+44 121 555 0100"),
            new ShipmentAddress($"{customer} Receiving", $"{pallets} Logistics Park", null, deliveryCity, null, GetDestinationPostcode(deliveryCity), deliveryCountry, "+31 10 555 0100"),
            new ShipmentPackage("Euro pallet", pallets * 36, pallets, "General merchandise", weightKg, 120m, 80m, 160m));

        if (status == ShipmentStatus.Booked)
            return shipment;

        if (status == ShipmentStatus.CustomsHold)
        {
            shipment = shipment.TransitionTo(ShipmentStatus.Collected, booked.AddHours(3));
            shipment = shipment.TransitionTo(ShipmentStatus.AtOriginDepot, booked.AddHours(6));
            return shipment.TransitionTo(ShipmentStatus.CustomsHold, booked.AddHours(9), "Document review required");
        }

        var route = new[]
        {
            ShipmentStatus.Collected,
            ShipmentStatus.AtOriginDepot,
            ShipmentStatus.InTransit,
            ShipmentStatus.AtDestinationDepot,
            ShipmentStatus.OutForDelivery,
            ShipmentStatus.Delivered
        };

        foreach (var routeStatus in route)
        {
            shipment = shipment.TransitionTo(routeStatus, booked.AddHours(3 * shipment.StatusHistory.Count));
            if (shipment.Status == status)
                return shipment;
        }

        throw new ArgumentOutOfRangeException(nameof(status), status, "The requested sample status is not in the standard route.");
    }

    private static string GetUkPostcode(string city) => city switch
    {
        "Birmingham" => "B1 4AA",
        "Coventry" => "CV1 1AA",
        "Leeds" => "LS1 4AP",
        "Manchester" => "M1 1AD",
        "Bristol" => "BS1 4ST",
        "Nottingham" => "NG1 2AS",
        "Glasgow" => "G1 2FF",
        "Sheffield" => "S1 2HH",
        _ => "B1 4AA"
    };

    private static string GetDestinationPostcode(string city) => city switch
    {
        "Rotterdam" => "3011 AA",
        "Lyon" => "69002",
        "Dublin" => "D01 F5P2",
        "Antwerp" => "2000",
        "Paris" => "75001",
        "Hamburg" => "20095",
        "Cork" => "T12 A3PN",
        "Cologne" => "50667",
        _ => "3011 AA"
    };
}
