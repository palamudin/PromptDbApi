# PromptDbApi Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a publishable developer-preview Prompt-to-Database API that imports uploaded business data and answers natural-language read-only questions through a validated ask endpoint.

**Architecture:** ASP.NET Core Minimal API exposes upload, catalog, and ask endpoints. PostgreSQL stores platform metadata and imported dataset tables; planner, validator, executor, ingestion, and audit services are separated behind small interfaces.

**Tech Stack:** .NET 10 LTS, ASP.NET Core Minimal API, PostgreSQL, Npgsql, Dapper, CsvHelper, xUnit, Docker Compose, optional OpenAI structured outputs.

---

## File Structure

- `PromptDbApi.slnx`: solution root.
- `src/PromptDbApi/Program.cs`: app composition, middleware, endpoint registration.
- `src/PromptDbApi/Endpoints/DatasetEndpoints.cs`: dataset list, detail, and upload routes.
- `src/PromptDbApi/Endpoints/AskEndpoints.cs`: ask route.
- `src/PromptDbApi/Models/*.cs`: request, response, metadata, query plan, and audit models.
- `src/PromptDbApi/Services/*.cs`: ingestion, schema inference, catalog, planner, validation, execution, and audit services.
- `src/PromptDbApi/Storage/uploads/`: local development upload folder.
- `tests/PromptDbApi.Tests/*.cs`: unit and integration-style tests.
- `docker-compose.yml`: local PostgreSQL.
- `docs/*.md`: product, architecture, security, and research notes.

## Task 1: Foundation

**Files:**

- Create: `src/PromptDbApi/PromptDbApi.csproj`
- Create: `tests/PromptDbApi.Tests/PromptDbApi.Tests.csproj`
- Modify: `PromptDbApi.slnx`
- Create: `docker-compose.yml`
- Create: `README.md`

- [ ] Create ASP.NET Core Minimal API project.
- [ ] Create xUnit test project.
- [ ] Add both projects to the solution.
- [ ] Add Docker Compose PostgreSQL.
- [ ] Add README local setup.
- [ ] Run `dotnet test`.
- [ ] Commit with `chore: scaffold solution`.

## Task 2: Core Models

**Files:**

- Create: `src/PromptDbApi/Models/Dataset.cs`
- Create: `src/PromptDbApi/Models/DatasetTable.cs`
- Create: `src/PromptDbApi/Models/DatasetColumn.cs`
- Create: `src/PromptDbApi/Models/AskRequest.cs`
- Create: `src/PromptDbApi/Models/AskResponse.cs`
- Create: `src/PromptDbApi/Models/QueryPlan.cs`
- Create: `src/PromptDbApi/Models/AuditLog.cs`
- Test: `tests/PromptDbApi.Tests/ModelShapeTests.cs`

- [ ] Add model shape tests that serialize and deserialize public DTOs.
- [ ] Implement immutable record types for public request/response models.
- [ ] Run model tests.
- [ ] Commit with `feat: add core contracts`.

## Task 3: Identifier Normalization

**Files:**

- Create: `src/PromptDbApi/Services/IdentifierNormalizer.cs`
- Test: `tests/PromptDbApi.Tests/IdentifierNormalizerTests.cs`

- [ ] Test lowercasing, whitespace replacement, duplicate suffixing, empty header fallback, and blocked characters.
- [ ] Implement normalization for table and column identifiers.
- [ ] Run tests.
- [ ] Commit with `feat: normalize imported identifiers`.

## Task 4: Schema Inference

**Files:**

- Create: `src/PromptDbApi/Services/SchemaInferenceService.cs`
- Test: `tests/PromptDbApi.Tests/SchemaInferenceServiceTests.cs`

- [ ] Test string, integer, decimal, boolean, date, and nullable inference.
- [ ] Implement a bounded sample-based inference service.
- [ ] Run tests.
- [ ] Commit with `feat: infer tabular schema`.

## Task 5: PostgreSQL Connectivity

**Files:**

- Modify: `src/PromptDbApi/PromptDbApi.csproj`
- Modify: `src/PromptDbApi/appsettings.json`
- Create: `src/PromptDbApi/Services/DatabaseInitializer.cs`
- Test: `tests/PromptDbApi.Tests/DatabaseInitializerTests.cs`

- [ ] Add Npgsql and Dapper packages.
- [ ] Configure connection strings.
- [ ] Create metadata tables on startup for local development.
- [ ] Run tests.
- [ ] Commit with `feat: initialize metadata database`.

## Task 6: Dataset Catalog

**Files:**

- Create: `src/PromptDbApi/Services/DatasetCatalogService.cs`
- Test: `tests/PromptDbApi.Tests/DatasetCatalogServiceTests.cs`

- [ ] Test creating datasets, tables, columns, and retrieving catalog details.
- [ ] Implement catalog persistence through Dapper.
- [ ] Run tests.
- [ ] Commit with `feat: persist dataset catalog`.

