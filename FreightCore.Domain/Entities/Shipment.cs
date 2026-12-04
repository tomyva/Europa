namespace FreightCore.Domain.Entities;

/// <summary>A booked movement handled by FreightCore's road-freight operation.</summary>
public sealed class Shipment
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string ShipmentNumber { get; init; }
    public required string Customer { get; init; }
    public required string Origin { get; init; }
    public required string Destination { get; init; }
    public decimal WeightKg { get; init; }
    public int PalletCount { get; init; }
    public ShipmentStatus Status { get; init; }
    public DateTime BookingDate { get; init; }
}
