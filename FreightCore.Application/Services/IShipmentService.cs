using FreightCore.Domain.Entities;

namespace FreightCore.Application.Services;

/// <summary>Provides shipment data to application use cases without exposing its storage.</summary>
public interface IShipmentService
{
    ShipmentPage GetPage(ShipmentQuery query)
    {
        query.Validate();
        var filtered = GetShipments().Where(s => (query.Status == null || s.Status == query.Status) &&
            (s.ShipmentNumber.Contains(query.Search, StringComparison.OrdinalIgnoreCase) || s.Customer.Contains(query.Search, StringComparison.OrdinalIgnoreCase))).ToArray();
        return new(filtered.OrderByDescending(s => s.BookingDate).ThenBy(s => s.Id).Skip(query.Offset).Take(query.PageSize).ToArray(), filtered.Length);
    }

    ShipmentSummary GetSummary()
    {
        var items = GetShipments();
        return new(items.Count, items.Count(s => s.Status == ShipmentStatus.InTransit), items.Count(s => s.Status == ShipmentStatus.Delivered), items.Sum(s => s.PalletCount));
    }

    IReadOnlyList<Shipment> GetShipments();

    Shipment CreateShipment(Shipment shipment);

    Shipment UpdateShipment(Shipment shipment);

    Shipment TransitionShipment(Guid shipmentId, ShipmentStatus status, string? note, DateTime occurredAt);
    Shipment TransitionShipment(Shipment expected, ShipmentStatus status, string? note, DateTime occurredAt)
        => TransitionShipment(expected.Id, status, note, occurredAt);
}
