# NTUA UOC modernization

This solution is the .NET 8 replacement for the legacy UOC ASP.NET Web Forms portal. It follows the modernization pattern used by the NTUA Remote Disconnect/Reconnect and AMI applications:

- ASP.NET Core Razor Pages on .NET 8
- the compact topbar, horizontal dropdown navigation, Bootstrap page cards, and operational table patterns used by NTUA.RemoteCD
- Windows authentication with a default authenticated-user policy
- domain, application, infrastructure, and web project boundaries
- parameterized Dapper access to the existing UOC SQL Server database
- configuration supplied outside source control
- incremental workflow migration backed by a parity checklist

## Database migrations

Run migrations against the configured database before deploying the application version that uses them.

- `database/001_logbook_enhancements.sql` adds utility classification and repair-notification columns directly to `dbo.Logbook`. The script is idempotent and preserves existing rows.

The legacy projects remain in the repository as requirements and data-contract references. They are not linked into the modern solution.

## Current vertical slices

- authenticated operations dashboard
- searchable and paginated employee phone book
- searchable and paginated momentary-outage list

These slices are read-only until production authorization roles and write-workflow acceptance criteria are confirmed.

## Configure locally

Never copy a legacy password into a tracked file. Configure the existing UOC database through user secrets or an environment variable:

```powershell
dotnet user-secrets --project src/NTUA.UOC.Web set "ConnectionStrings:UocDatabase" "<connection string>"
dotnet user-secrets --project src/NTUA.UOC.Web set "ConnectionStrings:MomentaryOutageDatabase" "<connection string>"
```

For IIS or a service account, use the environment variable `ConnectionStrings__UocDatabase` or an approved secret provider.

## Build and run

```powershell
dotnet build UOC.Modern.sln
dotnet test UOC.Modern.sln
dotnet run --project src/NTUA.UOC.Web
```

The application intentionally shows a configuration message when no database connection is supplied; it does not fall back to an embedded credential.

## Local authentication

Production pages require Windows authentication. Local Development runs permit anonymous page access so the application can be previewed when a browser or IIS Express does not complete the Windows-authentication handshake. The bypass is enabled only by `appsettings.Development.json` and cannot apply when the environment is Production.