## Task 7: CSV Import

**Files:**

- Modify: `src/PromptDbApi/PromptDbApi.csproj`
- Create: `src/PromptDbApi/Services/FileIngestionService.cs`
- Create: `src/PromptDbApi/Services/CsvDatasetImporter.cs`
- Test: `tests/PromptDbApi.Tests/CsvDatasetImporterTests.cs`

- [ ] Add CsvHelper package.
- [ ] Test importing a sample CSV into a physical PostgreSQL table.
- [ ] Implement CSV parser, inferred schema, table creation, and row loading.
- [ ] Run tests.
- [ ] Commit with `feat: import csv datasets`.

## Task 8: Dataset Endpoints

**Files:**

- Create: `src/PromptDbApi/Endpoints/DatasetEndpoints.cs`
- Modify: `src/PromptDbApi/Program.cs`
- Test: `tests/PromptDbApi.Tests/DatasetEndpointTests.cs`

- [ ] Test health, dataset list, dataset detail, and upload endpoint response shapes.
- [ ] Implement endpoints.
- [ ] Run tests.
- [ ] Commit with `feat: expose dataset endpoints`.

## Task 9: SQL Validation

**Files:**

- Create: `src/PromptDbApi/Services/SqlValidationService.cs`
- Test: `tests/PromptDbApi.Tests/SqlValidationServiceTests.cs`

- [ ] Test accepting simple SELECT against allowed table.
- [ ] Test rejecting mutation keywords, semicolons, comments, multiple statements, and outside tables.
- [ ] Implement conservative SQL validator.
- [ ] Run tests.
- [ ] Commit with `feat: validate generated sql`.

## Task 10: Query Execution

**Files:**

- Create: `src/PromptDbApi/Services/QueryExecutionService.cs`
- Test: `tests/PromptDbApi.Tests/QueryExecutionServiceTests.cs`

- [ ] Test row limit enforcement.
- [ ] Test timeout configuration.
- [ ] Implement bounded read-only query execution.
- [ ] Run tests.
- [ ] Commit with `feat: execute bounded read queries`.

## Task 11: Planner Interface

**Files:**

- Create: `src/PromptDbApi/Services/IQueryPlannerService.cs`
- Create: `src/PromptDbApi/Services/DeterministicPlannerService.cs`
- Create: `src/PromptDbApi/Services/OpenAiPlannerService.cs`
- Test: `tests/PromptDbApi.Tests/DeterministicPlannerServiceTests.cs`

- [ ] Test deterministic planner for simple top-N aggregation question.
- [ ] Implement deterministic planner for offline demos and tests.
- [ ] Add OpenAI planner shell behind configuration.
- [ ] Run tests.
- [ ] Commit with `feat: add query planner abstraction`.

## Task 12: Ask Endpoint

**Files:**

- Create: `src/PromptDbApi/Endpoints/AskEndpoints.cs`
- Modify: `src/PromptDbApi/Program.cs`
- Test: `tests/PromptDbApi.Tests/AskEndpointTests.cs`

- [ ] Test successful ask response.
- [ ] Test rejected generated SQL response.
- [ ] Implement planner, validation, execution, summary, and warnings pipeline.
- [ ] Run tests.
- [ ] Commit with `feat: expose ask endpoint`.

## Task 13: Audit Logs

**Files:**

- Create: `src/PromptDbApi/Services/AuditLogService.cs`
- Test: `tests/PromptDbApi.Tests/AuditLogServiceTests.cs`

- [ ] Test import log creation.
- [ ] Test prompt/query log creation.
- [ ] Test rejected query log creation.
- [ ] Implement append-only audit service.
- [ ] Run tests.
- [ ] Commit with `feat: audit imports and queries`.

## Task 14: Admin UI

**Files:**

- Create: `src/PromptDbApi/wwwroot/index.html`
- Create: `src/PromptDbApi/wwwroot/app.js`
- Create: `src/PromptDbApi/wwwroot/styles.css`
- Modify: `src/PromptDbApi/Program.cs`

- [ ] Build dataset upload UI.
- [ ] Build schema viewer.
- [ ] Build ask console and result table.
- [ ] Build SQL/warnings panel.
- [ ] Manually test in browser.
- [ ] Commit with `feat: add admin ui`.

## Task 15: Public Preview Readiness

**Files:**

- Modify: `README.md`
- Create: `docs/deployment.md`
- Create: `docs/api.md`
- Create: `docs/sample-data.md`

- [ ] Document API.
- [ ] Document local and hosted deployment.
- [ ] Add sample data.
- [ ] Add preview data warning.
- [ ] Run full verification.
- [ ] Commit with `docs: prepare developer preview`.

## Verification Commands

Run before claiming a release stage is complete:

```powershell
dotnet test
docker compose up -d
dotnet run --project src/PromptDbApi
```

Then open:

```text
http://localhost:5000/health
http://localhost:5000/
```
