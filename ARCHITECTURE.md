# FreightCore architecture proposal

## Approach

Use a pragmatic modular monolith: one deployable WPF application initially, organized around explicit boundaries and business use cases. Keep domain rules independent of WPF, SQL Server, and ASP.NET Core. Add projects only when a phase needs them.

### Phase 1 implementation

The first increment has four application projects: `FreightCore.Domain` owns the shipment model; `FreightCore.Application` defines `IShipmentService`; `FreightCore.Infrastructure` supplies `InMemoryShipmentService`; and `FreightCore.Desktop` owns WPF views, view models, manual MVVM teaching examples, and the composition root. `FreightCore.Tests` now contains view-model unit tests. This is a deliberately small vertical slice. The interface and sample service return a read-only snapshot; the desktop copies it into an `ObservableCollection` for WPF collection notifications. No database package or database dependency is present.

### Phase 2 increment 1: master-detail selection

`ShipmentListViewModel.SelectedShipment` is the selection source. The grid's two-way `SelectedItem` binding updates it; a detail `ContentControl` presents the selected entity through a `DataTemplate`, and a style trigger shows an empty-state message when there is no selection. Selection display logic stays in the view; the view model exposes state and does not reference WPF controls. Tests cover loading the service snapshot and notifying when the selection changes.

### Phase 2: shipment workflows

- `Shipment` is an immutable record. Booking edits and status changes return replacement snapshots, so `ObservableCollection` replacement notifies the grid without making the domain entity a WPF view model.
- The lifecycle is enforced in the domain: Booked → Collected → At Origin Depot → In Transit → At Destination Depot → Out for Delivery → Delivered. Customs Hold remembers the previous operational state and can resume it; Failed Delivery can return to Out for Delivery; cancellation, customs hold, and failed delivery require a note. Delivered and Cancelled are terminal.
- `IShipmentService` supports in-memory create, update, and status transitions. Shipment numbers are unique ignoring case. The collection and delivery addresses, package profile, pallet/package counts, dimensions, and append-only status-history snapshots live on the shipment.
- `ShipmentListViewModel` creates a `CollectionViewSource` over its `ObservableCollection`. The resulting `ICollectionView` owns search/status filtering, default date sorting, user sorting, and optional status grouping. The source's `Filter` event evaluates the current query and filter values.
- `ShipmentEditorViewModel` derives from CommunityToolkit's `ObservableValidator`, which implements `INotifyDataErrorInfo`. The draft is separate from the domain record. It compares an original snapshot with current fields for `IsDirty`; Save is enabled only for changed, valid data. Explicit Cancel discards the draft. A dirty editor tab cannot be closed with its close button.
- The board and editors share a TabControl workspace. `ShipmentWorkspaceTemplateSelector` selects the board or editor `DataTemplate` based on the tab view-model type. Save and Cancel events let the list view model replace/create the entity and manage workspace lifetime.
- `ShipmentStatusBadge.Status` is a WPF dependency property; its `ControlTemplate` and status triggers style the rendered status. `ShipmentStatusDisplayConverter` provides readable labels and group names. Resource dictionaries separate colours from control styles.
- `ShipmentInteractionAssist` demonstrates attached dependency properties. Its DataGrid `MouseDoubleClick` handler uses the bubbling routed event to open the selected shipment; its TextBox `PreviewKeyDown` handler uses the tunnelling event to submit a valid form on Enter. It delegates to `ICommand` and does not put business logic in code-behind.

The view model references WPF's `ICollectionView` because filtering, sorting, and grouping are presentation concerns. Domain and application projects remain WPF-independent. When LocalDB arrives, the repository implementation can replace the in-memory service without changing those view behaviors.

The desktop currently uses CommunityToolkit source generators in its production view models. The dashboard also hosts a small manual counter example using `INotifyPropertyChanged` and a hand-written `ICommand`, alongside the equivalent toolkit implementation.

## Proposed solution shape

```text
FreightCore.sln
├── FreightCore.Desktop       # WPF views, view models, navigation, desktop composition root
├── FreightCore.Domain        # Entities, value objects, domain rules; no UI or persistence dependencies
├── FreightCore.Application   # Use cases, validation, ports/interfaces, orchestration
├── FreightCore.Contracts     # Stable API/request-response contracts when the API is introduced
├── FreightCore.Infrastructure# EF Core, LocalDB, Dapper, external-system adapters, logging setup
├── FreightCore.Api           # ASP.NET Core endpoints and API composition root (later phase)
└── FreightCore.Tests         # Unit and integration tests as their dependencies are introduced
```

Create only the projects required by the current phase. The first WPF foundation may begin with fewer projects; split when a meaningful dependency boundary appears. Avoid a separate project for each business module unless deployment, ownership, or dependency needs justify it.

## Dependency direction

