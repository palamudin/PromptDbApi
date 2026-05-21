# PromptDbApi Product Roadmap

## Release 0: Foundation

Outcome: repository, app skeleton, local Postgres, docs, tests, and health checks.

Deliverables:

- .NET solution.
- ASP.NET Core Minimal API project.
- xUnit test project.
- Docker Compose PostgreSQL.
- App configuration.
- Health endpoint.
- README.
- Product/security docs.

Exit criteria:

- `dotnet test` passes.
- `docker compose up -d` starts PostgreSQL.
- API starts locally.
- `/health` returns OK.

## Release 1: CSV Dataset Import

Outcome: user uploads CSV and gets a queryable dataset table plus schema metadata.

Deliverables:

- upload endpoint
- CSV parser
- schema inference
- identifier normalization
- metadata tables
- physical table creation
- row import
- dataset detail endpoint

Exit criteria:

- sample CSV upload returns a dataset ID.
- dataset detail shows tables and columns.
- imported rows exist in PostgreSQL.
- invalid CSVs fail clearly.

## Release 2: Ask Endpoint

Outcome: user asks a natural-language question against the uploaded dataset.

Deliverables:

- ask endpoint
- planner interface
- deterministic local planner for repeatable tests
- OpenAI structured-output planner when `OPENAI_API_KEY` is present
- SQL validator
- query executor
- result summarizer
- prompt/query logs

Exit criteria:

- a supported natural-language question returns rows and a summary.
- unsafe generated SQL is rejected.
- prompt and SQL are logged.
- tests cover accepted and rejected query paths.

## Release 3: Safety Hardening

Outcome: security boundary becomes boring and repeatable.

Deliverables:

- read-only database role
- statement timeout
- strict row limit
- table and column allowlists
- prompt injection fixtures
- audit log viewer
- request IDs

Exit criteria:

- malicious prompts and malicious CSV cell values do not break isolation.
- cross-dataset table references are rejected.
- write operations are impossible through the query executor.
- logs show every rejection reason.

## Release 4: MVP File Formats

Outcome: support CSV, JSON array, XLSX, and SQLite files.

Deliverables:

- shared importer contract
- JSON array importer
- XLSX importer
- SQLite importer
- import job status

Exit criteria:

- each format produces the same dataset catalog shape.
- each format has parser tests.
- import failures are recoverable and visible.

## Release 5: Product UI

Outcome: demoable web UI.

Deliverables:

- dataset list
- upload view
- schema viewer
- ask console
- result grid
- SQL/warnings panel
- logs view

Exit criteria:

- a new user can run the full sample-data demo without Postman.
- UI fits desktop and mobile widths without overlap.

## Release 6: Hosted Developer Preview

Outcome: online product usable with synthetic data.

Deliverables:

- hosted API
- hosted PostgreSQL
- object storage
- authentication
- tenant ownership
- API keys or session auth
- deployment pipeline
- public docs
- sample datasets
- limits and rate limiting

Exit criteria:

- multiple users cannot access each other's datasets.
- demo flow works online.
- no frontend secrets.
- logs and metrics are available.

