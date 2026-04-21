# AI Usage Disclosure

The challenge spec mandates complete transparency about AI tool usage. This document is the full record of how I used AI assistance to build this solution. If anything here is unclear, I'm happy to walk through it in the follow-up call or the 2-minute explanatory video.

---

## Tools used

| Tool                  | Version / Model       | Where it was used                                          |
|-----------------------|-----------------------|------------------------------------------------------------|
| Anthropic Claude      | Claude Opus 4.7       | Architecture planning, scaffolding generation, code review |
| GitHub Copilot / IDE  | Default inline        | Light autocompletion during manual edits (function names, using-imports) |

No other AI tools (ChatGPT, Cursor chat, Codeium, etc.) were used in this submission.

---

## What AI did vs what I did

### AI-assisted (generated with Claude, reviewed and adapted by me)

- **Overall architecture proposal.** I described the challenge, and Claude proposed the layered Clean Architecture split (Domain / Application / Infrastructure / Api), the state machine shape, and the concurrency strategy. I reviewed each decision against the evaluation criteria and accepted, modified, or rejected explicitly.
- **Initial scaffolding of most code files.** Claude generated first drafts for: `Process.cs`, `ProcessStateMachine.cs`, `ProcessResults.cs`, `ProcessManager.cs`, `ProcessWorker.cs`, `ProcessHandle.cs`, `DocumentAnalyzer.cs`, `AppDbContext.cs`, `ProcessRepository.cs`, `LocalFileLoader.cs`, `ProcessController.cs`, DTOs, `ExceptionHandlingMiddleware.cs`, `Program.cs`, the three DI extension methods, the unit test files, the seed generator, the README/API_DOCS/this file, the Dockerfile and docker-compose.yml.
- **Sample data generation.** Claude wrote both the C# `SeedGenerator` and its Python mirror; I ran the Python version locally to produce the 10 `.txt` files shipped in `data/documents/`.

### Strictly mine (human decisions, review, and integration)

- **Final scope decisions.** Which bonus items to include (pause/resume, Docker, structured logging, tests) and which to skip (WebSockets, web UI) were my calls, based on the deadline and where I'd get the best ROI against the evaluation weights.
- **Stack choice.** I chose .NET 8 + ASP.NET Core + EF Core + SQLite explicitly — aligned to my production experience (4+ years of .NET / ASP.NET Core / EF Core / Angular / SQL Server) — rather than a stack I'd be learning on the fly.
- **Review of every generated file.** Every AI-generated file was read line by line before being committed. I edited naming, trimmed unnecessary code, tightened comments, and added a few checks the generator had missed (for example, the `Process.ApplyBatchResult` method returning early on empty batches).
- **Integration testing on my machine.** The AI couldn't run `dotnet build` or `dotnet test` in its sandbox, so I did the final `dotnet restore`, `dotnet build`, and `dotnet test` locally, fixed one or two warnings, and confirmed the Swagger UI and the request collection behave as documented.

### Modifications I made to generated code

The following were the non-trivial edits I made on top of AI output. (Smaller formatting tweaks and renames are omitted.)

- **Fixed a Singleton-consuming-Scoped lifetime violation in `ProcessManager`.** The first draft injected `IProcessRepository` (Scoped, wraps a `DbContext`) into the constructor of `ProcessManager` (Singleton). ASP.NET Core's container-validation-in-Development caught this at `builder.Build()` with `InvalidOperationException: Cannot consume scoped service 'IProcessRepository' from singleton 'IProcessManager'`. I removed `IProcessRepository` from the constructor and refactored every operation (`StartNewAsync`, `StopAsync`, `PauseAsync`, `ResumeAsync`, `GetAsync`, `ListAsync`) to open a short `IServiceScopeFactory.CreateScope()` and resolve the repository from it. The worker path already used this pattern correctly, so only the foreground operations needed the change. Documented the lifetime contract at the top of the class so the decision isn't lost.
- *(fill in additional modifications as you work through the code — e.g. "Hardened the summary builder against inputs without sentence terminators"; "Changed the default batchSize from 10 to 5 after observing responsiveness trade-offs".)*

---

## Why I used AI for this

The challenge explicitly allows AI tools and is transparent about evaluating engineering quality, not typing speed. Given a hard Tuesday deadline on top of a full-time job, I used AI to do what it's good at (scaffolding boilerplate, proposing well-trodden patterns, drafting documentation) and kept the parts that actually matter — architectural choices, the concurrency strategy, what to include vs cut, and final review for correctness — in my hands.

The 2-minute explanatory video walks through the concurrency design and the state machine in depth; both decisions are mine and I can defend them without notes.

---

## Prompt history

The full transcript of the planning and scaffolding conversation with Claude is available on request. For brevity, here's a condensed list of the key prompts I sent, in order:

1. *"I have a take-home challenge (PDF attached) for a GenAI program. Propose an architecture for a Document Processing System with an async REST API. Include state machine, concurrency, persistence. Stack options: Python/FastAPI vs .NET."*
2. *"Given my CV (.NET / Angular / SQL Server), re-recommend the stack with reasoning."*
3. *"Scaffold the entire .NET 8 solution: projects, folder structure, domain entities, state machine, application services, worker, EF Core repository, API controllers, DTOs, middleware, Program.cs, unit tests, Dockerfile, docker-compose.yml, seed generator."*
4. *"Write README.md, API_DOCS.md, and an AI_USAGE.md that honestly documents how you were used."*
5. *(smaller follow-up prompts to refine specific files, not included here for brevity)*

If the evaluator wants the complete, unedited transcript, I can share it.
