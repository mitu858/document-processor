# API Documentation

Complete endpoint specification for the Document Processor API. A live, auto-generated Swagger UI is also available at `/swagger` when the service is running.

**Base URL (local development):** `http://localhost:5080`
**Base URL (Docker Compose):** `http://localhost:8080`
**Content-Type:** All request and response bodies are `application/json` with `camelCase` property names.

---

## Common response shapes

### Process resource

Every endpoint that returns a process uses the same envelope:

```json
{
  "processId": "c3a8f2d9-1234-4abc-9876-5f1a2e3c4d5b",
  "status": "Running",
  "progress": {
    "totalFiles": 10,
    "processedFiles": 3,
    "percentage": 30
  },
  "createdAt": "2026-04-20T12:00:00.000+00:00",
  "startedAt": "2026-04-20T12:00:01.123+00:00",
  "completedAt": null,
  "estimatedCompletion": "2026-04-20T12:00:04.500+00:00",
  "errorMessage": null,
  "results": {
    "totalWords": 1500,
    "totalLines": 75,
    "totalCharacters": 9872,
    "mostFrequentWords": ["architecture", "service", "cloud", "api", "container"],
    "filesProcessed": ["01_technology.txt", "02_history.txt", "03_science.txt"],
    "summary": "Modern software architecture. In practice container service api architecture..."
  }
}
```

`status` is one of: `Pending`, `Running`, `Paused`, `Completed`, `Failed`, `Stopped`.

### Error envelope

All non-2xx responses return:

```json
{
  "code": "invalid_state_transition",
  "message": "Invalid state transition: Completed -> Running.",
  "details": { "from": "Completed", "to": "Running" }
}
```

`details` is optional and varies by error type.

---

## `POST /process/start`

Create and asynchronously start a new processing job.

**Request body**

| Field         | Type   | Required | Notes                                    |
|---------------|--------|----------|------------------------------------------|
| `folderPath`  | string | yes      | Path to the folder containing `.txt` files. Can be relative or absolute. |
| `batchSize`   | int    | no       | Files per batch. Defaults to `5`. Valid range `[1, 1000]`. |

```json
{
  "folderPath": "./data/documents",
  "batchSize": 3
}
```

**Responses**

| Status | Body                 | When                                  |
|--------|----------------------|---------------------------------------|
| 202    | Process resource     | Accepted for async processing         |
| 400    | Error envelope       | Validation error or folder missing    |

The `Location` header of a 202 points to `GET /process/status/{processId}`.

---

## `POST /process/stop/{processId}`

Cancel a `Pending`, `Running`, or `Paused` process. Idempotent while the process is in flight; returns `409` once the process is already in a terminal state.

**Responses**

| Status | Body             | When                                          |
|--------|------------------|-----------------------------------------------|
| 200    | Process resource | Process is now `Stopped`                      |
| 404    | Error envelope   | Process id not found                          |
| 409    | Error envelope   | Process is already `Completed`/`Failed`/`Stopped` |

---

## `POST /process/pause/{processId}` *(bonus)*

Transition a `Running` process to `Paused`. The worker will wait on the pause gate at the next batch boundary.

**Responses**

| Status | Body             | When                                  |
|--------|------------------|---------------------------------------|
| 200    | Process resource | Process is now `Paused`               |
| 404    | Error envelope   | Process id not found                  |
| 409    | Error envelope   | Process is not currently `Running`    |

---

## `POST /process/resume/{processId}` *(bonus)*

Transition a `Paused` process back to `Running`. The worker resumes on the next batch tick.

**Responses**

| Status | Body             | When                                  |
|--------|------------------|---------------------------------------|
| 200    | Process resource | Process is now `Running`              |
| 404    | Error envelope   | Process id not found                  |
| 409    | Error envelope   | Process is not currently `Paused`     |

---

## `GET /process/status/{processId}`

Current state, progress, and in-flight results for a single process. Safe to poll (reads the persistent store, no side effects).

**Responses**

| Status | Body             | When                  |
|--------|------------------|-----------------------|
| 200    | Process resource | Always, if id exists  |
| 404    | Error envelope   | Process id not found  |

---

## `GET /process/list`

All known processes, newest first. Response body is an array of process resources.

**Responses**

| Status | Body                       | Notes                           |
|--------|----------------------------|---------------------------------|
| 200    | `Array<Process resource>`  | Empty array is valid (no jobs)  |

Pagination is not implemented — the challenge spec treats `list` as a simple enumeration. Adding a page/limit pair is straightforward.

---

## `GET /process/results/{processId}`

The final analytics block (same shape as `results` on the process resource) for a process that has reached a terminal state.

**Responses**

| Status | Body              | When                                          |
|--------|-------------------|-----------------------------------------------|
| 200    | Results payload   | Process is `Completed`, `Failed`, or `Stopped` |
| 404    | Error envelope    | Process id not found                          |
| 409    | Error envelope    | Process still in-flight — poll `/status` instead |

---

## `GET /health`

Cheap health probe for orchestration (Docker Compose, K8s readiness, etc.).

```json
{ "status": "ok", "time": "2026-04-20T12:00:00.000+00:00" }
```

Always returns `200 OK` when the process is alive.

---

## HTTP status code summary

| Code | Meaning in this API                                                     |
|------|-------------------------------------------------------------------------|
| 200  | Successful `GET` or state transition (stop/pause/resume)                |
| 202  | `POST /process/start` accepted; work will run asynchronously            |
| 400  | Validation failure or missing folder                                    |
| 404  | Process id not found                                                    |
| 409  | State-transition conflict (e.g. stopping an already-completed process)  |
| 422  | Model validation failure (from ASP.NET's built-in validator)            |
| 500  | Unhandled server error (caught by `ExceptionHandlingMiddleware`)        |

---

## State lifecycle

```
 ┌─────────┐  start   ┌─────────┐  pause   ┌────────┐
 │ PENDING ├─────────▶│ RUNNING │◀────────▶│ PAUSED │
 └──┬──────┘          └────┬────┘  resume  └───┬────┘
    │                      │                   │
    │  stop/fail   complete│                   │stop/fail
    ▼                      ▼                   ▼
 ┌─────────┐          ┌───────────┐        ┌─────────┐
 │ STOPPED │          │ COMPLETED │        │ STOPPED │
 └─────────┘          └───────────┘        └─────────┘
```

Terminal states (`COMPLETED`, `FAILED`, `STOPPED`) are frozen — any transition attempt returns `409`.
