using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Data;
using FreightCore.Application.Services;
using FreightCore.Desktop.Converters;
using FreightCore.Domain.Entities;

namespace FreightCore.Desktop.ViewModels;

public partial class ShipmentListViewModel : ObservableObject
{
    private readonly IShipmentService _shipmentService;
    private readonly CollectionViewSource _shipmentCollectionViewSource;

    public ShipmentListViewModel(IShipmentService shipmentService)
    {
        _shipmentService = shipmentService;
        Shipments = new ObservableCollection<Shipment>(shipmentService.GetShipments());
        _shipmentCollectionViewSource = new CollectionViewSource { Source = Shipments };
        ShipmentsView = _shipmentCollectionViewSource.View;
        _shipmentCollectionViewSource.Filter += OnShipmentFilter;
        _shipmentCollectionViewSource.SortDescriptions.Add(
            new SortDescription(nameof(Shipment.BookingDate), ListSortDirection.Descending));
        StatusFilters = [new("All statuses", null), .. Enum.GetValues<ShipmentStatus>().Select(status => new ShipmentStatusFilterOption(ShipmentStatusDisplayConverter.ToDisplayName(status), status))];
        WorkspaceTabs = [this];
        ActiveWorkspace = this;
        UpdateGroups();
    }

    public ObservableCollection<Shipment> Shipments { get; }
    public ICollectionView ShipmentsView { get; }
    public IReadOnlyList<ShipmentStatusFilterOption> StatusFilters { get; }
    public ObservableCollection<object> WorkspaceTabs { get; }
    public string TabTitle => "Shipment Board";
    public bool IsClosable => false;

    public IReadOnlyList<ShipmentStatus> AvailableTransitions => SelectedShipment?.GetAllowedTransitions() ?? [];

