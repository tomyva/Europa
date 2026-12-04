using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FreightCore.Infrastructure.Persistence;

public sealed class FreightDbContext(DbContextOptions<FreightDbContext> options) : DbContext(options)
{
    public DbSet<ShipmentRow> Shipments => Set<ShipmentRow>();
    public DbSet<CustomerRow> Customers => Set<CustomerRow>();
    public DbSet<DepotRow> Depots => Set<DepotRow>();
    public DbSet<AddressRow> Addresses => Set<AddressRow>();
    public DbSet<PackageRow> Packages => Set<PackageRow>();
    public DbSet<HistoryRow> ShipmentStatusHistory => Set<HistoryRow>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyConfigurationsFromAssembly(typeof(FreightDbContext).Assembly);
}

public sealed class FreightDbContextFactory : IDbContextFactory<FreightDbContext>, IDesignTimeDbContextFactory<FreightDbContext>
{
    public const string DefaultConnection = @"Server=(localdb)\MSSQLLocalDB;Database=FreightCore;Trusted_Connection=True;TrustServerCertificate=True;";
    private readonly string _connection;
    public FreightDbContextFactory() : this(DefaultConnection) { }
    public FreightDbContextFactory(string connection) => _connection = connection;
    public FreightDbContext CreateDbContext() => new(new DbContextOptionsBuilder<FreightDbContext>().UseSqlServer(_connection).Options);
    public FreightDbContext CreateDbContext(string[] args) => CreateDbContext();
}
