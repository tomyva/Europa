using System.Security.Cryptography;
using System.Text;
using FreightCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FreightCore.Infrastructure.Persistence;

public sealed class DatabaseSeeder(IDbContextFactory<FreightDbContext> factory)
{
    public void Initialize(int shipmentCount = 1000)
    {
        if (shipmentCount is not (1000 or 100000 or 1000000)) throw new ArgumentOutOfRangeException(nameof(shipmentCount));
        using (var db = factory.CreateDbContext())
        {
            db.Database.Migrate();
            if (!db.Depots.Any())
            {
                db.Depots.AddRange(new DepotRow { Code = "BHX", Name = "Birmingham Origin Depot" }, new DepotRow { Code = "RTM", Name = "Rotterdam Destination Depot" });
                db.SaveChanges();
            }
            for (var n = 1; n <= 20; n++)
            {
                var name = $"FreightCore Customer {n:000}";
                if (!db.Customers.Any(c => c.Name == name)) db.Customers.Add(new() { Name = name });
            }
            db.SaveChanges();
            // Conservative 8 GiB budget, including existing data and ~6 KiB/new aggregate.
            // SQL Express limits vary by installed major version; never expand implicitly.
            var usedMb = db.Database.SqlQueryRaw<decimal>("SELECT CAST(SUM(size) * 8.0 / 1024 AS decimal(18,2)) AS [Value] FROM sys.database_files WHERE type = 0").Single();
            var missing = Math.Max(0, shipmentCount - db.Shipments.Count(s => s.ShipmentNumber.StartsWith("FC-SEED-")));
            if (usedMb + missing * 6m / 1024 > 8192) throw new InvalidOperationException("Dataset exceeds the conservative LocalDB storage budget. Use a smaller dataset.");
        }
        for (var start = 1; start <= shipmentCount; start += 500)
        {
            using var db = factory.CreateDbContext();
            var end = Math.Min(start + 499, shipmentCount);
            var ids = Enumerable.Range(start, end - start + 1).Select(SeedId).ToArray();
            var existing = db.Shipments.Where(s => ids.Contains(s.Id)).Select(s => s.Id).ToHashSet();
            var customers = db.Customers.AsNoTracking().Where(c => c.Name.StartsWith("FreightCore Customer ")).ToDictionary(c => c.Name, c => c.Id);
            var depots = db.Depots.AsNoTracking().ToDictionary(d => d.Code, d => d.Id);
            for (var n = start; n <= end; n++)
            {
                if (existing.Contains(SeedId(n))) continue;
                var name = $"FreightCore Customer {(n - 1) % 20 + 1:000}";
                var booked = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified).AddMinutes(n);
                var shipment = Shipment.Book($"FC-SEED-{n:0000000}", name, "Birmingham, UK", "Rotterdam, NL", booked,
                    new("Collection team", $"{n % 200 + 1} Industrial Way", null, "Birmingham", null, "B1 1AA", "GB"),
                    new("Receiving team", $"{n % 150 + 1} Havenstraat", null, "Rotterdam", null, "3011 AA", "NL"),
                    new("Euro pallet", 40 + n % 50, 1 + n % 20, "Automotive components", 200 + n % 5000, 120, 80, 160)) with { Id = SeedId(n) };
                var steps = new[] { ShipmentStatus.Collected, ShipmentStatus.AtOriginDepot, ShipmentStatus.InTransit, ShipmentStatus.AtDestinationDepot, ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered };
                for (var i = 0; i < n % 7; i++) shipment = shipment.TransitionTo(steps[i], booked.AddHours(i + 1));
                var row = new ShipmentRow { CustomerId = customers[name], OriginDepotId = depots["BHX"], DestinationDepotId = depots["RTM"] };
                row.Apply(shipment); db.Shipments.Add(row);
            }
            db.SaveChanges();
        }
    }
    public static Guid SeedId(int n) => new(MD5.HashData(Encoding.UTF8.GetBytes($"FreightCore/seed/v1/{n}")));
}
