# Document Processing System

Asynchronous document-processing control plane built with **.NET 8 + ASP.NET Core + EF Core (SQLite)**. Exposes a REST API that starts, stops, pauses, resumes, and reports on long-running text-analysis jobs running concurrently in-process.

> **Context:** this repository is my submission to the technical challenge described in `Software_Engineer_Take-Home_Challenge.pdf`. See `AI_USAGE.md` for the complete, transparent record of how AI tooling was used during development.

---

## Table of contents

1. [Approach and design decisions](#approach-and-design-decisions)
2. [Architecture](#architecture)
3. [Quick start](#quick-start)
4. [Running with Docker](#running-with-docker)
5. [Running the tests](#running-the-tests)
6. [Generating sample documents](#generating-sample-documents)
7. [API reference](#api-reference)
8. [Key findings and technical considerations](#key-findings-and-technical-considerations)
9. [Repository layout](#repository-layout)

---

## Approach and design decisions

- **Clean layering (Domain → Application → Infrastructure → Api).** The `Process` aggregate and state machine live in the innermost Domain layer and have zero external dependencies. Application defines the abstractions (`IProcessRepository`, `IFileLoader`, `IDocumentAnalyzer`, `IProcessManager`). Infrastructure implements them with EF Core and the local filesystem. Api wires everything up. This lets me test the business rules without a database and swap the persistence or file source without touching the core.
- **Explicit state machine.** The six lifecycle states (`PENDING`, `RUNNING`, `PAUSED`, `COMPLETED`, `FAILED`, `STOPPED`) and their legal transitions are encoded in a pure static class (`ProcessStateMachine`). All mutations of `Process.Status` go through entity methods that call `ProcessStateMachine.EnsureTransition` — so "can a COMPLETED process be restarted?" is answered in exactly one place, not scattered across services.
- **Real async, not simulated.** Workers are genuine background `Task`s spawned by the `ProcessManager`. CPU-bound batch analysis is offloaded to `Task.Run` so the thread pool stays responsive when multiple processes run in parallel. Stop uses `CancellationToken`; pause uses a `ManualResetEventSlim` checked between batches.
- **Concurrent-safe in-memory registry + durable state in SQLite.** Active worker handles live in a `ConcurrentDictionary<Guid, ProcessHandle>` owned by the singleton `ProcessManager`. Process status, progress, and aggregated results are persisted to SQLite on every transition / batch — so the system survives process restarts and a listing/query always reflects reality, not just "what's in memory right now".
- **Repository pattern over raw DbContext.** Keeps Application free of EF Core types and makes it trivial to run unit tests with a fake in-memory repository.
- **Auto-generated OpenAPI docs.** Swashbuckle exposes Swagger UI at `/swagger`, which covers most of what `API_DOCS.md` needs to document.
- **Structured logging (Serilog).** Console + rolling daily file sinks. Request logging middleware adds one log line per HTTP request with status, latency, and route.

---

## Architecture

```
┌─────────────────────────────────────────────┐
│  API (ASP.NET Core)                         │
│    Controllers · DTOs · ExceptionMiddleware │
└───────────────────┬─────────────────────────┘
                    │
┌───────────────────▼─────────────────────────┐
│  Application                                │
│    ProcessManager · ProcessWorker           │
│    DocumentAnalyzer · abstractions          │
└───────────────────┬─────────────────────────┘
                    │ implements ↑
┌───────────────────▼─────────────────────────┐
│  Infrastructure                             │
│    EF Core DbContext · ProcessRepository    │
│    LocalFileLoader                          │
└───────────────────┬─────────────────────────┘
                    │
┌───────────────────▼─────────────────────────┐
│  Domain (zero dependencies)                 │
│    Process · ProcessResults · StateMachine  │
└─────────────────────────────────────────────┘
```

Dependency direction points inward — Domain knows nothing about EF Core, ASP.NET, or even the Application layer.

---

## Quick start

**Requirements**

- .NET 8 SDK ([download](https://dotnet.microsoft.com/download/dotnet/8.0))
- (Optional) Docker + Docker Compose

**Clone, restore, build**

```bash
git clone <this-repo-url> document-processor
cd document-processor
dotnet restore
dotnet build
```

**Generate the sample documents (10 .txt files in `data/documents/`)**

The repo already ships with them, but you can regenerate deterministically:

```bash
dotnet run --project tools/DocumentProcessor.SeedGenerator -- ./data/documents
```

**Run the API**

```bash
dotnet run --project src/DocumentProcessor.Api
```

Open [http://localhost:5080/swagger](http://localhost:5080/swagger) for the interactive docs, or use the request collection in `scripts/DocumentProcessor.http`.

**Kick off a process**

```bash
curl -X POST http://localhost:5080/process/start \
  -H "Content-Type: application/json" \
  -d '{"folderPath": "./data/documents", "batchSize": 3}'
```

The response is a JSON body with `processId`, initial `status`, and `progress` — poll `GET /process/status/{processId}` to watch it advance.

---

## Running with Docker

```bash
docker compose up --build
```

The service binds on `http://localhost:8080`. Sample documents are mounted at `/app/documents` inside the container, so use that path when starting a process:

```bash
curl -X POST http://localhost:8080/process/start \
  -H "Content-Type: application/json" \
  -d '{"folderPath": "/app/documents", "batchSize": 3}'
```

The SQLite database and rolling logs are persisted under `./docker-data/` on the host.

---

## Running the tests

```bash
dotnet test
```

The suite covers:

- `StateMachineTests` — every legal transition (positive) and a representative set of illegal ones (negative); `IsTerminal` correctness.
- `DocumentAnalyzerTests` — word/line/character counts, stop-word filtering, summary extraction, batch merging, empty-input handling.
- `ProcessTests` — factory validation, state transitions through entity methods, progress percentage, failure path.

---

## Generating sample documents

Two generators produce exactly the same output (10 topic-varied `.txt` files, each ≥500 words, deterministic with seed 42):

- **Canonical (C#):** `dotnet run --project tools/DocumentProcessor.SeedGenerator -- ./data/documents`
- **Companion (Python):** `python3 scripts/generate_documents.py ./data/documents`

The Python mirror exists only because it was convenient during the original scaffolding; the C# project is the deliverable.

---

## API reference

See `API_DOCS.md` for the detailed endpoint contract, or load Swagger at `/swagger` once the API is running. Short summary:

| Method | Path                              | Purpose                                 |
|--------|-----------------------------------|-----------------------------------------|
| POST   | `/process/start`                  | Create and start a new process          |
| POST   | `/process/stop/{processId}`       | Cancel a running / paused process       |
| POST   | `/process/pause/{processId}`      | Pause a running process *(bonus)*       |
| POST   | `/process/resume/{processId}`     | Resume a paused process *(bonus)*       |
| GET    | `/process/status/{processId}`     | Current status + progress               |
| GET    | `/process/list`                   | All processes, newest first             |
| GET    | `/process/results/{processId}`    | Final analytics (404/409 before done)   |
| GET    | `/health`                         | Health probe                            |

---

## Key findings and technical considerations

- **Mixing Singleton and Scoped lifetimes via `IServiceScopeFactory`.** `ProcessManager` is a Singleton because the in-memory handle registry must outlive individual HTTP requests (otherwise `POST /stop` issued by a second request would find an empty map). `IProcessRepository` is Scoped because it wraps `DbContext`, which is not thread-safe and is designed to live one unit of work. These two lifetimes cannot be bridged by constructor injection, so the manager takes `IServiceScopeFactory` instead and opens a short scope per operation. The worker spawned by `StartNewAsync` creates its own independent scope — which is also why the "start scope" is deliberately narrow and closes before the worker begins its loop.
- **`Task.Run` around CPU-bound analysis is load-bearing.** Without it, a single running process saturates a thread-pool thread with sync work and starves concurrent processes. The worker's inner `await Task.Run(() => analyzer.AnalyzeBatch(...))` is intentional and is the main reason "concurrency" is more than a claim.
- **`ManualResetEventSlim` for pause is a deliberate trade-off.** A purely async gate (custom `TaskCompletionSource` dance) would be more thread-economical, but the worker already owns a ThreadPool thread via `Task.Run`, the pause gate supports `Wait(CancellationToken)` (so stop cancels pause cleanly), and the code is simpler. For a system with thousands of concurrently-paused processes, a custom async gate would be worth the complexity.
- **Status changes are persisted before signaling the worker.** `StopAsync` marks the process `STOPPED` in the DB first, then signals cancellation. This keeps `GET /status` consistent even if the worker takes a few ms to observe the cancel — a client calling `stop` then immediately calling `status` always sees `STOPPED`.
- **`Results` column is a JSON blob.** Reasonable for the scale this challenge targets (tens of files, tens of thousands of words). A production-scale version would split word-frequency rows into a dedicated table and compute top-N with SQL.
- **No auth.** Intentionally out of scope for the challenge. A production version would sit behind API keys or OAuth.

---

## Repository layout

```
document-processor/
├── src/
│   ├── DocumentProcessor.Api/            ASP.NET Core host, controllers, DTOs, middleware
│   ├── DocumentProcessor.Application/    Orchestration + analyzer + worker + abstractions
│   ├── DocumentProcessor.Domain/         Entities, enums, state machine, exceptions
│   └── DocumentProcessor.Infrastructure/ EF Core context, repository, file loader
├── tests/
│   └── DocumentProcessor.UnitTests/      xUnit tests (state machine, analyzer, entity)
├── tools/
│   └── DocumentProcessor.SeedGenerator/  Console app that generates the 10 sample .txt files
├── data/
│   └── documents/                        10 generated sample files (≥500 words each)
├── scripts/
│   ├── generate_documents.py             Python mirror of the seed generator
│   └── DocumentProcessor.http            VS Code REST Client / Rider HTTP Client collection
├── Dockerfile
├── docker-compose.yml
├── DocumentProcessor.sln
├── README.md
├── API_DOCS.md
└── AI_USAGE.md
```