    [ObservableProperty]
    private object activeWorkspace = null!;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditSelectedShipmentCommand), nameof(CancelSelectedShipmentCommand), nameof(ApplyTransitionCommand))]
    private Shipment? selectedShipment;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private ShipmentStatusFilterOption? selectedStatusFilter;

    [ObservableProperty]
    private bool groupByStatus = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyTransitionCommand))]
    private ShipmentStatus? selectedTransition;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyTransitionCommand))]
    private string transitionNote = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelSelectedShipmentCommand))]
    private string cancellationReasonDraft = string.Empty;

    partial void OnSelectedShipmentChanged(Shipment? value)
    {
        OnPropertyChanged(nameof(AvailableTransitions));
        SelectedTransition = AvailableTransitions.FirstOrDefault(status => status != ShipmentStatus.Cancelled);
        TransitionNote = string.Empty;
        CancellationReasonDraft = string.Empty;
        EditSelectedShipmentCommand.NotifyCanExecuteChanged();
        CancelSelectedShipmentCommand.NotifyCanExecuteChanged();
        ApplyTransitionCommand.NotifyCanExecuteChanged();
    }

    partial void OnSearchTextChanged(string value) => ShipmentsView.Refresh();

    partial void OnSelectedStatusFilterChanged(ShipmentStatusFilterOption? value) => ShipmentsView.Refresh();

    partial void OnGroupByStatusChanged(bool value) => UpdateGroups();

    [RelayCommand]
    private void OpenNewShipment()
    {
        var editor = new ShipmentEditorViewModel(_shipmentService);
        AttachEditor(editor);
        WorkspaceTabs.Add(editor);
        ActiveWorkspace = editor;
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void EditSelectedShipment()
    {
        if (SelectedShipment is null)
            return;

        var editor = new ShipmentEditorViewModel(_shipmentService, SelectedShipment);
        AttachEditor(editor);
        WorkspaceTabs.Add(editor);
        ActiveWorkspace = editor;
    }

    [RelayCommand(CanExecute = nameof(CanCloseWorkspace))]
    private void CloseWorkspace(object? workspace)
    {
        if (workspace is not ShipmentEditorViewModel editor || !editor.CanClose)
            return;

        WorkspaceTabs.Remove(editor);
        ActiveWorkspace = this;
    }

    [RelayCommand(CanExecute = nameof(CanCancelSelectedShipment))]
    private void CancelSelectedShipment()
    {
        if (SelectedShipment is null)
            return;

        var cancelled = _shipmentService.TransitionShipment(
            SelectedShipment.Id, ShipmentStatus.Cancelled, CancellationReasonDraft, DateTime.Now);
        ReplaceShipment(cancelled);
    }

    [RelayCommand(CanExecute = nameof(CanApplyTransition))]
    private void ApplyTransition()
    {
        if (SelectedShipment is null || SelectedTransition is null)
            return;

        var updated = _shipmentService.TransitionShipment(
            SelectedShipment.Id, SelectedTransition.Value, TransitionNote, DateTime.Now);
        ReplaceShipment(updated);
    }

    private bool HasSelection() => SelectedShipment is not null;

    private bool CanCloseWorkspace(object? workspace) => workspace is ShipmentEditorViewModel editor && editor.CanClose;

    private bool CanCancelSelectedShipment() => SelectedShipment is not null &&
        SelectedShipment.GetAllowedTransitions().Contains(ShipmentStatus.Cancelled) &&
        !string.IsNullOrWhiteSpace(CancellationReasonDraft);

    private bool CanApplyTransition() => SelectedShipment is not null && SelectedTransition is { } status &&
        SelectedShipment.GetAllowedTransitions().Contains(status) &&
        (status is not (ShipmentStatus.CustomsHold or ShipmentStatus.Cancelled or ShipmentStatus.FailedDelivery) ||
         !string.IsNullOrWhiteSpace(TransitionNote));

    private bool IsShipmentVisible(object item)
    {
        if (item is not Shipment shipment)
            return false;

        var query = SearchText.Trim();
        var matchesSearch = query.Length == 0 ||
            shipment.ShipmentNumber.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            shipment.Customer.Contains(query, StringComparison.OrdinalIgnoreCase);
        var matchesStatus = SelectedStatusFilter?.Status is null || shipment.Status == SelectedStatusFilter.Status;
        return matchesSearch && matchesStatus;
    }

    private void OnShipmentFilter(object sender, FilterEventArgs e) => e.Accepted = IsShipmentVisible(e.Item);

    private void UpdateGroups()
    {
        if (_shipmentCollectionViewSource is null)
            return;

        _shipmentCollectionViewSource.GroupDescriptions.Clear();
        if (GroupByStatus)
            _shipmentCollectionViewSource.GroupDescriptions.Add(new PropertyGroupDescription(
                nameof(Shipment.Status), new ShipmentStatusDisplayConverter()));
        ShipmentsView?.Refresh();
    }

    private void AttachEditor(ShipmentEditorViewModel editor)
    {
        editor.Saved += OnEditorSaved;
        editor.Cancelled += OnEditorCancelled;
        editor.PropertyChanged += OnEditorPropertyChanged;
    }

    private void OnEditorSaved(ShipmentEditorViewModel editor, Shipment shipment)
    {
        if (editor.IsNew)
            Shipments.Add(shipment);
        else
            ReplaceShipment(shipment);

        SelectedShipment = shipment;
        ShipmentsView.Refresh();
        WorkspaceTabs.Remove(editor);
        ActiveWorkspace = this;
    }

    private void OnEditorCancelled(ShipmentEditorViewModel editor)
    {
        WorkspaceTabs.Remove(editor);
        ActiveWorkspace = this;
    }

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ShipmentEditorViewModel.CanClose) or nameof(ShipmentEditorViewModel.IsDirty))
            CloseWorkspaceCommand.NotifyCanExecuteChanged();
    }

    private void ReplaceShipment(Shipment updated)
    {
        var index = Shipments.ToList().FindIndex(shipment => shipment.Id == updated.Id);
        if (index < 0)
            return;

        Shipments[index] = updated;
        SelectedShipment = updated;
        ShipmentsView.Refresh();
    }

}

public sealed record ShipmentStatusFilterOption(string Label, ShipmentStatus? Status)
{
    public override string ToString() => Label;
}
