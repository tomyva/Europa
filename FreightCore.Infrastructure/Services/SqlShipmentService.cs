using Dapper;
using FreightCore.Application.Services;
using FreightCore.Domain.Entities;
using FreightCore.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FreightCore.Infrastructure.Services;

public sealed class SqlShipmentService(IDbContextFactory<FreightDbContext> factory) : IShipmentService
{
    internal static IQueryable<ShipmentRow> Graph(FreightDbContext db) => db.Shipments
        .Include(s => s.Customer).Include(s => s.CollectionAddress).Include(s => s.DeliveryAddress)
        .Include(s => s.Package).Include(s => s.History);

    private static IQueryable<ShipmentRow> Filter(IQueryable<ShipmentRow> q, ShipmentQuery request)
    {
        request.Validate();
        var search = request.Search.Trim();
        if (request.Status is { } status) q = q.Where(s => s.Status == status);
        if (search.Length > 0)
            q = q.Where(s => s.ShipmentNumber.Contains(search) || s.Customer.Name.Contains(search));
        return q;
    }

    // Legacy compatibility is deliberately bounded; use GetPage for browsing.
    public IReadOnlyList<Shipment> GetShipments() => GetPage(new()).Items;

    public ShipmentPage GetPage(ShipmentQuery request)
    {
        using var db = factory.CreateDbContext();
        var filtered = Filter(db.Shipments.AsNoTracking(), request);
        var total = filtered.Count();
        var rows = Filter(Graph(db).AsNoTracking(), request).OrderByDescending(s => s.BookingDate).ThenBy(s => s.Id)
            .Skip(request.Offset).Take(request.PageSize).ToList();
        return new(rows.Select(s => s.ToDomain()).ToArray(), total);
    }

    public ShipmentSummary GetSummary()
    {
        using var db = factory.CreateDbContext();
        var counts = db.Shipments.GroupBy(s => 1).Select(g => new { Total = g.Count(), Transit = g.Count(s => s.Status == ShipmentStatus.InTransit), Delivered = g.Count(s => s.Status == ShipmentStatus.Delivered) }).SingleOrDefault();
        return new(counts?.Total ?? 0, counts?.Transit ?? 0, counts?.Delivered ?? 0, db.Packages.Sum(p => (int?)p.PalletCount) ?? 0);
    }

    public IReadOnlyList<ShipmentReadRow> ReadWithEf(ShipmentQuery request)
    {
        using var db = factory.CreateDbContext();
        return Filter(db.Shipments.AsNoTracking(), request).OrderByDescending(s => s.BookingDate).ThenBy(s => s.Id)
            .Skip(request.Offset).Take(request.PageSize)
            .Select(s => new ShipmentReadRow(s.Id, s.ShipmentNumber, s.Customer.Name, s.BookingDate, (int)s.Status)).ToList();
    }

    public IReadOnlyList<ShipmentReadRow> ReadWithDapper(ShipmentQuery request)
    {
        request.Validate();
        using var db = factory.CreateDbContext();
        // CHARINDEX treats %, _, and [ as literal search characters, matching Contains.
        return db.Database.GetDbConnection().Query<ShipmentReadRow>("""
            SELECT s.Id, s.ShipmentNumber, c.Name AS Customer, s.BookingDate, s.Status
            FROM dbo.Shipments s JOIN dbo.Customers c ON c.Id = s.CustomerId
            WHERE (@Status IS NULL OR s.Status = @Status)
              AND (@Search = '' OR CHARINDEX(@Search, s.ShipmentNumber) > 0 OR CHARINDEX(@Search, c.Name) > 0)
            ORDER BY s.BookingDate DESC, s.Id
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            """, new { Status = (int?)request.Status, Search = request.Search.Trim(), request.Offset, request.PageSize }).ToArray();
    }

    public Shipment CreateShipment(Shipment shipment)
    {
        if (shipment.Status != ShipmentStatus.Booked)
            throw new InvalidOperationException("New shipments must start at Booked.");
        using var db = factory.CreateDbContext();
        var row = new ShipmentRow(); row.Apply(shipment);
        AssignReferences(db, row, shipment.Customer);
        db.Shipments.Add(row);
        Save(db);
        return row.ToDomain();
    }

    public Shipment UpdateShipment(Shipment shipment)
    {
        using var db = factory.CreateDbContext();
        var row = Graph(db).Single(s => s.Id == shipment.Id);
        db.Entry(row).Property(s => s.RowVersion).OriginalValue = shipment.RowVersion;
        row.Apply(row.ToDomain().UpdateBookingDetails(shipment.ShipmentNumber, shipment.Customer, shipment.Origin,
            shipment.Destination, shipment.BookingDate, shipment.CollectionAddress, shipment.DeliveryAddress, shipment.Package));
        AssignReferences(db, row, shipment.Customer);
        // Force an aggregate version check even for address/package-only edits.
        db.Entry(row).Property(s => s.BookingDate).IsModified = true;
        Save(db);
        return row.ToDomain();
    }

    public Shipment TransitionShipment(Guid shipmentId, ShipmentStatus status, string? note, DateTime occurredAt)
        => Transition(shipmentId, status, note, occurredAt, null);

    public Shipment TransitionShipment(Shipment expected, ShipmentStatus status, string? note, DateTime occurredAt)
        => Transition(expected.Id, status, note, occurredAt, expected.RowVersion);

    private Shipment Transition(Guid shipmentId, ShipmentStatus status, string? note, DateTime occurredAt, byte[]? expectedVersion)
    {
        using var db = factory.CreateDbContext();
        var row = Graph(db).Single(s => s.Id == shipmentId);
        if (expectedVersion is not null) db.Entry(row).Property(s => s.RowVersion).OriginalValue = expectedVersion;
        row.Apply(row.ToDomain().TransitionTo(status, occurredAt, note));
        Save(db);
        return row.ToDomain();
    }

    public IReadOnlyList<ShipmentReadRow> ReadWithStoredProcedure(ShipmentQuery request)
    {
        request.Validate();
        using var db = factory.CreateDbContext();
        return db.Database.GetDbConnection().Query<ShipmentReadRow>("dbo.ReadShipmentPage",
            new { Status = (int?)request.Status, Search = request.Search.Trim(), request.Offset, request.PageSize },
            commandType: System.Data.CommandType.StoredProcedure).ToArray();
    }

    private static void AssignReferences(FreightDbContext db, ShipmentRow row, string customer)
    {
        row.Customer = db.Customers.SingleOrDefault(c => c.Name == customer) ?? new CustomerRow { Name = customer };
        row.OriginDepotId = db.Depots.Where(d => d.Code == "BHX").Select(d => d.Id).Single();
        row.DestinationDepotId = db.Depots.Where(d => d.Code == "RTM").Select(d => d.Id).Single();
    }

    private static void Save(FreightDbContext db)
    {
        try { db.SaveChanges(); }
        catch (DbUpdateConcurrencyException ex) { throw new InvalidOperationException("This shipment changed in another workspace. Reload it before saving.", ex); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new InvalidOperationException("A shipment number or customer name is already in use. Reload and retry.", ex); }
        catch (DbUpdateException ex) { throw new InvalidOperationException("Shipment data violates a database constraint. Check the supplied values.", ex); }
    }
}
