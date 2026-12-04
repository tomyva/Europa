using FreightCore.Domain.Entities;

namespace FreightCore.Application.Services;

public sealed record ShipmentQuery(int Page = 1, int PageSize = 50, string Search = "", ShipmentStatus? Status = null)
{
    public int Offset => checked((Page - 1) * PageSize);
    public void Validate()
    {
        if (Page < 1 || PageSize is < 1 or > 200 || Search.Length > 200)
            throw new ArgumentOutOfRangeException(nameof(Page), "Page must be positive; page size 1–200; search at most 200 characters.");
        _ = Offset;
    }
}
public sealed record ShipmentPage(IReadOnlyList<Shipment> Items, int TotalCount);
public sealed record ShipmentSummary(int Total, int InTransit, int Delivered, int Pallets);
public sealed record ShipmentReadRow(Guid Id, string ShipmentNumber, string Customer, DateTime BookingDate, int Status);
