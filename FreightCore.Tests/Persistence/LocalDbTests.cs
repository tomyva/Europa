using FreightCore.Application.Services;
using FreightCore.Domain.Entities;
using FreightCore.Infrastructure.Persistence;
using FreightCore.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FreightCore.Tests.Persistence;

public sealed class LocalDbFixture : IDisposable
{
    private readonly string _name = "FreightCoreTests_" + Guid.NewGuid().ToString("N");
    public FreightDbContextFactory Factory { get; }
    public SqlShipmentService Service { get; }
    public LocalDbFixture()
    {
        Factory = new(FreightDbContextFactory.DefaultConnection.Replace("Database=FreightCore;", $"Database={_name};"));
        new DatabaseSeeder(Factory).Initialize();
        Service = new(Factory);
    }
    public void Dispose()
    {
        using var db = Factory.CreateDbContext();
        // This factory points only at the unique test database created by this fixture.
        db.Database.EnsureDeleted();
    }
}

public sealed class LocalDbTests(LocalDbFixture fixture) : IClassFixture<LocalDbFixture>
{
    [Fact]
    public void SeedIsDeterministicAndIdempotent()
    {
        new DatabaseSeeder(fixture.Factory).Initialize();
        using var db = fixture.Factory.CreateDbContext();
        Assert.Equal(1000, db.Shipments.Count(s => s.ShipmentNumber.StartsWith("FC-SEED-")));
        Assert.Equal("FC-SEED-0000001", db.Shipments.Single(s => s.Id == DatabaseSeeder.SeedId(1)).ShipmentNumber);
        Assert.Empty(db.Database.GetPendingMigrations());
    }
    [Fact]
    public void PagesAreBoundedDisjointAndFilteredInSql()
    {
        var first = fixture.Service.GetPage(new(1, 30, "FC-SEED-"));
        var second = fixture.Service.GetPage(new(2, 30, "FC-SEED-"));
        Assert.Equal(1000, first.TotalCount); Assert.Equal(30, first.Items.Count);
        Assert.Empty(first.Items.Select(s => s.Id).Intersect(second.Items.Select(s => s.Id)));
        Assert.All(fixture.Service.GetPage(new(1, 50, "Customer 001", ShipmentStatus.InTransit)).Items,
            s => { Assert.Equal("FreightCore Customer 001", s.Customer); Assert.Equal(ShipmentStatus.InTransit, s.Status); });
        Assert.Throws<ArgumentOutOfRangeException>(() => fixture.Service.GetPage(new(0)));
    }
    [Theory]
    [InlineData(1, "Customer 001")]
    [InlineData(2, "FC-SEED-")]
    [InlineData(1, "%_[' OR 1=1 --")]
    public void EfAndDapperReturnEquivalentOrderedProjections(int page, string search)
    {
        var query = new ShipmentQuery(page, 25, search);
        Assert.Equal(fixture.Service.ReadWithEf(query), fixture.Service.ReadWithDapper(query));
        Assert.Equal(fixture.Service.ReadWithEf(query), fixture.Service.ReadWithStoredProcedure(query));
    }
    [Fact]
    public void CreateEditTransitionAndConcurrencyPersistAcrossContexts()
    {
        var source = fixture.Service.GetPage(new()).Items[0];
        var created = fixture.Service.CreateShipment(Shipment.Book("FC-INTEGRATION", source.Customer, source.Origin, source.Destination,
            source.BookingDate, source.CollectionAddress, source.DeliveryAddress, source.Package));
        Assert.NotEmpty(created.RowVersion);
        var updated = fixture.Service.UpdateShipment(created with { Destination = "Antwerp, BE" });
        Assert.Throws<InvalidOperationException>(() => fixture.Service.UpdateShipment(created with { Origin = "Leeds, UK" }));
        Assert.Throws<InvalidOperationException>(() => fixture.Service.TransitionShipment(created, ShipmentStatus.Collected, null, DateTime.UtcNow));
        var transitioned = fixture.Service.TransitionShipment(created.Id, ShipmentStatus.Collected, "Collected at customer", DateTime.UtcNow);
        var reloaded = fixture.Service.GetPage(new(1, 50, "FC-INTEGRATION")).Items.Single();
        Assert.Equal("Antwerp, BE", reloaded.Destination); Assert.Equal(ShipmentStatus.Collected, reloaded.Status);
        Assert.Equal(2, reloaded.StatusHistory.Count);
        Assert.Throws<InvalidOperationException>(() => fixture.Service.TransitionShipment(created.Id, ShipmentStatus.Delivered, null, DateTime.UtcNow));
        Assert.Throws<InvalidOperationException>(() => fixture.Service.CreateShipment(Shipment.Book("FC-INTEGRATION", source.Customer, source.Origin, source.Destination,
            source.BookingDate, source.CollectionAddress, source.DeliveryAddress, source.Package)));
    }
    [Fact]
    public void SqlEnforcesChecksForeignKeysAndTrackingIsExplicit()
    {
        using var db = fixture.Factory.CreateDbContext();
        var row = db.Shipments.AsNoTracking().First(); Assert.Empty(db.ChangeTracker.Entries());
        var tracked = db.Shipments.First(s => s.Id == row.Id); Assert.Single(db.ChangeTracker.Entries());
        db.Entry(tracked).Reference(s => s.Package).Load(); // explicit loading, separate SQL round trip
        tracked.Package.GrossWeightKg = -1;
        Assert.Throws<DbUpdateException>(() => db.SaveChanges());
        db.ChangeTracker.Clear();
        var detached = db.Shipments.First(s => s.Id == row.Id); detached.CustomerId = int.MaxValue;
        Assert.Throws<DbUpdateException>(() => db.SaveChanges());
    }
}