```text
Desktop ───────► Application ───────► Domain
   │                   ▲
   └── composition ─► Infrastructure ─► Domain

Api (later) ─────► Application
   └── composition ─► Infrastructure
```

Application defines the persistence and service interfaces it needs. Infrastructure implements them. Desktop and API compose those implementations at their entry points. Contracts are boundary DTOs for HTTP and are not the place for domain rules. Initially the desktop can call application use cases in-process; later, an API client adapter can replace that path while retaining the same user-facing application behavior.

## Responsibility guide

- **Domain:** shipment/customer concepts, invariants, and business status transitions. No WPF, EF Core, or HTTP references.
- **Application:** commands/queries and use-case orchestration; input validation; ports for persistence, time, and notifications where needed.
- **Infrastructure:** EF Core mappings/migrations, LocalDB context, Dapper read queries, file or external integration adapters, and technical logging configuration.
- **Desktop:** XAML, view models, navigation, display formatting, keyboard behavior, and presentation state. View models invoke application use cases and expose UI-friendly state.
- **API:** HTTP routes, authentication/serialization policies when required, mapping to application requests, and status/response translation.
- **Contracts:** versionable transport types shared at the API boundary, not shared WPF view models or EF entities.
- **Tests:** fast domain/application unit tests plus targeted persistence/API integration tests.

## Persistence progression

Phases 1–2 use in-memory implementations so WPF, CRUD, validation, and application boundaries can be learned without database setup. Phase 3 introduces SQL Server LocalDB, EF Core migrations, and a real repository implementation. Dapper is reserved for explicit read/reporting cases where hand-shaped SQL is useful; EF Core remains the standard unit-of-work and write path unless evidence supports another choice.

## Initial entity relationship proposal

This is a discussion model for later phases, not a schema commitment. Start with the road-freight slice and add other aggregates only when their workflows are implemented.

```mermaid
erDiagram
    CUSTOMER ||--o{ SHIPMENT : books
    SHIPMENT ||--|{ CONSIGNMENT : contains
    SHIPMENT ||--o{ SHIPMENT_EVENT : records
    SHIPMENT ||--o{ SHIPMENT_LEG : travels_as
    SHIPMENT ||--o{ CUSTOMS_DECLARATION : clears_through
    INVOICE ||--|{ INVOICE_LINE : contains
    SHIPMENT o|--o{ INVOICE_LINE : billed_by
    PAYMENT ||--o{ PAYMENT_ALLOCATION : allocates
    INVOICE ||--o{ PAYMENT_ALLOCATION : settled_by
    WAREHOUSE ||--o{ STOCK_BALANCE : holds
    PRODUCT ||--o{ STOCK_BALANCE : counted_as
    SHIPMENT_LEG o|--o| VEHICLE_ASSIGNMENT : may_use
    VEHICLE ||--o{ VEHICLE_ASSIGNMENT : assigned
    DRIVER ||--o{ VEHICLE_ASSIGNMENT : assigned
```

### Relationship notes

- A customer books many shipments. A shipment contains one or more consignments and accumulates timestamped operational events.
- A shipment may have multiple legs to represent handoffs or cross-border routing. Each leg can have a vehicle/driver assignment where the operating model requires one.
- A shipment may need more than one customs declaration as routes or jurisdictions require. Keep customs detail out of the initial road-freight entity until its phase.
- An invoice contains invoice lines; a line may reference a shipment, while a consolidated invoice can cover many shipments. Payments are allocated to invoices through an allocation entity so partial payments are possible.
- Stock is counted by product and warehouse. Receiving, picking, and dispatch records should become explicit transactional records when the warehouse module arrives; stock balance alone is not an audit trail.
- Air and sea operations can initially be represented by transport mode and mode-specific records added with those modules. Avoid a large inheritance tree before real workflows clarify shared versus mode-specific fields.
- Audit history should record actor, timestamp, action, target, and relevant change details. Operational shipment events and security/audit records serve different purposes and may need separate models.

## Patterns and trade-offs

- Use dependency injection to compose implementations and make use cases testable; keep registrations close to the executable composition roots.
- Use MVVM to separate WPF presentation state from XAML code-behind. A little code-behind is acceptable for view-only behavior that does not encode business rules.
- Prefer application services/use cases over a generic repository wrapper around every EF Core method. Repository interfaces should express useful business persistence needs.
- Use explicit workflow/status transitions where rules matter. Avoid event sourcing, microservices, CQRS frameworks, and generic plugin systems until a concrete requirement calls for them.

## Legacy .NET Framework comparison

Most boundaries and MVVM ideas transfer to .NET Framework WPF. Modern .NET uses SDK-style projects, current dependency injection and configuration packages, and a unified runtime; legacy applications often use `packages.config` or older package management, App.config, binding redirects, and a different hosting/composition setup. WPF binding, Dispatcher/thread affinity, commands, resources, and XAML fundamentals remain useful across both. Choose APIs available on the target framework when maintaining legacy applications.
