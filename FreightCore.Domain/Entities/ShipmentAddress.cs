namespace FreightCore.Domain.Entities;

public sealed record ShipmentAddress(
    string ContactName,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string? Region,
    string PostalCode,
    string CountryCode,
    string? Phone = null,
    string? Email = null);
