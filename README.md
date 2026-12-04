# FreightCore

**FreightCore — Integrated Logistics & Finance Platform** is an independent educational reference application for exploring enterprise logistics workflows, WPF, and pragmatic .NET architecture. Its domain inspiration comes from publicly described logistics capabilities. It is not Europa Worldwide Group software and does not represent its proprietary architecture, interface, data, or source code.

## Current state

Phases 1 and 2 are implemented. Phase 2 adds in-memory shipment workspaces, editing and lifecycle workflows, filtering, validation, history, and address/package details. See [PROJECT_STATUS.md](PROJECT_STATUS.md) for verification and the next step.

## Planned technology

- C#, WPF, and .NET 10 LTS
- CommunityToolkit.Mvvm and Microsoft.Extensions.DependencyInjection
- In-memory repositories for Phases 1–2; SQL Server LocalDB and EF Core migrations from Phase 3
- Dapper for selected read/reporting queries where it adds value
- ASP.NET Core Web API and Serilog in later phases; xUnit tests are included from Phase 2

Use stable package releases compatible with the selected target framework. Package versions will be checked and pinned when each project is introduced, rather than guessed in advance.

## Planned modules

Road Freight, Finance, Warehouse, Customs, Cross-Border Operations, Air Freight, Sea Freight, Fleet Management, Customer Portal, Core Services, and Integration. These are product areas, not a promise that every area will be implemented as a separate project.

## Documentation

- [Requirements](REQUIREMENTS.md)
- [Architecture proposal](ARCHITECTURE.md)
- [Project status and roadmap](PROJECT_STATUS.md)
- [Interview notes](INTERVIEW_NOTES.md)

## Build and run

From the repository root, run:

```powershell
dotnet build FreightCore.sln
dotnet run --project FreightCore.Desktop/FreightCore.Desktop.csproj
dotnet test FreightCore.Tests/FreightCore.Tests.csproj
```

Shipment data is provided by the in-memory service through Phase 2. Database access begins in Phase 3.
