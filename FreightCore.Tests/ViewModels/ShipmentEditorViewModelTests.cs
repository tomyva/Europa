using FreightCore.Application.Services;
using FreightCore.Desktop.ViewModels;
using FreightCore.Domain.Entities;
using Xunit;

namespace FreightCore.Tests.ViewModels;

public sealed class ShipmentEditorViewModelTests
{
    [Fact]
    public void NewEditor_ReportsValidationErrors_AndEnablesSaveAfterValidInput()
    {
        var service = new TestShipmentService();
        var viewModel = new ShipmentEditorViewModel(service);

        Assert.True(viewModel.HasErrors);
        Assert.False(viewModel.SaveCommand.CanExecute(null));

        FillValidDraft(viewModel);

        Assert.False(viewModel.HasErrors);
        Assert.True(viewModel.IsDirty);
        Assert.True(viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void SaveCommand_CreatesShipmentWithAddressesAndPackageProfile()
    {
        var service = new TestShipmentService();
        var viewModel = new ShipmentEditorViewModel(service);
        FillValidDraft(viewModel);

        viewModel.SaveCommand.Execute(null);

        var shipment = Assert.Single(service.GetShipments());
        Assert.Equal("FC-NEW-001", shipment.ShipmentNumber);
        Assert.Equal("Birmingham", shipment.CollectionAddress.City);
        Assert.Equal("Rotterdam", shipment.DeliveryAddress.City);
        Assert.Equal(24, shipment.PackageCount);
        Assert.Equal(4, shipment.PalletCount);
        Assert.Equal(1250m, shipment.WeightKg);
        Assert.Equal(ShipmentStatus.Booked, shipment.Status);
        Assert.Single(shipment.StatusHistory);
    }

    [Fact]
    public void EditingExistingShipment_TracksUnsavedChanges_AndCancelLeavesOriginalIntact()
    {
        var original = CreateShipment();
        var service = new TestShipmentService(original);
        var viewModel = new ShipmentEditorViewModel(service, original);
        var cancelled = false;
        viewModel.Cancelled += _ => cancelled = true;

        Assert.False(viewModel.IsDirty);
        Assert.True(viewModel.CanClose);
        viewModel.Customer = "Changed Customer Ltd";

        Assert.True(viewModel.IsDirty);
        Assert.False(viewModel.CanClose);
        Assert.True(viewModel.SaveCommand.CanExecute(null));

        viewModel.CancelCommand.Execute(null);

        Assert.True(cancelled);
        Assert.Equal("Northstar Retail Ltd", Assert.Single(service.GetShipments()).Customer);
    }

    [Fact]
    public void ShipmentNumberIsValidatedAsRequired()
    {
        var viewModel = new ShipmentEditorViewModel(new TestShipmentService());
        FillValidDraft(viewModel);
        viewModel.ShipmentNumber = string.Empty;

        Assert.True(viewModel.HasErrors);
        Assert.False(viewModel.SaveCommand.CanExecute(null));
        Assert.NotEmpty(viewModel.GetErrors(nameof(viewModel.ShipmentNumber)));
    }

    [Fact]
    public void PalletCountCannotExceedPackageCount()
    {
        var viewModel = new ShipmentEditorViewModel(new TestShipmentService());
        FillValidDraft(viewModel);
        viewModel.PackageCount = 2;
        viewModel.PalletCount = 3;

        Assert.True(viewModel.HasErrors);
        Assert.False(viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void SaveEditingShipment_UpdatesBookingDetailsAndPreservesLifecycleHistory()
    {
        var source = CreateShipment();
        var service = new TestShipmentService(source);
        var editor = new ShipmentEditorViewModel(service, source);
        editor.Customer = "Northstar Retail Group";
        editor.CollectionCity = "Solihull";
        editor.SaveCommand.Execute(null);

        var updated = Assert.Single(service.GetShipments());
        Assert.Equal("Northstar Retail Group", updated.Customer);
        Assert.Equal("Solihull", updated.CollectionAddress.City);
        Assert.Equal(source.Status, updated.Status);
        Assert.Equal(source.StatusHistory, updated.StatusHistory);
    }

    private static void FillValidDraft(ShipmentEditorViewModel viewModel)
    {
        viewModel.ShipmentNumber = "FC-NEW-001";
        viewModel.Customer = "Northstar Retail Ltd";
        viewModel.Origin = "Birmingham, UK";
        viewModel.Destination = "Rotterdam, NL";
        viewModel.CollectionContact = "Warehouse Team";
        viewModel.CollectionAddressLine1 = "12 Canal Road";
        viewModel.CollectionCity = "Birmingham";
        viewModel.CollectionPostalCode = "B1 4AA";
        viewModel.DeliveryContact = "Receiving Team";
        viewModel.DeliveryAddressLine1 = "8 Havenstraat";
        viewModel.DeliveryCity = "Rotterdam";
        viewModel.DeliveryPostalCode = "3011 AA";
        viewModel.PackageType = "Euro pallet";
        viewModel.PackageCount = 24;
        viewModel.PalletCount = 4;
        viewModel.WeightKg = 1250m;
        viewModel.GoodsDescription = "Packaged homeware";
    }

    private static Shipment CreateShipment() => Shipment.Book(
        "FC-TEST-EDIT", "Northstar Retail Ltd", "Birmingham, UK", "Rotterdam, NL", new DateTime(2026, 12, 4),
        new ShipmentAddress("Warehouse Team", "12 Canal Road", null, "Birmingham", null, "B1 4AA", "GB"),
        new ShipmentAddress("Receiving Team", "8 Havenstraat", null, "Rotterdam", null, "3011 AA", "NL"),
        new ShipmentPackage("Euro pallet", 24, 4, "Packaged homeware", 1250m));

    private sealed class TestShipmentService(params Shipment[] initialShipments) : IShipmentService
    {
        private readonly List<Shipment> _shipments = [.. initialShipments];
        public IReadOnlyList<Shipment> GetShipments() => _shipments.ToArray();
        public Shipment CreateShipment(Shipment shipment) { _shipments.Add(shipment); return shipment; }
        public Shipment UpdateShipment(Shipment shipment) { var i = _shipments.FindIndex(x => x.Id == shipment.Id); _shipments[i] = shipment; return shipment; }
        public Shipment TransitionShipment(Guid id, ShipmentStatus status, string? note, DateTime at) { var i = _shipments.FindIndex(x => x.Id == id); _shipments[i] = _shipments[i].TransitionTo(status, at, note); return _shipments[i]; }
    }
}
