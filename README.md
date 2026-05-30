# Trans Data Reader 🚀

A high-performance C# / .NET 10 pipeline designed to test large-scale synthetic transaction data generation, storage, and asynchronous batch ingestion.

The repository includes a random data generator, a high-throughput CSV parser & HTTP ingester, and a robust ASP.NET Core Web API backed by a PostgreSQL database.

---

## 🏛️ Project Architecture

The system consists of three main components working together to model real-world transaction ingestion workloads:

```mermaid
graph TD
    subgraph Core System
        A[transactioncreator] -- Generates large_transactions.csv --> B((CSV File))
        C[transingest] -- Reads chunked batches --> B
        C -- HTTP POST /api/transactions/batch --> D[transaction-api]
        D -- Persists using EF Core --> E[(PostgreSQL Database)]
    end
```

### 📦 Components

1. **`transactioncreator` (Console App)**
   - Generates massive datasets of synthetic transactions in pipe-delimited (`|`) format.
   - Loads real-world Merchant IDs (MIDs) from a seed file (`mids.csv`) and applies realistic distributions (e.g., MCC code groups, credit/debit ranges, currencies, and a 10% chance of reversals).
   - Generates **1,000,000 records** by default (scalable to 10,000,000+) using highly optimized buffered file streams.

2. **`transingest` (Console App)**
   - Reads the generated `large_transactions.csv` using highly optimized `CsvHelper` stream parsing.
   - Groups records into batches of **10,000 records** to minimize HTTP overhead.
   - Asynchronously streams batch payloads to the REST API using `HttpClient` and `PostAsJsonAsync`.
   - Logs real-time metrics including total processed records, active execution time, and throughput (rows per second).

3. **`transaction-api` (ASP.NET Web API)**
   - Exposes REST endpoints to query and store transaction data.
   - Uses **Entity Framework Core** with **Npgsql (PostgreSQL)** for persistence.
   - Automatically runs pending database migrations on startup.
   - Exposes OpenAPI / Swagger specification documentation.

---

## ⚙️ Prerequisites

To run this project locally, ensure you have:

- **[.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)** installed (Verify with `dotnet --version`).
- **[Docker Desktop](https://www.docker.com/products/docker-desktop/)** or a local PostgreSQL instance running.

---

## 🚀 Quick Start Guide

We have consolidated the repository into a single .NET Solution (`trans-data-reader.sln`) in the root. You can build all projects simultaneously:

```bash
dotnet build
```

### 1. Start the Database and Web API

The easiest way to run the Web API and its database is using **Docker Compose**, which runs PostgreSQL and the Web API in containerized environments.

```bash
# Navigate to the API folder and launch containers
cd transaction-api
docker compose up -d --build
```

- This will spin up a PostgreSQL instance on port `5432` and start the Web API container at `http://localhost:8080`.
- The API will automatically create the database and apply Entity Framework migrations on start.
- If you prefer running the Web API locally outside Docker, ensure you have a PostgreSQL database running on port `5432` with username/password `postgres/postgres` (or override `ConnectionStrings__DefaultConnection` in `appsettings.json`) and run:
  ```bash
  cd transaction-api
  dotnet run
  ```

---

### 2. Generate Synthetic Transaction Data

Use the `transactioncreator` to generate a CSV dataset of synthetic transactions.

```bash
# Navigate to the creator directory
cd transactioncreator

# Run the data generator
dotnet run
```

- By default, this will read `mids.csv` in its directory and generate **1,000,000 transaction records** to `large_transactions.csv` in the same directory.
- Generating 1M records typically takes **less than 2 seconds**.
- To scale this up, open [Program.cs](file:///Users/seanrafferty/Documents/development/repos/trans-data-reader/transactioncreator/Program.cs) and change `RecordCount` configuration to `10_000_000`.

---

### 3. Ingest Data into the Database

Before running the ingest process, copy the generated CSV from the generator folder into the ingester's working directory:

```bash
# Make sure you are in the repository root directory
cp transactioncreator/large_transactions.csv transingest/
```

Now, execute the `transingest` console application to stream the data:

```bash
# Navigate to the ingester directory
cd transingest

# Run the ingester
dotnet run
```

- The ingester will read the CSV and stream batches of **10,000 rows** to `http://localhost:8080/api/transactions/batch`.
- You will see real-time updates of the ingestion progress and a final throughput calculation (rows/sec).

---

## 🔍 API Endpoints

The API is running at `http://localhost:8080`. Below are the main endpoints:

| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/api/transactions` | Retrieves the first 100 transactions in the database. |
| `GET` | `/api/transactions/{id}` | Retrieves a specific transaction by its unique `Guid`. |
| `GET` | `/api/transactions/count` | Retrieves the total count of transactions currently in the database. |
| `POST` | `/api/transactions/batch` | Accepts a JSON array of transactions and stores them. |
| `GET` | `/openapi/v1.json` | Retrieves the OpenAPI v1 specification (under development mode). |

### Example Verification Commands

To check the count of successfully ingested transactions:
```bash
curl http://localhost:8080/api/transactions/count
```

To fetch a small batch of transaction details:
```bash
curl http://localhost:8080/api/transactions
```

---

## 🔧 Recent Improvements & Fixes

- **Root Solution File Created**: Added a global solution file `trans-data-reader.sln` to the root directory. You can now build, restore, or open the entire project structure easily using IDEs or a single `dotnet build` terminal command.
- **Fixed MID Writing Bug**: Resolved an issue in `transactioncreator/Program.cs` where the merchant ID column was populated by an empty, uninitialized `Span<char>` (`midSpan`) rather than the randomly chosen merchant ID string (`mid`) fetched from `mids.csv`.
- **Dockerfile Upgraded to .NET 10.0**: Corrected the base images in `transaction-api/Dockerfile` from `dotnet/aspnet:9.0` and `dotnet/sdk:9.0` to version `10.0` to match the target framework (`net10.0`) of the `.csproj` configuration. This avoids image compilation failures during containerization.

