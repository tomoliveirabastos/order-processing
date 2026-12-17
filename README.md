# OrderProcessor

ASP.NET Core API for creating and retrieving orders. The project uses PostgreSQL through Entity Framework Core and can run locally or with Docker Compose. It also includes an optional Node-RED integration for evaluating orders.

## Technologies

- .NET 10 / ASP.NET Core
- Entity Framework Core
- PostgreSQL 16
- Node-RED
- Docker Compose
- xUnit

## Prerequisites

To run with Docker Compose:

- Docker
- Docker Compose

To run the API directly:

- .NET SDK 10.0.405 (selected through `global.json`)
- PostgreSQL

## Run with Docker Compose

From the project root, execute:

```bash
docker compose up --build
```

Docker Compose starts these services:

| Service | Address |
|---|---|
| API | http://localhost:5006 |
| PostgreSQL | localhost:5432, inside the Docker network |
| Node-RED | http://localhost:1880 |

On the first startup, the API automatically applies the Entity Framework Core migrations.

The `.env` file already contains development values:

```dotenv
POSTGRES_USER=orderprocessor
POSTGRES_PASSWORD=orderprocessor
NODERED_BASE_URL=http://nodered:1880
DOTNET_API_BASE_URL=http://orderprocessor:8080
```

To stop the containers:

```bash
docker compose down
```

To remove the persisted PostgreSQL and Node-RED data as well:

```bash
docker compose down -v
```

## Run the API Locally

1. Start PostgreSQL and create a database for the project.

2. Configure the connection string as an environment variable. This option is used by `dotnet run` and migrations:

```bash
export ConnectionStrings__OrderProcessor="Host=localhost;Port=5432;Database=orderprocessor;Username=orderprocessor;Password=orderprocessor"
```

In PowerShell:

```powershell
$env:ConnectionStrings__OrderProcessor="Host=localhost;Port=5432;Database=orderprocessor;Username=orderprocessor;Password=orderprocessor"
```

3. Restore dependencies and run the API:

```bash
dotnet restore
dotnet run
```

The API is available at http://localhost:5006 in the development environment, as configured in `Properties/launchSettings.json`.

Migrations are applied automatically during startup.

## Run Migrations Manually

Provide the same connection string used by the application:

```bash
export ConnectionStrings__OrderProcessor="Host=localhost;Port=5432;Database=orderprocessor;Username=orderprocessor;Password=orderprocessor"
dotnet ef database update
```

If the `dotnet ef` command is not installed:

```bash
dotnet tool install --global dotnet-ef
```

## API Endpoints

### Create an Order

```http
POST /api/orders
Content-Type: application/json
```

Example:

```json
{
  "customer": {
    "name": "Customer",
    "customerType": "Preferred"
  },
  "items": [
    {
      "productName": "product",
      "quantity": 2,
      "unitPrice": 5000.50
    }
  ]
}
```

It is also possible to reuse an existing customer using `customerId`:

```json
{
  "customerId": 1,
  "items": [
    {
      "productName": "product",
      "quantity": 1,
      "unitPrice": 100.00
    }
  ]
}
```

Accepted `customerType` values:

- `Regular`
- `Preferred`

### Retrieve an Order

```http
GET /api/orders/{id}
```

Example:

```bash
curl http://localhost:5006/api/orders/1
```

### Process an Order

```http
POST /api/orders/{id}/process
```

This calls Node-RED's `/evaluate-order` endpoint with the order ID and saves its decision (`Approved`, `Rejected`, or `RequiresApproval`) as the order status. The updated order is returned.

```bash
curl -X POST http://localhost:5006/api/orders/1/process
```

The main HTTP status codes are:

- `201 Created`: order created
- `200 OK`: order found
- `400 Bad Request`: invalid data
- `404 Not Found`: order does not exist
- `409 Conflict`: order is not pending and cannot be processed again
- `502 Bad Gateway`: Node-RED could not evaluate the order

## Node-RED

With Docker Compose, Node-RED is available at http://localhost:1880.

The included flow exposes:

```http
POST /evaluate-order
Content-Type: application/json
```

Example:

```bash
curl -X POST http://localhost:1880/evaluate-order \
  -H "Content-Type: application/json" \
  -d '{"orderId":1}'
```

The response contains a decision based on the order total:

- `Approved`: total up to 5000
- `RequiresApproval`: total above 5000
- `Rejected`: invalid order or integration error

## Tests

Run the unit tests with:

```bash
dotnet test
```

The tests are located in `OrderProcessor.Tests`.
# order-processing
# order-processing
# order-processing
