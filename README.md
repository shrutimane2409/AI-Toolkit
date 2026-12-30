# AI Toolkit — QueryPilot hosted variant

This repository is a deployment-oriented variant of [QueryPilot](https://github.com/shrutimane2409/QueryPilot), not a separate independently implemented product. It shares the core SQL generation, validation and database execution code, with additional Groq/Gemini provider integrations and [hosting notes](docs/hosting.md). For the main project and local-first setup, start with [QueryPilot](https://github.com/shrutimane2409/QueryPilot).

The hosted variant is a prototype; do not connect it to sensitive or production data.

**AI-powered natural language → SQL assistant for PostgreSQL, with a safety-validated
execution pipeline.**

Ask a question in plain English, get back SQL that has passed a deterministic safety
gate before it's ever allowed to touch your database - plus explanations of existing
queries and plain-English diagnosis of PostgreSQL errors.

```
Natural language --> Ollama (Llama 3.2, local) --> SQL --> Safety Validator --> Approved?
                                                                  |
                                                        NO -> blocked, nothing runs
                                                        YES -> PostgreSQL (read-only) -> Results
```

## Why this exists

Anyone can wire an LLM up to `SELECT * FROM ...`. The interesting engineering problem -
and the one this project is actually built to demonstrate - is: **you cannot trust
AI-generated SQL to run unsupervised.** `SqlSafetyValidator` is a deterministic, fully
unit-tested gate that every AI-generated statement must pass before execution; the
execution layer then adds a second, independent defense (`READ ONLY` transactions) on
top of it. See `docs/architecture.md` for the full breakdown.

## Tech stack

| Layer | Technology |
|---|---|
| Language / runtime | C# / .NET 8 |
| API | ASP.NET Core Web API |
| AI | Ollama (Llama 3.2, local, default) or OpenAI |
| Database | PostgreSQL (Npgsql + Dapper) |
| Architecture | Clean Architecture (Domain / Application / Infrastructure / Api) |
| Testing | xUnit, Moq, FluentAssertions |
| Containers | Docker + Docker Compose (api + postgres + ollama) |
| CI | GitHub Actions |

## Project structure

```
QueryPilot/
├── src/
│   ├── QueryPilot.Api/              Controllers, middleware, DI wiring, Program.cs
│   ├── QueryPilot.Application/      Interfaces, DTOs, services (incl. SqlSafetyValidator)
│   ├── QueryPilot.Domain/           Entities, enums, exceptions - zero dependencies
│   └── QueryPilot.Infrastructure/   Ollama/OpenAI clients, Postgres access
├── tests/
│   ├── QueryPilot.UnitTests/
│   └── QueryPilot.IntegrationTests/
├── database/                        schema.sql, seed.sql
├── docs/                            architecture.md, api.md, database.md
├── frontend/                        React + TypeScript chat UI (see frontend/README.md)
├── .github/workflows/dotnet.yml
├── docker-compose.yml               postgres + ollama + api
└── QueryPilot.sln
```

## Running locally

### Option A: Docker Compose (everything)

```bash
docker compose up -d
# first run: pulls the llama3.2 model into the ollama container, can take a few minutes
```
API available at `http://localhost:8080`, Swagger at `http://localhost:8080/swagger`.

### Option B: API on the host, dependencies in Docker

```bash
docker compose up -d postgres ollama
docker compose exec ollama ollama pull llama3.2   # first time only

dotnet restore QueryPilot.sln
dotnet run --project src/QueryPilot.Api
```
API available at `http://localhost:5080`, Swagger opens automatically.

### Using OpenAI instead of Ollama

Set in `appsettings.Development.json` or environment variables:
```
AI__Provider=OpenAI
AI__OpenAI__ApiKey=YOUR_OPENAI_API_KEY
```

## Try it

```bash
curl -X POST http://localhost:5080/api/query/ask \
  -H "Content-Type: application/json" \
  -d '{"prompt": "Show me all customers from Ireland"}'
```

```bash
curl -X POST http://localhost:5080/api/query/ask \
  -H "Content-Type: application/json" \
  -d '{"prompt": "Delete all customers"}'
# -> { "approved": false, "blockReason": "Blocked keyword(s) detected: DELETE." }
```

## Tests

```bash
dotnet test tests/QueryPilot.UnitTests
docker compose up -d postgres && dotnet test tests/QueryPilot.IntegrationTests
```

## Hosting it for free

See [`docs/hosting.md`](docs/hosting.md) for a step-by-step guide deploying the whole
stack at $0/month: Neon (Postgres) + Groq (free AI, swapped in for Ollama) + Render (API)
+ Vercel (frontend).

## Roadmap

- [x] Phase 1 - Safe SQL execution (generation, validation, read-only execution)
- [ ] Phase 2 - React chat frontend wired to `/api/query/ask` (scaffold in `frontend/`)
- [ ] Phase 3 - Conversation memory across turns ("show their orders" referring to the
      previous result set)
- [ ] Phase 4 - Auth, per-user rate limiting, query history

