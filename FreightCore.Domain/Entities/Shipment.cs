namespace FreightCore.Domain.Entities;

/// <summary>A booked road-freight movement with immutable operational snapshots.</summary>
public sealed record Shipment
{
    private static readonly IReadOnlyDictionary<ShipmentStatus, ShipmentStatus[]> ForwardTransitions =
        new Dictionary<ShipmentStatus, ShipmentStatus[]>
        {
            [ShipmentStatus.Booked] = [ShipmentStatus.Collected],
            [ShipmentStatus.Collected] = [ShipmentStatus.AtOriginDepot],
            [ShipmentStatus.AtOriginDepot] = [ShipmentStatus.InTransit],
            [ShipmentStatus.InTransit] = [ShipmentStatus.AtDestinationDepot],
            [ShipmentStatus.AtDestinationDepot] = [ShipmentStatus.OutForDelivery],
            [ShipmentStatus.OutForDelivery] = [ShipmentStatus.Delivered],
            [ShipmentStatus.Delivered] = [],
            [ShipmentStatus.CustomsHold] = [],
            [ShipmentStatus.FailedDelivery] = [ShipmentStatus.OutForDelivery],
            [ShipmentStatus.Cancelled] = []
        };

    public Guid Id { get; init; } = Guid.NewGuid();
    public byte[] RowVersion { get; init; } = [];
    public required string ShipmentNumber { get; init; }
    public required string Customer { get; init; }
    public required string Origin { get; init; }
    public required string Destination { get; init; }
    public DateTime BookingDate { get; init; }
    public ShipmentStatus Status { get; init; } = ShipmentStatus.Booked;
    public required ShipmentAddress CollectionAddress { get; init; }
    public required ShipmentAddress DeliveryAddress { get; init; }
    public required ShipmentPackage Package { get; init; }
    public IReadOnlyList<ShipmentStatusHistory> StatusHistory { get; init; } = [];
    public ShipmentStatus? StatusBeforeCustomsHold { get; init; }

    public decimal WeightKg => Package.GrossWeightKg;
    public int PalletCount => Package.PalletCount;
    public int PackageCount => Package.PackageCount;

    public static Shipment Book(
        string shipmentNumber,
        string customer,
        string origin,
        string destination,
        DateTime bookingDate,
        ShipmentAddress collectionAddress,
        ShipmentAddress deliveryAddress,
        ShipmentPackage package) => new()
        {
            ShipmentNumber = shipmentNumber,
            Customer = customer,
            Origin = origin,
            Destination = destination,
            BookingDate = bookingDate,
            CollectionAddress = collectionAddress,
            DeliveryAddress = deliveryAddress,
            Package = package,
            Status = ShipmentStatus.Booked,
            StatusHistory = [new(null, ShipmentStatus.Booked, bookingDate, "Shipment booked")]
        };

    public Shipment UpdateBookingDetails(
        string shipmentNumber,
        string customer,
        string origin,
        string destination,
        DateTime bookingDate,
        ShipmentAddress collectionAddress,
        ShipmentAddress deliveryAddress,
        ShipmentPackage package) => this with
        {
            ShipmentNumber = shipmentNumber,
            Customer = customer,
            Origin = origin,
            Destination = destination,
            BookingDate = bookingDate,
            CollectionAddress = collectionAddress,
            DeliveryAddress = deliveryAddress,
            Package = package
        };

    public IReadOnlyList<ShipmentStatus> GetAllowedTransitions()
    {
        if (Status == ShipmentStatus.CustomsHold)
        {
            var transitions = new List<ShipmentStatus>();
            if (StatusBeforeCustomsHold is { } previousStatus)
                transitions.Add(previousStatus);
            transitions.Add(ShipmentStatus.Cancelled);
            return transitions;
        }

        if (Status is ShipmentStatus.Delivered or ShipmentStatus.Cancelled)
            return [];

        var result = ForwardTransitions[Status].ToList();
        if (Status is ShipmentStatus.AtOriginDepot or ShipmentStatus.InTransit or ShipmentStatus.AtDestinationDepot)
            result.Add(ShipmentStatus.CustomsHold);
        if (Status == ShipmentStatus.OutForDelivery)
            result.Add(ShipmentStatus.FailedDelivery);
        result.Add(ShipmentStatus.Cancelled);
        return result;
    }

    public Shipment TransitionTo(ShipmentStatus nextStatus, DateTime occurredAt, string? note = null)
    {
        if (!GetAllowedTransitions().Contains(nextStatus))
            throw new InvalidOperationException($"A shipment cannot transition from {Status} to {nextStatus}.");

        var requiresNote = nextStatus is ShipmentStatus.Cancelled or ShipmentStatus.CustomsHold or ShipmentStatus.FailedDelivery;
        if (requiresNote && string.IsNullOrWhiteSpace(note))
            throw new InvalidOperationException($"A reason is required when moving a shipment to {nextStatus}.");

        return this with
        {
            Status = nextStatus,
            StatusBeforeCustomsHold = nextStatus == ShipmentStatus.CustomsHold ? Status :
                Status == ShipmentStatus.CustomsHold ? null : StatusBeforeCustomsHold,
            StatusHistory = [.. StatusHistory, new(Status, nextStatus, occurredAt, note?.Trim() ?? string.Empty)]
        };
    }
}
