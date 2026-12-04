namespace FreightCore.Domain.Entities;

public sealed record ShipmentPackage(
    string PackageType,
    int PackageCount,
    int PalletCount,
    string GoodsDescription,
    decimal GrossWeightKg,
    decimal? LengthCm = null,
    decimal? WidthCm = null,
    decimal? HeightCm = null);
