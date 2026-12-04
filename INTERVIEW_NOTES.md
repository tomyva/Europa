# Interview notes

Use these notes as a growing record of concepts and design decisions demonstrated by FreightCore. Add concrete implementation details and examples as each phase is completed.

## Preparation topics

### Modular monolith

FreightCore begins as one application with explicit business and technical boundaries. This keeps local development and deployment simple while making dependencies visible. A modular monolith is not a guarantee that splitting into services will be easy; boundaries still need to be enforced and cross-module transactions considered.

### WPF and MVVM

WPF uses XAML, dependency properties, binding, commands, routed events, and a dispatcher-bound UI thread. MVVM puts presentation state and interaction commands in view models so views can bind without owning business workflows. Data binding does not remove the need to understand notification interfaces, binding modes, validation, and dispatcher affinity.

### Dependency inversion and composition

Application use cases depend on abstractions for persistence or external services. Infrastructure provides implementations. The desktop/API entry point wires implementations through dependency injection. This permits in-memory implementations early and a LocalDB implementation later without making domain rules depend on a database.

### Persistence trade-offs

EF Core provides change tracking, relationships, migrations, and productive transactional writes. Dapper provides direct control over SQL and result mapping and can suit focused read models. Using both is a trade-off that adds two data access styles; FreightCore will use Dapper only when a concrete query benefits from it.

### Domain data model

Shipment and Consignment have separate roles: the shipment models a booked movement and operational lifecycle; consignments represent the units handled within it. Shipment events are operational milestones, while audit records track who changed system data and when. Payment allocations allow invoice settlement to be partial or split.

## Phase 1 implementation map

- `FreightCore.Desktop/App.xaml.cs`: composition root and WPF startup. It registers the service and view models, resolves `MainWindow`, and disposes the provider on exit.
- `MainWindow.xaml.cs`: assigns the injected `MainViewModel` as `DataContext`.
- `MainWindow.xaml`: binds navigation buttons and `ContentControl`; implicit `DataTemplate`s map view-model types to UserControls.
- `FreightCore.Domain/Entities/Shipment.cs`: UI-independent shipment data.
- `FreightCore.Application/Services/IShipmentService.cs`: application-facing service contract.
- `FreightCore.Infrastructure/Services/InMemoryShipmentService.cs`: fictional sample shipment source.
- `FreightCore.Desktop/ViewModels/ShipmentListViewModel.cs`: copies the service snapshot into an `ObservableCollection<Shipment>` and exposes selected-row state.
- `FreightCore.Desktop/Learning/ManualCounterViewModel.cs` and `ManualRelayCommand.cs`: explicit event and command implementation.
- `FreightCore.Desktop/Learning/ToolkitCounterViewModel.cs`: equivalent code using `[ObservableProperty]` and `[RelayCommand]` source generators.

### Binding and change notification

At runtime WPF evaluates a binding path against the source object's `DataContext`. For `ItemsSource="{Binding Shipments}"`, the data grid finds `Shipments` on `ShipmentListViewModel`, subscribes to collection-change notifications, and creates a row for each shipment. When a selected row changes, the two-way `SelectedItem` binding updates `SelectedShipment`. Binding to an ordinary `List<T>` displays its initial items, but the list does not notify WPF when it later adds or removes entries; `ObservableCollection<T>` raises `CollectionChanged` for those operations. It does not automatically observe changes to properties on each item; editable items also need `INotifyPropertyChanged`.

The manual example raises `PropertyChanged` after its backing field changes. Its `ManualRelayCommand` implements `ICommand`, so WPF can invoke it and ask whether it can execute. The toolkit example expresses the same intent with attributes; its source generator produces the observable property and command. The generator reduces repetitive code but does not change WPF's binding or command model.

### Startup, dependency injection, and separation

WPF constructs `App` and loads `App.xaml`, then calls `OnStartup`. `App` registers `IShipmentService` to `InMemoryShipmentService` and registers the view models and main window. The container creates `MainWindow`, supplies `MainViewModel`, and that view model receives dashboard and shipment view models; those view models receive the service contract. `MainWindow` sets its injected view model as `DataContext`. XAML's binding engine resolves properties and commands against that object graph. This keeps the domain from referencing WPF and lets a later phase replace the service implementation without rewriting shipment presentation.

The binding model is an example of the Observer pattern: the view subscribes to change notifications and refreshes affected UI. `ICommand` follows the Command pattern by representing an action and its availability as an object the view can bind to. These are complementary: commands carry user intent; notifications tell the view that state changed.

### Master-detail selection

