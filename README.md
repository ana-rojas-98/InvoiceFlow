# InvoiceFlow — Invoice Management REST API (.NET 8)

InvoiceFlow is a REST API for managing invoices (create, list, update, delete) with filtering + pagination, SQLite persistence, Swagger docs, and integration tests.

## Features

- CRUD for invoices (`POST`, `GET`, `PATCH`, `DELETE`)
- Filtering & pagination (`status`, search query, date range, `page`, `pageSize`)
- SQLite + Entity Framework Core (migrations)
- Swagger/OpenAPI documentation
- Integration tests (xUnit + WebApplicationFactory + SQLite in-memory)

## Tech Stack

- **.NET 8** (ASP.NET Core)
- **Controllers** (`ApiController`)
- **EF Core 8** + SQLite
- **Swagger** (Swashbuckle)
- **xUnit** integration tests

---

## Getting Started

### Prerequisites

- .NET SDK 8.x

Check:

```bash
dotnet --version
```

### Run the API locally

From the repo root:

```bash
dotnet run --project InvoiceFlow.Api/InvoiceFlow.Api.csproj
```

Open Swagger:

- `http://localhost:5073/swagger`

> The port may change. Check the terminal output: `Now listening on: http://localhost:XXXX`.

### Database & migrations

This project uses SQLite. Migrations run automatically at startup (except during tests).

Apply migrations manually (optional):

```bash
dotnet tool update --global dotnet-ef --version 8.0.14
dotnet ef database update --project InvoiceFlow.Api/InvoiceFlow.Api.csproj
```

---

## API Endpoints

Base URL:

- `/api/invoices`

### Health

- `GET /api/invoices/health`

### Create invoice

- `POST /api/invoices`

Example body:

```json
{
  "invoiceNumber": "INV-2026-0001",
  "clientName": "ACME Corp",
  "issueDate": "2026-01-13",
  "dueDate": "2026-02-12",
  "currency": "USD",
  "subtotal": 1000.00,
  "tax": 190.00,
  "status": "draft",
  "notes": "Demo invoice"
}
```

### List invoices (filters + pagination)

- `GET /api/invoices?status=draft&q=acme&from=2026-01-01&to=2026-12-31&page=1&pageSize=20`

### Get by id

- `GET /api/invoices/{id}`

### Update (partial)

- `PATCH /api/invoices/{id}`

Example patch:

```json
{
  "status": "sent",
  "tax": 200.00
}
```

### Delete

- `DELETE /api/invoices/{id}`

---

## Tests

Integration tests run the API in-memory using `WebApplicationFactory` and a SQLite in-memory database.

Run all tests:

```bash
dotnet test
```

Run only the test project:

```bash
dotnet test InvoiceFlow.Tests/InvoiceFlow.Tests.csproj
```

---

## Project Structure

```text
InvoiceFlow/
  InvoiceFlow.Api/
    Controllers/
    Data/
    Models/
    Contracts/
    Program.cs
  InvoiceFlow.Tests/
    ApiFactory.cs
    InvoicesApiTests.cs
  InvoiceFlow.sln
```

---


