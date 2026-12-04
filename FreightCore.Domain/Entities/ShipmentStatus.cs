namespace FreightCore.Domain.Entities;

public enum ShipmentStatus
{
    Booked,
    Collected,
    AtOriginDepot,
    InTransit,
    AtDestinationDepot,
    OutForDelivery,
    Delivered,
    CustomsHold,
    FailedDelivery,
    Cancelled
}
