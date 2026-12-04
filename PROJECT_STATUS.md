# Project status

## Current status

**Stage:** Phases 1 and 2 are complete and verified; ready for Phase 3.

The Phase 1 WPF foundation and Phase 2 shipment workflows are implemented. FreightCore includes a dashboard, navigation, road-freight workspaces, placeholder pages, a shipment domain model, an application service interface, an in-memory implementation, dependency injection, and manual plus CommunityToolkit MVVM examples. No database schema or migrations have been created.

## Environment inspection

| Component | Finding |
| --- | --- |
| .NET SDK | 10.0.401 installed |
| .NET runtimes | .NET 10.0.12 (`Microsoft.NETCore.App`, `Microsoft.AspNetCore.App`, and `Microsoft.WindowsDesktop.App`) installed; .NET 8.0.31 runtimes also present |
| Git | 2.55.0.windows.5 installed; repository initialized for this project |
| SQL Server LocalDB | `SqlLocalDB.exe` and `sqlcmd.exe` found; `sqllocaldb info` lists `MSSQLLocalDB` |
| LocalDB instance details | Reading the instance registry configuration failed with an access error. Confirm the instance can start/connect during Phase 3. |
| Visual Studio/MSBuild | `devenv` and `msbuild` were not found on PATH. The installed .NET SDK includes MSBuild, but a full Visual Studio installation was not confirmed. |
| Existing code or repository guidance | The repository was initialized for the FreightCore learning project. |

## Phase 1 delivered

- `FreightCore.sln` with Desktop, Domain, Application, and Infrastructure projects.
- Professional navy/neutral WPF shell, left navigation, dashboard, shipment board, and future-module placeholders.
- Eight fictional shipments with number, customer, origin, destination, weight, pallet count, status, and booking date.
- `ObservableCollection<Shipment>`, selected-row binding, toolkit-generated observable properties and commands.
- Dashboard MVVM lab showing manual `INotifyPropertyChanged`/`ICommand` beside CommunityToolkit.Mvvm.
- Startup composition root registers `IShipmentService` to `InMemoryShipmentService` and resolves `MainWindow` through DI.
- No database access introduced.

## Phase 1 verification

- `dotnet build FreightCore.sln` — succeeded with 0 warnings and 0 errors after NuGet restore.
- Launched the WPF application and captured a rendered main-window snapshot. Further UI interaction was stopped by the learner with Escape, so additional navigation-state checks were not performed.
- Phase 1 did not yet include automated tests; Phase 2 added the test project.
- Package references: CommunityToolkit.Mvvm 8.4.2 and Microsoft.Extensions.DependencyInjection 10.0.0.

## Phase 2 delivered

- Master-detail selection with collection/delivery addresses, package profile, and shipment status history.
- Create, edit, cancel-booking, and discard-draft commands using the existing in-memory service. Duplicate shipment numbers are rejected.
- Search by shipment number/customer; status filter; sortable and groupable `ICollectionView`.
- Domain-enforced shipment lifecycle and exception transitions with reason notes and history snapshots.
- Form validation through `INotifyDataErrorInfo`, Save/Cancel, dirty-state tracking, and dirty-tab close prevention.
- Tabbed board/editor workspaces and template selection; WPF status control, resource dictionaries, converter, attached properties, and routed-event examples.
- Build: `dotnet build FreightCore.sln --no-restore --verbosity minimal -m:1` succeeded with 0 warnings and 0 errors.
- Tests: `dotnet test FreightCore.Tests/FreightCore.Tests.csproj --no-build --no-restore` passed 16/16. VSTest needed local loopback access outside the restricted sandbox.
- No database access was added. LocalDB remains Phase 3.

`dotnet --info` reported SDK/runtime details but exited with a Windows Service Control Manager access error while probing workload installation state. Direct SDK/runtime enumeration succeeded, and the WPF solution was subsequently built successfully.

## Roadmap

| Phase | Scope | Planned learning focus |
| --- | --- | --- |
| 1 | WPF foundation | SDK-style WPF project, shell, navigation, resources, DI, initial MVVM concepts |
| 2 | Road freight CRUD and validation | View models, commands, data binding, validation, in-memory application boundary |
| 3 | LocalDB integration | EF Core model/configuration, migrations, repository implementation, selected Dapper reads |
| 4 | Advanced WPF and performance | Async UI, cancellation, responsiveness, large data views, diagnostics |
| 5 | Finance and accounting | Invoice/payment workflows, allocation, credit control, decimal and audit considerations |
| 6 | Warehouse management | Receiving, stock movement, picking, dispatch, transaction boundaries |
| 7 | Customs and integrations | Declarations, external adapters, retries, EDI message processing |
| 8 | ASP.NET Core API and architecture evolution | HTTP contracts, API composition, reuse of application logic, migration trade-offs |
| 9 | Remaining logistics modules | Cross-border, air/sea, fleet, customer portal, and integration coverage as time allows |
| 10 | Testing, profiling, interview preparation | Test strategy, performance evidence, design discussion, interview walkthrough |

## Decisions recorded

- FreightCore is an independent educational reference implementation, not Europa's software.
- Start as a modular monolith and create projects incrementally.
- Keep domain and application logic independent from WPF and persistence.
- Use in-memory data through Phase 2; introduce LocalDB/EF Core in Phase 3.
- Use fictional operational and financial data.
- Choose and pin compatible stable package versions when each phase adds dependencies.
- Desktop view models use CommunityToolkit.Mvvm; a side-by-side manual example remains for learning.
- Keep the sample service synchronous and in-memory until later phases introduce async requirements and persistence.

## Known issues and next steps

- The LocalDB instance is discoverable by name, but its registry configuration could not be read in this environment; validate connectivity later.
- A full Visual Studio installation was not confirmed. The command-line .NET SDK is present.
- Visual interaction coverage for the new editor and tab workflows has not been captured; the WPF solution builds and the view-model/domain tests pass.
- Navigation pages outside Dashboard and Road Freight are placeholders.
- Next: Phase 3 introduces LocalDB and EF Core persistence after verifying LocalDB connectivity.

## Git

Git was initialized during project preparation. Phase 1 checkpoint: `1c9b904`. The Phase 2 checkpoint is recorded in Git after successful build and test verification.
