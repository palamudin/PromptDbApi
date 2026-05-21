# Research Decisions

Date: 2026-05-21

## Stack Choice

Use ASP.NET Core Minimal API on .NET 10 LTS, PostgreSQL, Npgsql, Dapper, CsvHelper, and ExcelDataReader.

Reasons:

- .NET 10 is an active LTS release supported until November 14, 2028, which makes it the right default for a product we may keep around.
- ASP.NET Core Minimal APIs are a good fit for a compact HTTP service with explicit endpoints and low framework ceremony.
- PostgreSQL gives us schemas, roles, permissions, row security, extensions, hosted options, and excellent local Docker support. It is the right prototype database even though the local drive can host heavier database engines.
- Npgsql is the native .NET PostgreSQL provider. Dapper is useful for dynamic result shapes and hand-written SQL around imported tables.
- CsvHelper gives streaming CSV reads, which matters because uploaded files should not be fully trusted or loaded naively.
- ExcelDataReader is a pragmatic XLSX reader for later MVP stages. It requires registering code page encodings when parsing legacy Excel formats on .NET.

Sources:

- .NET support policy: https://dotnet.microsoft.com/en-us/platform/support/policy
- ASP.NET Core Minimal API docs: https://learn.microsoft.com/en-us/aspnet/core/tutorials/min-web-api?view=aspnetcore-10.0
- ASP.NET Core file upload docs: https://learn.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads?view=aspnetcore-9.0
- Npgsql docs: https://www.npgsql.org/
- CsvHelper docs: https://joshclose.github.io/CsvHelper/
- ExcelDataReader docs: https://github.com/ExcelDataReader/ExcelDataReader
- Dapper docs/source: https://github.com/DapperLib/Dapper

## Database Decision

Use PostgreSQL from the start. Do not start with SQLite except as a possible isolated test fixture.

SQLite would be faster for a throwaway demo, but this product is mostly about trust boundaries: tenants, metadata, read-only execution, role restrictions, query timeouts, and auditability. Those are PostgreSQL-shaped requirements.

Initial physical layout:

- One application database.
- Platform metadata tables in the default application schema.
- Imported data tables named with a dataset prefix, for example `ds_01hx_customers`.
- A strict dataset/table/column catalog maps public logical names to physical table names.

Long-term physical layout:

- Separate schemas per tenant and dataset when operationally needed.
- Optional PostgreSQL row-level security for shared tables.
- Read-only execution role with only the grants required for selected imported tables.

PostgreSQL sources:

- Row security policies: https://www.postgresql.org/docs/current/ddl-rowsecurity.html
- GRANT privileges: https://www.postgresql.org/docs/15/sql-grant.html
- Client defaults and statement timeout: https://www.postgresql.org/docs/17/runtime-config-client.html

## LLM Decision

Use structured outputs for the query planner. The model should produce a strict JSON object that the backend can validate. The model should not receive credentials and should not directly access the database.

Planner output for the MVP may include generated SQL, but the product direction should move toward a constrained query plan that the backend compiles into SQL. That gives us a smaller validation surface than accepting arbitrary model-written SQL forever.

Source:

- OpenAI Structured Outputs: https://platform.openai.com/docs/guides/structured-outputs

## SQL Validation Decision

Treat generated SQL as hostile.

MVP validator must reject:

- multiple statements
- non-SELECT statements
- comments
- semicolons
- blocked keywords such as `insert`, `update`, `delete`, `drop`, `alter`, `truncate`, `create`, `grant`, `revoke`, `copy`, `execute`, `call`
- references to physical tables outside the selected dataset

Public preview should add parser-backed validation. A PostgreSQL AST parser or a constrained query-plan compiler is preferable to growing regex rules. For .NET, the more robust long-term path is to avoid arbitrary SQL and compile a limited internal query plan.

