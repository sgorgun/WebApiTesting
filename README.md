# Book API Automated Tests (NUnit, .NET 8)

Automated API tests for the Lecture Books service at `https://lecture-books-api.azurewebsites.net`, built with .NET 8, NUnit, HttpClient, and ExtentReports.

## Features
- NUnit test suite covering CRUD operations on Books (happy paths + 400/404/409).
- HttpClientFactory with delegating handlers for Bearer auth and transient retry (429/503).
- Central configuration via `appsettings.json` (no secrets committed).
- ProblemDetails validation for negative cases.
- ExtentReports HTML report generation + console logging.
- Data cleanup: created books are tracked and deleted in TearDown.

## Structure
- `BookApiTests/Tests/BooksApiTests.cs` – end-to-end scenarios.
- `BookApiTests/TestHooks/TestBase.cs` – DI setup, HTTP client factory, reporting, cleanup.
- `BookApiTests/Clients/` – BookApiClient, AuthClient, handlers (auth/retry), interfaces.
- `BookApiTests/Models/` – Book DTOs, ProblemDetails.
- `appsettings.json` – base URL, token endpoint, retry/timeouts, logging levels (secrets to be supplied via environment).

## Prerequisites
- .NET 8 SDK
- Valid API credentials (client id/secret, scope, token URL). Provide via environment variables or local user secrets; do not commit secrets.

## Configuration
`appsettings.json` contains non-secret defaults (base URL, endpoints, retry/timeouts). Override sensitive values using environment variables, e.g.:
```
set ApiSettings__TokenUrl=...
set ApiSettings__ClientId=...
set ApiSettings__ClientSecret=...
set ApiSettings__Scope=...
```

## Running Tests
```
dotnet test
```

## Reports & Artifacts
- Extent HTML report: `BookApiTests/bin/Debug/net8.0/TestResults/ExtentReport.html` (generated after a test run).
- Console logs include status codes and truncated response bodies for failures.

## Scenarios Covered
- Create book: 201, body matches input, duplicate rejection (409/400).
- Get all books: list returned, fields `title/author/publishedDate` present.
- Get by id: 200 for existing, 404 for non-existent, 400 for invalid ID.
- Update: valid update persists, 404/400 negatives.
- Delete: 204 removes resource, 404/400 negatives.

## Notes
- Retries apply only to transient 429/503 responses with exponential backoff.
- Cleanup runs after each test to remove created books.

