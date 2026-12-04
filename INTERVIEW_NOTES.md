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
