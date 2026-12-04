using System.Diagnostics;
using FreightCore.Application.Services;
using FreightCore.Infrastructure.Persistence;
using FreightCore.Infrastructure.Services;

// Larger datasets require an explicit count argument. No delete/reset command is provided.
var count = args.Length == 0 ? 1000 : int.Parse(args[0]);
var factory = new FreightDbContextFactory();
new DatabaseSeeder(factory).Initialize(count);
var service = new SqlShipmentService(factory);
Console.WriteLine($"Database initialized. Shipments: {service.GetSummary().Total:N0}");
var query = new ShipmentQuery(1, 50, "Customer 001");
// Warm both paths before measuring. These are illustrative elapsed times, not a benchmark.
service.ReadWithEf(query); service.ReadWithDapper(query);
var timer = Stopwatch.StartNew();
var ef = service.ReadWithEf(query); timer.Stop(); var efMs = timer.Elapsed.TotalMilliseconds;
timer.Restart(); var dapper = service.ReadWithDapper(query); timer.Stop();
if (!ef.SequenceEqual(dapper)) throw new InvalidOperationException("EF/Dapper results differ.");
if (!ef.SequenceEqual(service.ReadWithStoredProcedure(query))) throw new InvalidOperationException("Stored-procedure results differ.");
Console.WriteLine($"Equivalent ordered results: {ef.Count}; EF {efMs:F2} ms; Dapper {timer.Elapsed.TotalMilliseconds:F2} ms (single warm read). ");