`SelectedItem="{Binding SelectedShipment, Mode=TwoWay}"` connects the DataGrid's selection state back to the view model. When selection changes, CommunityToolkit's generated setter raises `PropertyChanged`. The detail `ContentControl` binds to that property; WPF selects the typed `DataTemplate` for a `Shipment` and uses it to render the item's properties. The empty-state `DataTrigger` watches the same selection. This keeps selection state testable without constructing a WPF control.

## Phase 2 implementation map

- `FreightCore.Domain/Entities/Shipment.cs`: immutable shipment record, booking update operation, allowed lifecycle transitions, exception notes, and status-history creation.
- `FreightCore.Domain/Entities/ShipmentAddress.cs`, `ShipmentPackage.cs`, and `ShipmentStatusHistory.cs`: value-like address/package details and an auditable sequence of status changes.
- `FreightCore.Application/Services/IShipmentService.cs` and `FreightCore.Infrastructure/Services/InMemoryShipmentService.cs`: create/read/update/transition boundary and mutable in-memory implementation with fictional samples.
- `FreightCore.Desktop/ViewModels/ShipmentListViewModel.cs`: selection, search, status filtering, sort/group controls, commands, and tab workspace lifecycle.
- `FreightCore.Desktop/ViewModels/ShipmentEditorViewModel.cs`: create/edit state, validation, dirty detection, and Save/Cancel behavior.
- `FreightCore.Desktop/Views/ShipmentBoardView.xaml` and `ShipmentEditorView.xaml`: shipment board/detail and editor forms.
- `FreightCore.Desktop/ViewModels/ShipmentWorkspaceTemplateSelector.cs`: chooses the board or editor DataTemplate for a workspace tab.
- `FreightCore.Desktop/Controls/ShipmentStatusBadge.cs`: custom control with a `Status` dependency property and status-specific template triggers.
- `FreightCore.Desktop/Controls/ShipmentInteractionAssist.cs`: attached properties connect DataGrid double-click and Enter key gestures to view-model commands.
- `FreightCore.Desktop/Themes/Colors.xaml` and `ControlStyles.xaml`: shared resources, styles, and control templates.
- `FreightCore.Tests`: lifecycle, filter/selection/command, and editor-validation unit tests.

### Binding, view updates, and validation

The shipment editor uses two-way bindings for editable values. `UpdateSourceTrigger=PropertyChanged` pushes text changes to the view model as the user types, so DataAnnotations validation and the Save command's `CanExecute` state can react immediately. This is appropriate for local form validation; expensive remote validation should be delayed or debounced.

The list is an `ObservableCollection<Shipment>` because create, update, and cancel operations change its membership or replace an item. The view model wraps it in a `CollectionViewSource` and exposes the resulting `ICollectionView`. The collection is the source data; the view is a UI-facing projection that can filter, sort, and group without rebuilding the source. `CollectionViewSource.Filter` applies the search/status predicate, while `SortDescriptions` and `GroupDescriptions` configure ordering and grouping. In WPF, the default view is shared for a given source collection, so an explicit view is useful when a screen needs its own view configuration.

`ShipmentEditorViewModel` derives from `ObservableValidator` and implements `INotifyDataErrorInfo`. Property changes trigger validation; WPF reads the error state through binding with `ValidatesOnNotifyDataErrors=True`. The `SaveCommand` can execute only when the editor is dirty and has no validation errors. `CanExecute` communicates availability to controls; the toolkit command raises `CanExecuteChanged` when relevant editor state changes. A disabled Save button is therefore a reflection of the same rule enforced by the command.

### Lifecycle, workspaces, and visual composition

The domain transition method enforces `Booked → Collected → At Origin Depot → In Transit → At Destination Depot → Out for Delivery → Delivered`. Customs hold can resume the interrupted status, failed delivery can be retried, and cancellation/delivery are terminal. Exception transitions require an explanatory note and every transition appends history. The view model asks the domain for allowed next states, then invokes the application service; the XAML presents only those choices. Domain enforcement still protects callers that bypass the UI.

The Road Freight view hosts tabs for a persistent shipment board and opened shipment editors. A `DataTemplateSelector` maps each workspace view model to its view template. `IsDirty` compares the draft with its original snapshot; Save commits the draft and Cancel discards it. A dirty editor cannot be closed accidentally through its tab close command. This is a small view-model navigation/lifecycle pattern: the list view model owns open workspaces and handles their close requests, while each editor owns its draft state.

The status badge demonstrates a WPF dependency property: `Status` participates in binding, styling, and dependency-property precedence. Its `ControlTemplate` defines the badge's visual tree and `DataTrigger`s choose status colors. A `DataTemplate` describes how a data object is displayed; a `ControlTemplate` replaces a control's visual structure. Styles apply shared property values and triggers, while a converter turns status enums into readable labels. Resource dictionaries keep colors/styles out of each individual view.

