# PromptDbApi

PromptDbApi is a prototype prompt-to-database service.

Upload messy business data, normalize it into PostgreSQL, and ask read-only questions through one validated API endpoint.

## Current Status

This repository is being built toward a developer preview. The current supported local flow is:

1. Upload CSV.
2. Infer schema.
3. Store imported rows in PostgreSQL.
4. Inspect dataset schema.
5. Use the React admin UI to review schema/rows and ask a natural-language question.
6. Generate deterministic read-only SQL for the first demo question class.
7. Return rows, SQL, warnings, and a short answer.
8. Audit accepted and rejected ask attempts.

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

Run the API:

```powershell
dotnet run --project src/PromptDbApi --no-build --urls http://localhost:5000
```

Build the React admin UI:

```powershell
cd src/PromptDbApi/ClientApp
npm install --ignore-scripts
npm audit
npm audit signatures
npm run build
cd ../../..
dotnet run --project src/PromptDbApi --urls http://localhost:5000
```

Upload CSV:

```powershell
curl.exe -F "file=@C:\path\to\orders.csv;type=text/csv" -F "datasetName=Orders" http://localhost:5000/api/datasets/upload
```

Ask a dataset:

```powershell
curl.exe -H "Content-Type: application/json" -d "{\"question\":\"Which customer spent the most?\",\"mode\":\"read_only\",\"maxRows\":5,\"returnSql\":true}" http://localhost:5000/api/datasets/{datasetId}/ask
```

## API Endpoints

- `GET /health`
- `GET /`
- `POST /api/datasets/upload`
- `GET /api/datasets/{datasetId}`
- `GET /api/datasets/{datasetId}/tables/{tableId}/rows`
- `POST /api/datasets/{datasetId}/ask`

The app currently uses a development tenant named `local` unless the caller provides an `X-Tenant-Id` header.

## Docs

- Product roadmap: `docs/product-roadmap.md`
- Design spec: `docs/superpowers/specs/2026-05-21-promptdbapi-design.md`
- Security model: `docs/security-model.md`
- Research decisions: `docs/research-decisions.md`
- Implementation plan: `docs/superpowers/plans/2026-05-21-promptdbapi.md`
