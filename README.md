# WebApiFramework (DI-322 Project 1)  
  
A reusable ASP.NET Core Web API framework, packaged as the NuGet package `DI322.WebApiFramework` 1.0.0, plus a demo API that uses it.

## Requirements
- .NET SDK 10.0.404 (pinned in `global.json`). Works on Windows, macOS and Linux.
- No database server. The demo uses SQLite (a single file).

## Run the demo on a clean machine
    git clone https://github.com/muhammad-waleed-dar/WebApiFramework.git
    cd WebApiFramework
    dotnet pack src/WebApiFramework -c Release -o nupkgs
    dotnet build
    dotnet run --project src/DemoApi --urls http://localhost:5200

The `dotnet pack` step comes first, because `nupkgs/` is not committed and the DemoApi installs the framework from that local package feed (see `nuget.config`).

## Database setup
Nothing to do. On first start the app creates `demo.db` (SQLite) and fills it with sample authors and books. To reset, stop the app and delete `demo.db`. The connection string is in `src/DemoApi/appsettings.json`.

## Try it
- API key (header `X-Api-Key`): `demo-key-123`
- Swagger UI: http://localhost:5200/swagger
- Health check (no key needed): http://localhost:5200/health

On Windows PowerShell use `curl.exe` instead of `curl`.

    curl -i http://localhost:5200/api/authors
    curl -i -H "X-Api-Key: demo-key-123" "http://localhost:5200/api/authors?page=1&pageSize=2&sort=name:desc"
    curl -i -H "X-Api-Key: demo-key-123" http://localhost:5200/api/authors/9999

Expected: 401 without a key, a paged list with a key, and 404 for a missing id. Every response uses the same shape: `{ success, data, correlationId }` for success, `{ success: false, error: { message, fields }, correlationId }` for errors. The default rate limit is 10 requests per 60 seconds per client (429 after that, with `Retry-After`).

## Use the framework in your own API
    dotnet add <YourApi> package DI322.WebApiFramework --version 1.0.0 --source ./nupkgs

In `Program.cs`:

    builder.AddFramework();
    var app = builder.Build();
    app.UseFramework();
    app.MapControllers();

Settings go in the `Framework` section of `appsettings.json` (all are optional, these are the defaults):

    "Framework": {
      "Auth": { "Enabled": true, "HeaderName": "X-Api-Key", "ApiKeys": [ "demo-key-123" ] },
      "RateLimit": { "Enabled": true, "PermitLimit": 10, "WindowSeconds": 60 },
      "Paging": { "DefaultPageSize": 10, "MaxPageSize": 100 }
    }

## Modules
| Module | What it does | Where |
|---|---|---|
| M1 Setup | `AddFramework()` / `UseFramework()`, options binding | `Extensions/FrameworkExtensions.cs` |
| M2 Envelope | Wraps every success result. `[SkipEnvelope]` turns it off for one endpoint | `Filters/EnvelopeFilter.cs` |
| M3 Errors | Correlation id, one error shape, no stack traces to the client | `Middleware/` |
| M4 Validation | 400 with field names and reasons before the action runs | `Filters/ValidationFilter.cs` |
| M5 Query | Paging, filter and sort on allowed fields | `Query/` |
| M6 Auth | API key check | `Auth/` |
| M7 Rate limiting | Per-client limit, 429 with `Retry-After` | `RateLimiting/` |
| M8 Logging and health | One log line per request, `/health` | `Middleware/RequestLoggingMiddleware.cs` |
| M9 Swagger | Swagger shows the envelope and error types | `Swagger/` |
| M10 Package | `dotnet pack` builds `DI322.WebApiFramework.1.0.0.nupkg` | `WebApiFramework.csproj` |

Request pipeline order: CorrelationId, RequestLogging, ErrorHandling, Swagger, RateLimiting, Auth, endpoints.

## Project layout
- `src/WebApiFramework` the framework (the NuGet package)
- `src/DemoApi` demo API (Authors and Books) that uses the package
- `src/PlainApi` the same Authors API written by hand, for the plain vs framework comparison
- `benchmark/Bench` small load-test tool for the overhead measurement

## If you change the framework code
The DemoApi uses the packed copy, not the source. After editing `src/WebApiFramework`, delete the cached package (`~/.nuget/packages/di322.webapiframework`, or `%USERPROFILE%\.nuget\packages\di322.webapiframework` on Windows), run `dotnet pack src/WebApiFramework -c Release -o nupkgs` again, then rebuild. 
