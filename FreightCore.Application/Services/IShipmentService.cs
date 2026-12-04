using FreightCore.Domain.Entities;

namespace FreightCore.Application.Services;

/// <summary>Provides shipment data to application use cases without exposing its storage.</summary>
public interface IShipmentService
{
    IReadOnlyList<Shipment> GetShipments();

    Shipment CreateShipment(Shipment shipment);

    Shipment UpdateShipment(Shipment shipment);

    Shipment TransitionShipment(Guid shipmentId, ShipmentStatus status, string? note, DateTime occurredAt);
}