`ShipmentInteractionAssist` demonstrates attached dependency properties: reusable behavior is attached to a DataGrid/TextBox without subclassing those controls. The DataGrid's `MouseDoubleClick` is a bubbling routed event; the TextBox's `PreviewKeyDown` is a tunnelling event that travels from the root toward the focused element before the bubbling key event. Routed events can be handled at a parent or child in the visual/logical tree. The logical tree represents element/content relationships used for resource and property inheritance; the visual tree expands controls into their rendered parts. Template boundaries often make the visual tree much deeper than the logical tree.

### Practical Phase 2 exercises

1. Add a `Delayed` exception status with a required reason, a valid recovery path, and a history entry. Add domain and command tests.
2. Add a destination-city filter and a clear-filters command. Verify it composes with both text search and status filtering.
3. Add an editor field for customer reference. Make it required, show its validation message, and confirm Save remains disabled until it is valid.
4. Add a “duplicate shipment” action that opens a new editor prefilled from the selected shipment but assigns no shipment number until the learner supplies one.
5. Add a tab close prompt only for dirty drafts, then test Save, discard, and keep-editing outcomes.
6. Add an accessible keyboard workflow for opening a shipment and moving through legal lifecycle transitions; expose labels and meaningful focus order.

## Senior-level Phase 2 WPF interview questions

1. **Why use `ICollectionView` over the original `ObservableCollection<T>` for search, sorting, and grouping?** Explain source data versus a view projection, filter refresh behavior, shared default views, and how multiple screens can need different view state.
2. **How do `UpdateSourceTrigger`, binding mode, and `INotifyDataErrorInfo` interact in an editor?** Explain when values reach the source, how errors are surfaced, how command availability follows validation, and why view validation does not replace domain validation.
3. **How would you prevent an invalid shipment lifecycle transition when both a WPF client and a future API can change status?** Explain domain enforcement, allowed transitions, reason/audit history, application-service boundaries, and concurrency/persistence concerns.
4. **When would you create a custom control with dependency properties and a `ControlTemplate` instead of a `UserControl` or `DataTemplate`?** Discuss reusability, styling/templating, dependency-property value precedence, and whether consumers need to replace the visual tree.
5. **What are the logical and visual trees, and how do routed events use them?** Explain bubbling versus tunnelling, preview events, event handling across templates, and how to debug a handler that is not reached.
6. **How would you model dirty tab state and editor navigation without making the view own business behavior?** Discuss draft snapshots, Save/Cancel semantics, close requests, command `CanExecute`, lifetime/disposal, and unsaved-change UX.
7. **What can go wrong if a background task updates this shipment collection directly?** Discuss dispatcher affinity, marshaling to the UI thread, collection synchronization limits, cancellation, and keeping async work out of blocking UI commands.

## Senior-level WPF interview questions

1. **How does WPF resolve a binding path, and how would you diagnose a binding that silently shows a blank value?** Discuss the source `DataContext`, path/property spelling, `INotifyPropertyChanged`, binding mode, output/debug trace, and visual/logical tree inheritance.
2. **When is `ObservableCollection<T>` sufficient, and when must the item type also implement `INotifyPropertyChanged`?** Distinguish collection membership notifications from per-item property notifications; discuss threading and dispatcher affinity for updates.
3. **What does an `ICommand` implementation need to do, and how should `CanExecute` changes reach controls?** Discuss `Execute`, `CanExecute`, `CanExecuteChanged`, command requery, async command behavior, and avoiding `async void` outside event handlers.
4. **Where should dependency injection composition happen in a WPF application, and what lifetime would you choose for windows, view models, and a stateful service?** Discuss composition roots, singleton/shared state, transient screen state, disposal, and avoiding service-locator access from views.
5. **How would you keep a WPF desktop client and a future ASP.NET Core API on the same business rules without coupling them to the same presentation model?** Discuss domain/application boundaries, transport contracts, adapters, validation placement, and why XAML view models/EF entities should not become API contracts.

## Questions to revisit during implementation

- Which behavior belongs in a domain entity, an application use case, or a WPF view model, and why?
- How does WPF know a bound property changed? What happens when a background task updates a bound collection?
- How do command requery, async commands, cancellation, and exception reporting affect a responsive desktop UI?
- Where should validation run if both WPF and an API can invoke the same use case?
- What transaction boundary protects a shipment status change and its audit/event record?
- When would EF Core be preferable to Dapper, and how would a measured performance issue change that choice?
- How can an API be added while keeping business logic reusable and avoiding a desktop client that depends on EF entities?
- Which parts of this design are still applicable to .NET Framework WPF, and which hosting, project, or package mechanisms differ?
