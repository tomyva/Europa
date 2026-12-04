using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FreightCore.Application.Services;
using FreightCore.Domain.Entities;

namespace FreightCore.Desktop.ViewModels;

/// <summary>Editable shipment draft. Validation and view state stay outside the domain entity.</summary>
public partial class ShipmentEditorViewModel : ObservableValidator
{
    private readonly IShipmentService _shipmentService;
    private readonly EditorSnapshot _originalSnapshot;

    public ShipmentEditorViewModel(IShipmentService shipmentService, Shipment? source = null)
    {
        _shipmentService = shipmentService;
        SourceShipment = source;

        if (source is null)
        {
            BookingDate = DateTime.Today;
            CollectionCountryCode = "GB";
            DeliveryCountryCode = "NL";
            PackageType = "Euro pallet";
            PackageCount = 1;
            PalletCount = 1;
            WeightKg = 1m;
        }
        else
        {
            Load(source);
        }

        _originalSnapshot = Capture();
        ErrorsChanged += (_, _) => SaveCommand.NotifyCanExecuteChanged();
        ValidateAllProperties();
    }

    public Shipment? SourceShipment { get; }
    public bool IsNew => SourceShipment is null;
    public bool IsClosable => true;
    public string TabTitle => IsNew ? "New shipment" : $"Edit {SourceShipment!.ShipmentNumber}";
    public bool IsDirty => Capture() != _originalSnapshot;
    public bool CanClose => !IsDirty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter a shipment number.")]
    [StringLength(32, ErrorMessage = "Shipment number cannot exceed 32 characters.")]
    private string shipmentNumber = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter a customer name.")]
    [StringLength(120)]
    private string customer = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter an origin.")]
    private string origin = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter a destination.")]
    private string destination = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private DateTime bookingDate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the collection contact.")]
    private string collectionContact = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the collection address.")]
    private string collectionAddressLine1 = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string collectionAddressLine2 = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the collection town or city.")]
    private string collectionCity = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the collection postal code.")]
    private string collectionPostalCode = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter a 2-letter country code.")]
    [RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "Use a 2-letter country code, for example GB.")]
    private string collectionCountryCode = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the delivery contact.")]
    private string deliveryContact = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the delivery address.")]
    private string deliveryAddressLine1 = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string deliveryAddressLine2 = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the delivery town or city.")]
    private string deliveryCity = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the delivery postal code.")]
    private string deliveryPostalCode = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter a 2-letter country code.")]
    [RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "Use a 2-letter country code, for example NL.")]
    private string deliveryCountryCode = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Select the package type.")]
    private string packageType = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Describe the goods.")]
    private string goodsDescription = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Range(1, 100000, ErrorMessage = "Package count must be at least one.")]
    private int packageCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Range(0, 10000, ErrorMessage = "Pallet count cannot be negative.")]
    [CustomValidation(typeof(ShipmentEditorViewModel), nameof(ValidatePalletCount))]
    private int palletCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Weight must be greater than zero.")]
    private decimal weightKg;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Range(typeof(decimal), "0.01", "10000", ErrorMessage = "Length must be greater than zero when specified.")]
    private decimal? lengthCm;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Range(typeof(decimal), "0.01", "10000", ErrorMessage = "Width must be greater than zero when specified.")]
    private decimal? widthCm;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(CanClose))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyDataErrorInfo]
    [Range(typeof(decimal), "0.01", "10000", ErrorMessage = "Height must be greater than zero when specified.")]
    private decimal? heightCm;

    [ObservableProperty]
    private string? saveError;

    public bool CanSave => IsDirty && !HasErrors;

    public event Action<ShipmentEditorViewModel, Shipment>? Saved;
    public event Action<ShipmentEditorViewModel>? Cancelled;

    partial void OnPackageCountChanged(int value) => ValidateProperty(PalletCount, nameof(PalletCount));

    public static ValidationResult? ValidatePalletCount(int palletCount, ValidationContext context)
    {
        var editor = (ShipmentEditorViewModel)context.ObjectInstance;
        return palletCount <= editor.PackageCount
            ? ValidationResult.Success
            : new ValidationResult("Pallet count cannot exceed package count.", [nameof(PalletCount)]);
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        SaveError = null;
        ValidateAllProperties();
        if (!CanSave)
            return;

        var collection = new ShipmentAddress(CollectionContact.Trim(), CollectionAddressLine1.Trim(),
            NullIfEmpty(CollectionAddressLine2), CollectionCity.Trim(), null, CollectionPostalCode.Trim(),
            CollectionCountryCode.Trim().ToUpperInvariant());
        var delivery = new ShipmentAddress(DeliveryContact.Trim(), DeliveryAddressLine1.Trim(),
            NullIfEmpty(DeliveryAddressLine2), DeliveryCity.Trim(), null, DeliveryPostalCode.Trim(),
            DeliveryCountryCode.Trim().ToUpperInvariant());
        var package = new ShipmentPackage(PackageType.Trim(), PackageCount, PalletCount,
            GoodsDescription.Trim(), WeightKg, LengthCm, WidthCm, HeightCm);

        var shipment = SourceShipment is null
            ? Shipment.Book(ShipmentNumber.Trim(), Customer.Trim(), Origin.Trim(), Destination.Trim(),
                BookingDate, collection, delivery, package)
            : SourceShipment.UpdateBookingDetails(ShipmentNumber.Trim(), Customer.Trim(), Origin.Trim(),
                Destination.Trim(), BookingDate, collection, delivery, package);

        try
        {
            var saved = SourceShipment is null
                ? _shipmentService.CreateShipment(shipment)
                : _shipmentService.UpdateShipment(shipment);
            Saved?.Invoke(this, saved);
        }
        catch (InvalidOperationException exception)
        {
            SaveError = exception.Message;
        }
    }

    [RelayCommand]
    private void Cancel() => Cancelled?.Invoke(this);

    private void Load(Shipment source)
    {
        ShipmentNumber = source.ShipmentNumber;
        Customer = source.Customer;
        Origin = source.Origin;
        Destination = source.Destination;
        BookingDate = source.BookingDate;
        CollectionContact = source.CollectionAddress.ContactName;
        CollectionAddressLine1 = source.CollectionAddress.AddressLine1;
        CollectionAddressLine2 = source.CollectionAddress.AddressLine2 ?? string.Empty;
        CollectionCity = source.CollectionAddress.City;
        CollectionPostalCode = source.CollectionAddress.PostalCode;
        CollectionCountryCode = source.CollectionAddress.CountryCode;
        DeliveryContact = source.DeliveryAddress.ContactName;
        DeliveryAddressLine1 = source.DeliveryAddress.AddressLine1;
        DeliveryAddressLine2 = source.DeliveryAddress.AddressLine2 ?? string.Empty;
        DeliveryCity = source.DeliveryAddress.City;
        DeliveryPostalCode = source.DeliveryAddress.PostalCode;
        DeliveryCountryCode = source.DeliveryAddress.CountryCode;
        PackageType = source.Package.PackageType;
        GoodsDescription = source.Package.GoodsDescription;
        PackageCount = source.Package.PackageCount;
        PalletCount = source.Package.PalletCount;
        WeightKg = source.Package.GrossWeightKg;
        LengthCm = source.Package.LengthCm;
        WidthCm = source.Package.WidthCm;
        HeightCm = source.Package.HeightCm;
    }

    private EditorSnapshot Capture() => new(
        ShipmentNumber, Customer, Origin, Destination, BookingDate,
        CollectionContact, CollectionAddressLine1, CollectionAddressLine2, CollectionCity, CollectionPostalCode, CollectionCountryCode,
        DeliveryContact, DeliveryAddressLine1, DeliveryAddressLine2, DeliveryCity, DeliveryPostalCode, DeliveryCountryCode,
        PackageType, GoodsDescription, PackageCount, PalletCount, WeightKg, LengthCm, WidthCm, HeightCm);

    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record EditorSnapshot(
        string ShipmentNumber, string Customer, string Origin, string Destination, DateTime BookingDate,
        string CollectionContact, string CollectionLine1, string CollectionLine2, string CollectionCity, string CollectionPostalCode, string CollectionCountryCode,
        string DeliveryContact, string DeliveryLine1, string DeliveryLine2, string DeliveryCity, string DeliveryPostalCode, string DeliveryCountryCode,
        string PackageType, string GoodsDescription, int PackageCount, int PalletCount, decimal WeightKg,
        decimal? LengthCm, decimal? WidthCm, decimal? HeightCm);
}
