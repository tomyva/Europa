using FreightCore.Application.Services;
using FreightCore.Desktop.ViewModels;
using FreightCore.Domain.Entities;
using Xunit;

namespace FreightCore.Tests.ViewModels;

public sealed class ShipmentListViewModelTests
{
    [Fact]
    public void Constructor_CopiesServiceShipments_AndStartsWithoutSelection()
    {
        var first = CreateShipment("FC-TEST-001", "Northstar Retail Ltd");
        var second = CreateShipment("FC-TEST-002", "Meridian Components");
        var viewModel = new ShipmentListViewModel(new TestShipmentService(first, second));

        Assert.Equal(2, viewModel.Shipments.Count);
        Assert.Contains(first, viewModel.Shipments);
        Assert.Contains(second, viewModel.Shipments);
        Assert.Null(viewModel.SelectedShipment);
    }

    [Fact]
    public void SelectedShipment_WhenChanged_RaisesPropertyChanged()
    {
        var shipment = CreateShipment("FC-TEST-003", "BluePeak Medical");
        var viewModel = new ShipmentListViewModel(new TestShipmentService(shipment));
        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        viewModel.SelectedShipment = shipment;

        Assert.Same(shipment, viewModel.SelectedShipment);
        Assert.Contains(nameof(viewModel.SelectedShipment), changedProperties);
    }

    [Fact]
    public void SearchText_FiltersShipmentNumberAndCustomer()
    {
        var first = CreateShipment("FC-TEST-101", "Northstar Retail Ltd");
        var second = CreateShipment("FC-TEST-102", "Meridian Components");
        var viewModel = new ShipmentListViewModel(new TestShipmentService(first, second));

        viewModel.SearchText = "northstar";

        Assert.Equal([first], viewModel.ShipmentsView.Cast<Shipment>().ToArray());
        viewModel.SearchText = "TEST-102";
        Assert.Equal([second], viewModel.ShipmentsView.Cast<Shipment>().ToArray());
    }

    [Fact]
    public void StatusFilterAndGroupToggle_RefreshCollectionView()
    {
        var booked = CreateShipment("FC-TEST-201", "Northstar Retail Ltd");
        var delivered = CreateShipment("FC-TEST-202", "Meridian Components")
            .TransitionTo(ShipmentStatus.Collected, DateTime.Today)
            .TransitionTo(ShipmentStatus.AtOriginDepot, DateTime.Today)
            .TransitionTo(ShipmentStatus.InTransit, DateTime.Today)
            .TransitionTo(ShipmentStatus.AtDestinationDepot, DateTime.Today)
            .TransitionTo(ShipmentStatus.OutForDelivery, DateTime.Today)
            .TransitionTo(ShipmentStatus.Delivered, DateTime.Today);
        var viewModel = new ShipmentListViewModel(new TestShipmentService(booked, delivered));

        Assert.Equal(nameof(Shipment.BookingDate), viewModel.ShipmentsView.SortDescriptions.Single().PropertyName);
        Assert.Single(viewModel.ShipmentsView.GroupDescriptions);

        viewModel.SelectedStatusFilter = new("Delivered", ShipmentStatus.Delivered);
        viewModel.GroupByStatus = false;

        Assert.Equal([delivered], viewModel.ShipmentsView.Cast<Shipment>().ToArray());
        Assert.Empty(viewModel.ShipmentsView.GroupDescriptions);
    }

    [Fact]
    public void CancelSelectedShipment_RequiresReason_AndAddsHistoryEntry()
    {
        var shipment = CreateShipment("FC-TEST-301", "Northstar Retail Ltd");
        var viewModel = new ShipmentListViewModel(new TestShipmentService(shipment));
        viewModel.SelectedShipment = shipment;

        Assert.False(viewModel.CancelSelectedShipmentCommand.CanExecute(null));
        viewModel.CancellationReasonDraft = "Customer cancelled before collection";
        Assert.True(viewModel.CancelSelectedShipmentCommand.CanExecute(null));

        viewModel.CancelSelectedShipmentCommand.Execute(null);

        Assert.Equal(ShipmentStatus.Cancelled, viewModel.SelectedShipment!.Status);
        Assert.Equal("Customer cancelled before collection", viewModel.SelectedShipment.StatusHistory[^1].Note);
    }

    [Fact]
    public void OpenNewShipmentCommand_CreatesAndActivatesEditorWorkspace()
    {
        var viewModel = new ShipmentListViewModel(new TestShipmentService());

        viewModel.OpenNewShipmentCommand.Execute(null);

        Assert.Equal(2, viewModel.WorkspaceTabs.Count);
        Assert.IsType<ShipmentEditorViewModel>(viewModel.ActiveWorkspace);
    }

    private static Shipment CreateShipment(string number, string customer) => Shipment.Book(
        number, customer, "Birmingham, UK", "Rotterdam, NL", new DateTime(2026, 12, 4),
        new ShipmentAddress("Warehouse Team", "12 Canal Road", null, "Birmingham", null, "B1 4AA", "GB"),
        new ShipmentAddress("Receiving Team", "8 Havenstraat", null, "Rotterdam", null, "3011 AA", "NL"),
        new ShipmentPackage("Euro pallet", 72, 2, "Household goods", 840m, 120m, 80m, 160m));

    private sealed class TestShipmentService(params Shipment[] initialShipments) : IShipmentService
    {
        private readonly List<Shipment> _shipments = [.. initialShipments];

        public IReadOnlyList<Shipment> GetShipments() => _shipments.ToArray();

        public Shipment CreateShipment(Shipment shipment)
        {
            _shipments.Add(shipment);
            return shipment;
        }

        public Shipment UpdateShipment(Shipment shipment)
        {
            var index = _shipments.FindIndex(existing => existing.Id == shipment.Id);
            _shipments[index] = shipment;
            return shipment;
        }

        public Shipment TransitionShipment(Guid shipmentId, ShipmentStatus status, string? note, DateTime occurredAt)
        {
            var index = _shipments.FindIndex(existing => existing.Id == shipmentId);
            _shipments[index] = _shipments[index].TransitionTo(status, occurredAt, note);
            return _shipments[index];
        }
    }
}
