# FreightCore requirements

## Product purpose

Build a professional desktop learning project for logistics operations and senior .NET/WPF interview preparation. Use fictional operational and financial records. Keep an independent identity and never use Europa's logo, proprietary terminology, or claims about its internal systems.

## Business capabilities

The long-term product scope includes:

- Road Freight: shipments, consignments, milestones, and operational search.
- Finance: invoices, payments, credit control, and accounting workflows.
- Warehouse: receiving, inventory, picking, and dispatch.
- Customs and Cross-Border Operations: declarations, clearance, international shipment coordination, and DDP workflows.
- Air Freight and Sea Freight: mode-specific cargo operations.
- Fleet Management: vehicles, drivers, and assignments.
- Customer Portal: customer self-service and shipment tracking.
- Core Services: shared application services.
- Integration: external systems and EDI messages.

The implementation roadmap introduces these capabilities incrementally; the initial deliverable is not the entire product.

## User experience

The desktop application should provide an enterprise-style shell with left navigation, operational dashboards, tabbed workspaces, searchable/filterable data grids, master-detail views, editing forms, validation, status indicators, keyboard shortcuts, progress feedback, audit history, and non-blocking notifications. Use reusable WPF styles and resource dictionaries with navy, white, neutral grey, and restrained status colours. Favor readable data density, consistent spacing, and accessible keyboard use. Avoid excessive animation, decorative effects, and consumer-mobile layouts.

## Technical and architectural requirements

- C#, WPF, XAML, and .NET 10 LTS for the desktop client.
- CommunityToolkit.Mvvm and Microsoft.Extensions.DependencyInjection where appropriate.
- Start as a pragmatic modular monolith. Business rules must not depend on WPF or persistence technology.
- Use in-memory data for Phases 1 and 2. Start SQL Server LocalDB in Phase 3 with EF Core migrations and this connection string: `Server=(localdb)\MSSQLLocalDB;Database=FreightCore;Trusted_Connection=True;TrustServerCertificate=True;`.
- Use Dapper for focused queries only when its control or performance is useful; avoid duplicating EF Core use without a reason.
- Add ASP.NET Core Web API when the roadmap reaches the API phase. Keep application use cases reusable by desktop and API frontends.
- Introduce Serilog, xUnit, and Git in the phases where they support the work. Choose stable package releases compatible with the target framework at implementation time.
- Do not require Docker, PostgreSQL, or a separate SQL Server installation.

## Learning requirements

Implement in small, reviewable increments. Explain the business need, technical mechanism, trade-offs, patterns, and important code. Demonstrate underlying WPF mechanisms manually where it helps learning, then refactor to CommunityToolkit.Mvvm. Include a practical exercise and senior-level interview questions for each major feature. Compare with equivalent .NET Framework approaches when relevant. Verify builds and tests when requested and possible; report only checks that were actually run.

## Phase 1 delivery

The Phase 1 increment delivered the WPF application shell, dashboard, road-freight shipment list, future-module placeholders, shipment domain model, in-memory shipment service, service interface, dependency injection, observable collections, data binding, commands, and manual plus CommunityToolkit MVVM examples. Phase 2 added shipment editing, search, validation, lifecycle workflows, and view-model tests.

## Phase 2 scope

Keep the in-memory service and extend the existing application. Deliver incrementally: shipment master-detail selection; create/edit/cancel workflows; search by shipment number and customer; status filtering, sorting and grouping; lifecycle transitions and exception states; form validation and Save/Cancel commands; unsaved-change detection; tabbed shipment workspaces and view-model lifecycle; shipment status history; collection/delivery addresses; and package/pallet details. Add focused view-model unit tests. The lifecycle is Booked → Collected → At Origin Depot → In Transit → At Destination Depot → Out for Delivery → Delivered, with Cancelled, Customs Hold, and Failed Delivery exceptions.

Phase 2 is complete. The application now provides master-detail selection, in-memory create/edit/cancel, shipment/customer search, status filtering, sorting and grouping, the required lifecycle and exception states, validation, Save/Cancel, unsaved-change detection, tabbed workspaces, status history, collection/delivery addresses, and package/pallet detail. View-model and domain lifecycle tests cover the key rules.

## Out of scope until requested

Implement only the phase currently requested. Do not build every module up front, introduce unnecessary abstractions, or represent FreightCore as Europa's actual product or architecture.
