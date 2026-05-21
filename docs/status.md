# Project Status

Date: 2026-05-21

## Completed

- Repository initialized.
- Product roadmap, research decisions, design spec, security model, and implementation plan written.
- .NET 10 ASP.NET Core Minimal API scaffolded.
- xUnit test project scaffolded.
- PostgreSQL Docker Compose added and verified.
- `/health` endpoint implemented.
- Core DTOs and metadata models implemented.
- Identifier normalization implemented.
- Schema inference implemented for text, integer, decimal, boolean, timestamp, and nullable values.
- Metadata database initializer implemented.
- Dataset catalog persistence implemented.
- CSV importer implemented against real PostgreSQL tables.
- Dataset upload endpoint implemented.
- Dataset detail endpoint implemented.
- Conservative SELECT-only SQL validator implemented.
- Bounded query executor implemented.
- Deterministic planner implemented for top-spender/top-amount demo questions.
- Ask endpoint implemented.
- Prompt and query audit logging implemented for accepted and rejected asks.
- React/Vite admin UI implemented and served from `/`.
- Local Bootstrap styling bundled through Vite with no CDN links.
- Dataset row preview endpoint implemented.
- Browser UI supports upload, schema review, row preview, ask, generated SQL, result rows, activity, and collapsible sidebar.

## Verified

- `dotnet test` passes with 25 tests.
- `dotnet test` passes with 27 tests after the React UI and row preview endpoint.
- `npm audit` reports 0 vulnerabilities.
- `npm audit signatures` verifies registry signatures for all installed npm packages and provenance attestations where present.
- `npm run build` succeeds and emits static assets to `src/PromptDbApi/wwwroot`.
- Local API smoke test passed on `http://localhost:5000`.
- CSV upload returned a dataset ID.
- Ask endpoint returned rows, SQL, warnings, confidence, and a natural-language summary.
- Write-intent ask returned `400 Bad Request`.
- Rendered UI QA passed in Microsoft Edge headless for desktop and mobile screenshots.
- Edge DevTools Protocol interaction test typed a prompt, clicked Ask, and verified rendered answer/SQL/rows.

## Current Limitations

- Planner is deterministic/offline, not yet OpenAI-backed.
- Only CSV upload is supported.
- No authentication yet.
- Tenant model is header/default based for local development.
- SQL validation is conservative string/regex validation, not parser-backed.
- The UI is local/developer-preview quality; authentication and multi-tenant account switching are not implemented yet.
- No hosted deployment yet.

## Next Stage

Build the private-alpha slice:

1. Add query/audit log read endpoint.
2. Add simple admin UI.
3. Add OpenAI structured-output planner behind configuration.
4. Add JSON array importer.
5. Add stronger tenant/auth story.
6. Add deployment docs and hosted environment.
