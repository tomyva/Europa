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
        Shipments = new ObservableCollection<Shipment>();
        _shipmentCollectionViewSource = new CollectionViewSource { Source = Shipments };
        ShipmentsView = _shipmentCollectionViewSource.View;
        _shipmentCollectionViewSource.Filter += OnShipmentFilter;
        _shipmentCollectionViewSource.SortDescriptions.Add(
            new SortDescription(nameof(Shipment.BookingDate), ListSortDirection.Descending));
        StatusFilters = [new("All statuses", null), .. Enum.GetValues<ShipmentStatus>().Select(status => new ShipmentStatusFilterOption(ShipmentStatusDisplayConverter.ToDisplayName(status), status))];
        WorkspaceTabs = [this];
        ActiveWorkspace = this;
        UpdateGroups();
        LoadPage();
    }

    public ObservableCollection<Shipment> Shipments { get; }
    public int PageNumber { get; private set; } = 1;
    public int TotalCount { get; private set; }
    public string PageLabel => $"Page {PageNumber} · {TotalCount:N0} shipments · 50 per page";
    [ObservableProperty] private string? operationError;

    private void LoadPage()
    {
        try
        {
            var page = _shipmentService.GetPage(new(PageNumber, 50, SearchText.Trim(), SelectedStatusFilter?.Status));
            TotalCount = page.TotalCount;
            if (PageNumber > 1 && page.Items.Count == 0) { PageNumber--; LoadPage(); return; }
            Shipments.Clear();
            foreach (var shipment in page.Items) Shipments.Add(shipment);
            SelectedShipment = null;
            OnPropertyChanged(nameof(PageLabel));
            PreviousPageCommand.NotifyCanExecuteChanged(); NextPageCommand.NotifyCanExecuteChanged();
            OperationError = null;
        }
        catch (Exception ex) { OperationError = $"Unable to load shipments: {ex.Message}"; }
    }
    private bool CanPreviousPage() => PageNumber > 1;
    private bool CanNextPage() => PageNumber * 50 < TotalCount;
    [RelayCommand(CanExecute = nameof(CanPreviousPage))]
    private void PreviousPage() { PageNumber--; LoadPage(); }
    [RelayCommand(CanExecute = nameof(CanNextPage))]
    private void NextPage() { PageNumber++; LoadPage(); }
    [RelayCommand] private void RefreshPage() => LoadPage();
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

    partial void OnSearchTextChanged(string value) { PageNumber = 1; LoadPage(); }

    partial void OnSelectedStatusFilterChanged(ShipmentStatusFilterOption? value) { PageNumber = 1; LoadPage(); }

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

        try
        {
            var cancelled = _shipmentService.TransitionShipment(
                SelectedShipment, ShipmentStatus.Cancelled, CancellationReasonDraft, DateTime.Now);
            ReplaceShipment(cancelled);
        }
        catch (Exception ex) { OperationError = ex.Message; }
    }

    [RelayCommand(CanExecute = nameof(CanApplyTransition))]
    private void ApplyTransition()
    {
        if (SelectedShipment is null || SelectedTransition is null)
            return;

        try
        {
            var updated = _shipmentService.TransitionShipment(
                SelectedShipment, SelectedTransition.Value, TransitionNote, DateTime.Now);
            ReplaceShipment(updated);
        }
        catch (Exception ex) { OperationError = ex.Message; }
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
        LoadPage();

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
        LoadPage();
        SelectedShipment = Shipments.FirstOrDefault(s => s.Id == updated.Id);
    }

}

public sealed record ShipmentStatusFilterOption(string Label, ShipmentStatus? Status)
{
    public override string ToString() => Label;
}
