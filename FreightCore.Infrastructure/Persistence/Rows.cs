using FreightCore.Domain.Entities;

namespace FreightCore.Infrastructure.Persistence;

public sealed class CustomerRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
public sealed class DepotRow
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}
public sealed class AddressRow
{
    public long Id { get; set; }
    public string ContactName { get; set; } = "";
    public string AddressLine1 { get; set; } = "";
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = "";
    public string? Region { get; set; }
    public string PostalCode { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public ShipmentAddress ToDomain() => new(ContactName, AddressLine1, AddressLine2, City, Region, PostalCode, CountryCode, Phone, Email);
    public void Apply(ShipmentAddress a) => (ContactName, AddressLine1, AddressLine2, City, Region, PostalCode, CountryCode, Phone, Email) =
        (a.ContactName, a.AddressLine1, a.AddressLine2, a.City, a.Region, a.PostalCode, a.CountryCode, a.Phone, a.Email);
}
public sealed class PackageRow
{
    public Guid ShipmentId { get; set; }
    public string PackageType { get; set; } = "";
    public int PackageCount { get; set; }
    public int PalletCount { get; set; }
    public string GoodsDescription { get; set; } = "";
    public decimal GrossWeightKg { get; set; }
    public decimal? LengthCm { get; set; }
    public decimal? WidthCm { get; set; }
    public decimal? HeightCm { get; set; }
    public ShipmentPackage ToDomain() => new(PackageType, PackageCount, PalletCount, GoodsDescription, GrossWeightKg, LengthCm, WidthCm, HeightCm);
    public void Apply(ShipmentPackage p) => (PackageType, PackageCount, PalletCount, GoodsDescription, GrossWeightKg, LengthCm, WidthCm, HeightCm) =
        (p.PackageType, p.PackageCount, p.PalletCount, p.GoodsDescription, p.GrossWeightKg, p.LengthCm, p.WidthCm, p.HeightCm);
}
public sealed class HistoryRow
{
    public Guid ShipmentId { get; set; }
    public int Sequence { get; set; }
    public ShipmentStatus? PreviousStatus { get; set; }
    public ShipmentStatus Status { get; set; }
    public DateTime OccurredAt { get; set; }
    public string Note { get; set; } = "";
}
public sealed class ShipmentRow
{
    public Guid Id { get; set; }
    public string ShipmentNumber { get; set; } = "";
    public int CustomerId { get; set; }
    public CustomerRow Customer { get; set; } = null!;
    public int OriginDepotId { get; set; }
    public DepotRow OriginDepot { get; set; } = null!;
    public int DestinationDepotId { get; set; }
    public DepotRow DestinationDepot { get; set; } = null!;
    public string Origin { get; set; } = "";
    public string Destination { get; set; } = "";
    public DateTime BookingDate { get; set; }
    public ShipmentStatus Status { get; set; }
    public ShipmentStatus? StatusBeforeCustomsHold { get; set; }
    public long CollectionAddressId { get; set; }
    public AddressRow CollectionAddress { get; set; } = new();
    public long DeliveryAddressId { get; set; }
    public AddressRow DeliveryAddress { get; set; } = new();
    public PackageRow Package { get; set; } = new();
    public List<HistoryRow> History { get; set; } = [];
    public byte[] RowVersion { get; set; } = [];

    public Shipment ToDomain() => new()
    {
        Id = Id, ShipmentNumber = ShipmentNumber, Customer = Customer.Name, Origin = Origin, Destination = Destination,
        BookingDate = BookingDate, Status = Status, StatusBeforeCustomsHold = StatusBeforeCustomsHold,
        CollectionAddress = CollectionAddress.ToDomain(), DeliveryAddress = DeliveryAddress.ToDomain(), Package = Package.ToDomain(),
        RowVersion = RowVersion.ToArray(), StatusHistory = History.OrderBy(h => h.Sequence)
            .Select(h => new ShipmentStatusHistory(h.PreviousStatus, h.Status, h.OccurredAt, h.Note)).ToArray()
    };
    public void Apply(Shipment s)
    {
        Id = s.Id; ShipmentNumber = s.ShipmentNumber; Origin = s.Origin; Destination = s.Destination;
        BookingDate = s.BookingDate; Status = s.Status; StatusBeforeCustomsHold = s.StatusBeforeCustomsHold;
        CollectionAddress.Apply(s.CollectionAddress); DeliveryAddress.Apply(s.DeliveryAddress); Package.Apply(s.Package);
        foreach (var h in s.StatusHistory.Skip(History.Count))
            History.Add(new() { ShipmentId = Id, Sequence = History.Count + 1, PreviousStatus = h.PreviousStatus, Status = h.Status, OccurredAt = h.OccurredAt, Note = h.Note });
    }
}
