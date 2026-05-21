# React Admin UI Design

## Goal

Build a conservative, multi-user-ready React admin surface for PromptDbApi. The UI should let users upload CSV files, inspect the imported tabular data and schema, ask the server-side LLM planner questions, and review the generated SQL/results from a single app shell.

## Visual Reference

Concept image: `docs/ui-concept-promptdbapi.png`

The implementation should follow the concept direction:

- SaaS operations console, not landing page.
- Light/dark gray neutral palette.
- Compact header with `PromptDbApi` branding.
- Collapsible left sidebar that shifts from text labels to icon-only navigation.
- Dense tables and panels.
- Small border radii, quiet borders, and restrained shadows.
- Muted blue/cyan accent only for selected/active states.
- No CDN assets, no decorative background blobs, no marketing hero, no purple-heavy styling.

## Architecture

Use React + Vite + TypeScript in `src/PromptDbApi/ClientApp`. The Vite production build outputs static assets into `src/PromptDbApi/wwwroot`, and ASP.NET Core serves those files at `/`.

The backend remains the owner of all data and execution:

- Upload calls `POST /api/datasets/upload`.
- Dataset detail calls `GET /api/datasets/{datasetId}`.
- Row preview calls a new `GET /api/datasets/{datasetId}/tables/{tableId}/rows`.
- Ask calls `POST /api/datasets/{datasetId}/ask`.

## Dependency Policy

Keep dependency surface intentionally small:

- Runtime: `react`, `react-dom`, `bootstrap`.
- Development: `vite`, `@vitejs/plugin-react`, `typescript`, `@types/react`, `@types/react-dom`.

Do not use CDN links. Do not add `react-bootstrap`, charting libraries, icon packages, routers, state libraries, query libraries, or component libraries for this slice.

Security checks:

- Install with npm and generate `package-lock.json`.
- Run `npm audit`.
- Run `npm audit signatures`.
- Keep direct dependencies pinned in `package-lock.json`.

## UI Structure

The app has one route and four hidden/unhidden views:

- Upload: file input/drop surface and import response.
- Dataset: schema table and row preview table.
- Ask: prompt textarea, read-only mode controls, answer, SQL, warnings, result rows.
- Activity: client-side activity timeline for uploads, previews, asks, and errors.

The sidebar controls the active view. It supports an expanded mode with text and a collapsed mode with icons plus short tooltips/titles. Transitions are subtle and should not shift the main content unpredictably.

## State Model

Use simple React state:

- `activeView`
- `sidebarCollapsed`
- `selectedDataset`
- `previewRows`
- `askResponse`
- `isUploading`
- `isAsking`
- `activity`
- `error`

No global state library is needed.

## Error Handling

Show user-visible failures inside a compact alert region:

- upload failure
- dataset detail failure
- preview failure
- ask rejection
- network failure

Rejected write prompts should render as controlled errors, not crashes.

## Accessibility And Responsiveness

- Keyboard-accessible buttons and form controls.
- Visible focus states.
- Sidebar collapses into top/compact behavior on small screens.
- Tables remain usable through horizontal scrolling instead of layout overflow.
- Text must not overlap controls at desktop or mobile widths.

## Acceptance Criteria

- `/` renders the React app, not `/health`.
- User can upload CSV from the browser.
- Imported dataset schema appears.
- Imported row preview appears.
- User can ask a prompt.
- Ask response shows answer, SQL, warnings, and rows.
- Sidebar collapse/expand works.
- No CDN links exist in the rendered app.
- `npm audit` passes.
- `npm audit signatures` is run and documented.
- `dotnet test` passes.
- Production React build succeeds.

