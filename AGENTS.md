# RepyPharma Codex Instructions

## Project Overview
- RepyPharma is an ASP.NET Core Blazor Server app targeting `.NET 8`.
- UI uses Razor components under `Components/` and Microsoft Fluent UI components.
- The domain covers stock, invoices, authentication, daily/monthly consumption and independent monthly price imports. Legacy replenishment was removed; analytical services remain contracts without business implementation.
- Read `docs/importacao-mensal-conjunta.md` for current independent consumption/financial rules; the filename reflects an older workflow.
- Services are registered in `Program.cs`; keep dependency registration there when adding new app services.

## Repository Layout
- `Components/`: Blazor app shell, layouts, pages, and component-specific CSS.
- `Components/Pages/Replacement/`: stock consultation and import page; its previous route remains as an alias.
- `Models/`: domain models and report DTOs.
- `Services/Interfaces/`: service contracts.
- `Services/Implementations/`: application service implementations.
- `Services/Abstractions/`: shared support services and UI/application helpers.
- `wwwroot/`: static assets.
- `storage/`: local runtime/storage data; avoid committing generated or user-uploaded data unless explicitly requested.

## Commands
Run commands from the Git root:

```bash
cd /mnt/A41E89C91E899548/Projects/RepyPharma/RepyPharma
dotnet restore
dotnet build
dotnet run
```

Tests are in `tests/RepyPharma.Consumption.Tests`; run `dotnet test` from this root. PostgreSQL integration requires `CONSUMPTION_TEST_CONNECTION` pointing to a test instance; fixtures create and remove randomly named databases.

## Coding Guidelines
- Preserve nullable reference type safety and implicit using conventions from `RepyPharma.csproj`.
- Prefer dependency injection through interfaces in `Services/Interfaces/` for business workflows.
- Keep UI state and rendering behavior in Razor components; keep stock and invoice rules in services.
- Use component-scoped `.razor.css` files for page or component styling when possible.
- Match existing Fluent UI patterns before introducing custom controls.
- Keep changes narrowly scoped and avoid unrelated formatting churn.

## Git and Local Changes
- The working tree may contain user changes. Do not revert or overwrite them unless explicitly asked.
- Before editing, check `git status --short`.
- Do not commit build outputs from `bin/` or `obj/`.

## Notes for Codex
- Treat the root Git project as `RepyPharma/RepyPharma`, not the outer solution folder.
- If a change touches UI behavior, run `dotnet build` at minimum.
- If a change affects PDF parsing, storage, or stock calculations, add focused tests when a test project exists or document the manual verification performed.
