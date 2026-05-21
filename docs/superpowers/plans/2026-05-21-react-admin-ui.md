# React Admin UI Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a conservative React admin UI for uploading CSV datasets, previewing imported rows/schema, and asking the server-side PromptDbApi planner from one single-page app.

**Architecture:** A Vite + React + TypeScript client lives in `src/PromptDbApi/ClientApp` and builds into `src/PromptDbApi/wwwroot`. ASP.NET Core serves static files at `/` and continues to expose API endpoints under `/api`.

**Tech Stack:** React 19, Vite 8, TypeScript, Bootstrap 5, ASP.NET Core Minimal API, PostgreSQL.

---

## File Structure

- `src/PromptDbApi/ClientApp/package.json`: frontend scripts and pinned direct dependencies.
- `src/PromptDbApi/ClientApp/vite.config.ts`: builds React output to `../wwwroot`.
- `src/PromptDbApi/ClientApp/src/api.ts`: typed API calls.
- `src/PromptDbApi/ClientApp/src/types.ts`: frontend DTO types matching backend contracts.
- `src/PromptDbApi/ClientApp/src/App.tsx`: app shell and workflow state.
- `src/PromptDbApi/ClientApp/src/components/*.tsx`: focused UI sections.
- `src/PromptDbApi/ClientApp/src/styles.css`: design tokens and custom layout.
- `src/PromptDbApi/wwwroot/`: generated production assets.
- `src/PromptDbApi/Endpoints/DatasetEndpoints.cs`: add row preview endpoint.
- `tests/PromptDbApi.Tests/DatasetPreviewEndpointTests.cs`: backend preview endpoint coverage.
- `tests/PromptDbApi.Tests/StaticFrontendTests.cs`: verifies `/` serves the React app.

## Tasks

- [ ] Add failing backend test for dataset row preview endpoint.
- [ ] Implement row preview query endpoint with tenant ownership and bounded row limit.
- [ ] Add failing backend test that `/` serves the frontend shell.
- [ ] Configure ASP.NET static file serving and SPA fallback.
- [ ] Create React/Vite project files manually to avoid executing scaffold generators.
- [ ] Install minimal npm dependencies with lockfile.
- [ ] Build React shell with header, collapsible sidebar, upload, dataset, ask, and activity views.
- [ ] Wire upload, detail, preview, and ask API calls.
- [ ] Build production assets into `wwwroot`.
- [ ] Run `npm audit`.
- [ ] Run `npm audit signatures`.
- [ ] Run `npm run build`.
- [ ] Run `dotnet test`.
- [ ] Start local app and run browser/Playwright rendered QA for desktop and mobile.
- [ ] Commit working UI slice.

## Security Checks

Use:

```powershell
npm audit
npm audit signatures
```

The direct dependency list must remain small. Do not add new packages unless the app cannot function without them.

