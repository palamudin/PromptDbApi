# PromptDbApi Product Design

## Goal

PromptDbApi lets a user upload messy database-like business data, stores it as a normalized tenant-owned dataset, and exposes one natural-language ask endpoint that returns validated read-only query results.

## Product Shape

The first publishable product is a developer preview, not a production data processor. It should be safe, honest, useful, and demoable with synthetic data.

The core user flow is:

1. User signs in or uses a local development tenant.
2. User uploads a CSV dataset.
3. System infers columns and creates a PostgreSQL table.
4. User sees the detected schema.
5. User asks a natural-language question.
6. LLM planner returns a structured plan.
7. Backend validates the generated query.
8. Backend executes read-only SQL with limits.
9. User receives rows, SQL, warnings, confidence, and a short answer.
10. Prompt and SQL are audited.

## Architecture

The service is an ASP.NET Core Minimal API on .NET 10 LTS. PostgreSQL stores both platform metadata and imported data. Npgsql provides database access, Dapper handles dynamic query result shapes, and import services handle file-specific parsing.

Main components:

- Endpoint layer: HTTP contracts and response shaping.
- Ingestion services: file parsing, schema inference, table creation, row loading.
- Catalog services: dataset/table/column metadata.
- Planner services: LLM or deterministic planner behind an interface.
- Validation services: reject unsafe SQL before execution.
- Execution services: read-only bounded query execution.
- Audit services: append prompt, query, import, and rejection logs.

## Initial API

```http
GET /health
GET /api/datasets
GET /api/datasets/{datasetId}
POST /api/datasets/upload
POST /api/datasets/{datasetId}/ask
GET /api/datasets/{datasetId}/logs
```

Upload response:

```json
{
  "datasetId": "ds_01hx",
  "status": "imported",
  "tables": ["customers"]
}
```

Ask response:

```json
{
  "answer": "The top customer is Acme Ltd with 42100.",
  "sql": "SELECT customer_name, SUM(amount) AS total_spend FROM ds_01hx_customers GROUP BY customer_name ORDER BY total_spend DESC LIMIT 10",
  "rows": [],
  "warnings": [],
  "confidence": "medium"
}
```

## Data Model

Platform metadata:

- tenants
- datasets
- dataset_tables
- dataset_columns
- import_jobs
- prompt_logs
- query_logs

Imported data:

- MVP: physical tables prefixed by dataset ID.
- Later: tenant and dataset schemas, or separate databases for high-value tenants.

## Safety Design

The LLM receives metadata only:

- logical table names
- logical column names
- inferred types
- allowed operations
- user question
- small sanitized samples only when explicitly enabled

The LLM does not receive credentials, does not connect to the database, and does not execute SQL.

All generated SQL is rejected unless it passes the validator. All execution is bounded by row limits and timeouts. Every accepted or rejected query is logged.

## UI Design

The first UI is an admin-style product surface, not a marketing page:

- left navigation for datasets, import jobs, and logs
- upload panel
- schema viewer
- ask console
- result table
- SQL/warnings drawer

The UI should make the read-only status visible through disabled mutation affordances and clear labels, but it should not waste space explaining basic usage on every screen.

## Error Handling

File upload errors should return user-readable messages:

- unsupported file type
- empty file
- too many columns
- too many rows
- duplicate columns after normalization
- invalid CSV structure

Ask errors should distinguish:

- dataset not found
- question rejected
- planner unavailable
- generated SQL rejected
- query timed out
- result too large

## Testing

Critical tests:

- CSV schema inference.
- physical identifier normalization.
- metadata persistence.
- SQL validator rejects mutation keywords.
- SQL validator rejects cross-dataset references.
- query executor applies row limits.
- prompt injection text in uploaded rows is treated as data.
- upload and ask endpoints return stable JSON shapes.

## Milestone Boundary

Milestone 0 and 1 should create a working local product skeleton with CSV upload and schema inspection. The LLM ask flow comes immediately after that, once there is real imported data to query.

