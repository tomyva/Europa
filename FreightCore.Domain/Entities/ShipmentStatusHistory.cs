namespace FreightCore.Domain.Entities;

public sealed record ShipmentStatusHistory(
    ShipmentStatus? PreviousStatus,
    ShipmentStatus Status,
    DateTime OccurredAt,
    string Note);
