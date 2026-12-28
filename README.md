# WebApiFramework 
 
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![Package](https://img.shields.io/badge/NuGet-DI322.WebApiFramework_1.0.0-004880)
![Tested on](https://img.shields.io/badge/tested-macOS_%7C_Windows_11-blue)

**A reusable ASP.NET Core Web API framework, shipped as a NuGet package.** Two lines of setup give every endpoint the same response shape, the same error shape, correlation ids, validation, logging, paging, API key auth, rate limiting, Swagger and a health check.

DI-322 Web Technologies, PUCIT. Project 1. 

```csharp
builder.AddFramework();
var app = builder.Build();
app.UseFramework();
app.MapControllers();
```

## Contents
[Quick start](#quick-start) · [What you get](#what-you-get) · [Example responses](#example-responses) · [Pipeline](#how-a-request-flows) · [Settings](#settings) · [Use it in your API](#use-it-in-your-own-api) · [Design decisions](#design-decisions) · [Overhead](#overhead) · [Limits](#known-limits) · [Layout](#project-layout) · [Documents](#documents) · [Troubleshooting](#troubleshooting) · [Authors](#authors)

## Quick start

Needs the .NET SDK 10.0.404 (pinned in `global.json`). Works on Windows, macOS and Linux. No database server: the demo uses SQLite.

```bash
git clone https://github.com/muhammad-waleed-dar/WebApiFramework.git
cd WebApiFramework
dotnet pack src/WebApiFramework -c Release -o nupkgs
dotnet build
dotnet run --project src/DemoApi --urls http://localhost:5200
```

Run `dotnet pack` first. The `nupkgs/` folder is not committed, and the demo installs the framework from that local package feed (see `nuget.config`).

**Database:** nothing to set up. On first start the app creates `demo.db` and fills it with sample authors and books. To reset, stop the app, delete `demo.db` and start again.

**Try it** (API key header `X-Api-Key: demo-key-123`)

- Swagger UI: http://localhost:5200/swagger
- Health check, no key needed: http://localhost:5200/health
- Endpoints: `/api/authors` and `/api/books` (list, get by id, create, update, delete)

On Windows PowerShell use `curl.exe` instead of `curl`.

```bash
curl -i http://localhost:5200/api/authors
curl -i -H "X-Api-Key: demo-key-123" "http://localhost:5200/api/authors?page=1&pageSize=2&sort=name:desc"
curl -i -H "X-Api-Key: demo-key-123" http://localhost:5200/api/authors/9999
```

## What you get

| Module | What it does | Where |
|---|---|---|
| M1 Setup | `AddFramework()` and `UseFramework()`, settings from `appsettings.json` | `Extensions/FrameworkExtensions.cs` |
| M2 Envelope | Wraps every success result. `[SkipEnvelope]` turns it off for one endpoint | `Filters/EnvelopeFilter.cs` |
| M3 Errors | Correlation id, one error shape, no stack traces to the client | `Middleware/` |
| M4 Validation | 400 with field names and reasons, before the action runs | `Filters/ValidationFilter.cs` |
| M5 Query | Paging, filter and sort on allowed fields | `Query/` |
| M6 Auth | API key check | `Auth/` |
| M7 Rate limiting | Per-client limit, 429 with `Retry-After` | `RateLimiting/` |
| M8 Logging and health | One log line per request, `/health` | `Middleware/RequestLoggingMiddleware.cs` |
| M9 Swagger | Docs that show the envelope and the error types | `Swagger/` |
| M10 Package | `dotnet pack` builds `DI322.WebApiFramework.1.0.0.nupkg` | `WebApiFramework.csproj` |

## Example responses

All of these were captured from the running demo.

**Success, a paged list**
```json 
{
  "success": true,
  "data": {
    "items": [ { "id": 4, "name": "Mark Twain" }, { "id": 2, "name": "Jane Austen" } ],
    "page": 1, "pageSize": 2, "totalCount": 4, "totalPages": 2
  },
  "correlationId": "ace89244c26f4b13989e6837d2f7fdb5"
}
```

**Error, validation (400)**
```json
{
  "success": false,
  "error": {
    "message": "Validation failed",
    "fields": [ { "field": "name", "message": "The Name field is required." } ]
  },
  "correlationId": "9f09232b9b8f4473a4ead1dca75f1c95"
}
```

Every error has this same shape:

| Status | When | Message |
|---|---|---|
| 400 | Invalid input | Validation failed, plus the field list |
| 401 | Missing or wrong API key | Missing or invalid API key. |
| 404 | Missing resource or unknown route | The exception message, or Resource not found. |
| 405 | Wrong HTTP method | Method not allowed. |
| 429 | Over the rate limit | Too many requests. Please try again later. (with `Retry-After`, `X-RateLimit-Limit`, `X-RateLimit-Remaining`) |
| 500 | Any other exception | An unexpected error occurred. |

Every response carries an `X-Correlation-Id` header, and the same id appears in the log line for that request.

## How a request flows

```mermaid
flowchart LR
    A[CorrelationId] --> B[RequestLogging]
    B --> C[ErrorHandling]
    C --> D[Swagger]
    D --> E[RateLimiting]
    E --> F[Auth]
    F --> G[Controllers]
    G --> H[Validation filter]
    H --> I[Action]
    I --> J[Envelope filter]
```

- **CorrelationId** is first, so logs and errors can use the id.
- **RequestLogging** sits outside **ErrorHandling**, so the log shows the final status the client gets (a 500 is logged as a 500).
- **Swagger** and **RateLimiting** come before **Auth**, so the docs need no key and floods of unauthenticated calls are limited too.
- **Validation** runs before the action. The **Envelope** wraps the result after it.

## Settings

Settings go in the `Framework` section of `appsettings.json`. All are optional. These are the defaults:

```json
"Framework": {
  "Auth": { "Enabled": true, "HeaderName": "X-Api-Key", "ApiKeys": [ "demo-key-123" ] },
  "RateLimit": { "Enabled": true, "PermitLimit": 10, "WindowSeconds": 60 },
  "Paging": { "DefaultPageSize": 10, "MaxPageSize": 100 }
}
```

You can also override them in code, and the code wins over the file:

```csharp
builder.AddFramework(o => o.Paging.MaxPageSize = 50);
```

To skip the envelope on one endpoint, put `[SkipEnvelope]` on the action or controller.

## Use it in your own API

```bash
dotnet add <YourApi> package DI322.WebApiFramework --version 1.0.0 --source ./nupkgs
```

Controllers return plain objects. The framework does the rest.

```csharp
[HttpGet]
public async Task<IActionResult> GetAll()
{
    var p = QueryParams.FromRequest(Request);
    return Ok(await _db.Authors.ToPagedResultAsync(p, _options, "id", "name"));
}

[HttpGet("{id}")]
public async Task<IActionResult> Get(int id) =>
    Ok(await _db.Authors.FindAsync(id) ?? throw new KeyNotFoundException($"Author {id} not found"));
```

Throwing `KeyNotFoundException` gives a 404 in the standard shape. The names after `_options` are the only fields clients may filter and sort on.

## Design decisions

- **One place writes errors.** `ErrorWriter` is the only code that builds error JSON, so 400, 401, 404, 429 and 500 can never drift apart.
- **The envelope is a filter, not middleware.** A filter sees the result object before it becomes JSON, so it can wrap it and skip endpoints that opt out.
- **Validation is a filter that runs before the action.** Bad data never reaches your code. ASP.NET's own automatic 400 is switched off so only our shape is used.
- **Query fields are an allow-list.** Clients can only filter and sort on the fields you name.
- **A local NuGet feed.** The demo installs the framework as a real package, so it is tested the way a user would use it.

## Overhead

Same list endpoint, with and without the framework, 5000 requests per run, 8 parallel clients, Release build, localhost, Apple M1 (8 GB). Median of 6 runs:

| | PlainApi (hand written) | DemoApi (framework) | Difference |
|---|---|---|---|
| Median response time | 0.94 ms | 1.10 ms | +0.16 ms |
| Mean response time | 1.07 ms | 1.31 ms | +0.24 ms |
| p95 response time | 1.79 ms | 2.30 ms | +0.5 ms |
| Requests per second | 7,589 | 6,140 | about 19% lower |

The framework costs about 0.2 ms per request. The plain version needs 184 lines of cross-cutting code (errors, envelope, logging, rate limit, key check, paging). With the framework that is 0 lines in the app. One machine, localhost and noisy runs: see the specification for the limits of this test.

## Known limits

- Only `KeyNotFoundException` maps to a status (404). Every other exception is a 500.
- Rate limits are kept in memory, per running instance.
- API keys live in `appsettings.json`. There is no secret store.
- Minimal API endpoints are not wrapped in the envelope. Controllers only.
- The build shows a warning (NU1903) about a known vulnerability in the SQLite package. It is in the demo database, not in the framework.

## Project layout

- `src/WebApiFramework`: the framework (the NuGet package)
- `src/DemoApi`: demo API (Authors and Books) that uses the package
- `src/PlainApi`: the same Authors API written by hand, for the plain vs framework comparison
- `benchmark/Bench`: small load-test tool for the overhead measurement
- `docs`: specification, module rows, diagrams and contribution statement

## Documents

All in [`docs`](docs):

- [Specification (group)](docs/Specification_Group_DI322_Project1.pdf)
- [Module rows M1 to M4 and M8, with the pipeline diagram (Member A)](docs/ModuleRows_M1-M4-M8_and_Pipeline_MemberA_Waleed.pdf)
- [Module rows M5 to M10, with the architecture diagram (Member B)](docs/ModuleRows_M5-M10_and_Architecture_MemberB_Faizan.docx)
- [Contribution statement](docs/Contribution_Statement_Both.pdf)

## Troubleshooting

| Problem | Fix |
|---|---|
| `NU1301: The local source ... nupkgs doesn't exist` on build | Run `dotnet pack src/WebApiFramework -c Release -o nupkgs` first. |
| You changed the framework code but the DemoApi behaves the same | The demo uses the packed copy. Delete the cached package (`~/.nuget/packages/di322.webapiframework`, or `%USERPROFILE%\.nuget\packages\di322.webapiframework` on Windows), run `dotnet pack` again, then rebuild. |
| `429 Too many requests` | Wait 60 seconds, or raise `Framework:RateLimit:PermitLimit`. |
| Port 5200 is in use | Use another port: `--urls http://localhost:5300`. |
| Odd data in the demo | Stop the app, delete `demo.db`, start again. |

## Authors

- **Muhammad Waleed Dar** (Member A): M1, M2, M3, M4, M8, PlainApi, benchmark, integration
- **Khawaja Faizan Ijaz** (Member B): M5, M6, M7, M9, M10, DemoApi
