# PromptDbApi

PromptDbApi is a prototype prompt-to-database service.

Upload messy business data, normalize it into PostgreSQL, and ask read-only questions through one validated API endpoint.

## Current Status

This repository is being built toward a developer preview. The first supported flow is:

1. Upload CSV.
2. Infer schema.
3. Store imported rows in PostgreSQL.
4. Inspect dataset schema.
5. Ask a natural-language question.
6. Validate generated read-only SQL.
7. Return rows, SQL, warnings, and a short answer.

## Safety Rules

- Do not upload production client data yet.
- Read-only analytics only.
- The LLM does not receive database credentials.
- Generated SQL is hostile until validated.
- Query execution must be bounded by timeout and row limits.

## Local Requirements

- .NET 10 SDK
- Docker Desktop
- Git

## Local Development

```powershell
docker compose up -d
dotnet restore
dotnet test
dotnet run --project src/PromptDbApi
```

Health check:

```text
http://localhost:5000/health
```

## Docs

- Product roadmap: `docs/product-roadmap.md`
- Design spec: `docs/superpowers/specs/2026-05-21-promptdbapi-design.md`
- Security model: `docs/security-model.md`
- Research decisions: `docs/research-decisions.md`
- Implementation plan: `docs/superpowers/plans/2026-05-21-promptdbapi.md`

