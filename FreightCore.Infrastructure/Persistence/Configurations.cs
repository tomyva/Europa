using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreightCore.Infrastructure.Persistence;

public sealed class ShipmentConfiguration : IEntityTypeConfiguration<ShipmentRow>
{
    public void Configure(EntityTypeBuilder<ShipmentRow> b)
    {
        b.ToTable("Shipments", t => {
            t.HasCheckConstraint("CK_Shipments_Status", "[Status] BETWEEN 0 AND 9 AND ([StatusBeforeCustomsHold] IS NULL OR [StatusBeforeCustomsHold] BETWEEN 0 AND 9)");
            t.HasCheckConstraint("CK_Shipments_Number", "LEN(LTRIM(RTRIM([ShipmentNumber]))) > 0");
        });
        b.HasKey(s => s.Id).IsClustered(false);
        b.Property(s => s.Id).ValueGeneratedNever();
        b.Property<long>("StorageId").UseIdentityColumn();
        b.HasIndex("StorageId").IsUnique().IsClustered();
        b.Property(s => s.ShipmentNumber).HasMaxLength(40).IsRequired();
        b.HasIndex(s => s.ShipmentNumber).IsUnique();
        b.Property(s => s.Origin).HasMaxLength(150).IsRequired(); b.Property(s => s.Destination).HasMaxLength(150).IsRequired();
        b.Property(s => s.RowVersion).IsRowVersion();
        b.HasIndex(s => new { s.BookingDate, s.Id }).IsDescending(true, false);
        b.HasIndex(s => new { s.Status, s.BookingDate, s.Id }).IsDescending(false, true, false);
        b.HasOne(s => s.Customer).WithMany().HasForeignKey(s => s.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(s => s.OriginDepot).WithMany().HasForeignKey(s => s.OriginDepotId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(s => s.DestinationDepot).WithMany().HasForeignKey(s => s.DestinationDepotId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(s => s.CollectionAddress).WithMany().HasForeignKey(s => s.CollectionAddressId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(s => s.DeliveryAddress).WithMany().HasForeignKey(s => s.DeliveryAddressId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(s => s.Package).WithOne().HasForeignKey<PackageRow>(p => p.ShipmentId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(s => s.History).WithOne().HasForeignKey(h => h.ShipmentId).OnDelete(DeleteBehavior.Cascade);
    }
}
public sealed class CustomerConfiguration : IEntityTypeConfiguration<CustomerRow>
{
    public void Configure(EntityTypeBuilder<CustomerRow> b)
    {
        b.ToTable("Customers"); b.HasKey(x => x.Id); b.Property(x => x.Name).HasMaxLength(120).IsRequired(); b.HasIndex(x => x.Name).IsUnique();
    }
}
public sealed class DepotConfiguration : IEntityTypeConfiguration<DepotRow>
{
    public void Configure(EntityTypeBuilder<DepotRow> b)
    {
        b.ToTable("Depots"); b.HasKey(x => x.Id); b.Property(x => x.Code).HasMaxLength(20).IsRequired(); b.Property(x => x.Name).HasMaxLength(120).IsRequired(); b.HasIndex(x => x.Code).IsUnique();
    }
}
public sealed class AddressConfiguration : IEntityTypeConfiguration<AddressRow>
{
    public void Configure(EntityTypeBuilder<AddressRow> b)
    {
        b.ToTable("Addresses", t => t.HasCheckConstraint("CK_Addresses_Country", "LEN([CountryCode]) = 2")); b.HasKey(x => x.Id);
        b.Property(x => x.ContactName).HasMaxLength(120).IsRequired(); b.Property(x => x.AddressLine1).HasMaxLength(200).IsRequired(); b.Property(x => x.AddressLine2).HasMaxLength(200);
        b.Property(x => x.City).HasMaxLength(100).IsRequired(); b.Property(x => x.Region).HasMaxLength(100); b.Property(x => x.PostalCode).HasMaxLength(20).IsRequired();
        b.Property(x => x.CountryCode).HasMaxLength(2).IsRequired(); b.Property(x => x.Phone).HasMaxLength(40); b.Property(x => x.Email).HasMaxLength(254);
        b.HasIndex(x => new { x.CountryCode, x.PostalCode });
    }
}
public sealed class PackageConfiguration : IEntityTypeConfiguration<PackageRow>
{
    public void Configure(EntityTypeBuilder<PackageRow> b)
    {
        b.ToTable("Packages", t => {
            t.HasCheckConstraint("CK_Packages_CountWeight", "[PackageCount] > 0 AND [PalletCount] >= 0 AND [PalletCount] <= [PackageCount] AND [GrossWeightKg] > 0");
            t.HasCheckConstraint("CK_Packages_Dimensions", "([LengthCm] IS NULL OR [LengthCm] > 0) AND ([WidthCm] IS NULL OR [WidthCm] > 0) AND ([HeightCm] IS NULL OR [HeightCm] > 0)");
        });
        b.HasKey(x => x.ShipmentId); b.Property(x => x.PackageType).HasMaxLength(60).IsRequired(); b.Property(x => x.GoodsDescription).HasMaxLength(500).IsRequired();
        b.Property(x => x.GrossWeightKg).HasPrecision(18, 2); b.Property(x => x.LengthCm).HasPrecision(10, 2); b.Property(x => x.WidthCm).HasPrecision(10, 2); b.Property(x => x.HeightCm).HasPrecision(10, 2);
    }
}
public sealed class HistoryConfiguration : IEntityTypeConfiguration<HistoryRow>
{
    public void Configure(EntityTypeBuilder<HistoryRow> b)
    {
        b.ToTable("ShipmentStatusHistory", t => t.HasCheckConstraint("CK_History_StatusSequence", "[Sequence] > 0 AND [Status] BETWEEN 0 AND 9 AND ([PreviousStatus] IS NULL OR [PreviousStatus] BETWEEN 0 AND 9)"));
        b.HasKey(x => new { x.ShipmentId, x.Sequence }); b.Property(x => x.Note).HasMaxLength(1000).IsRequired();
        b.HasIndex(x => x.OccurredAt);
    }
}
