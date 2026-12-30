# FulboUY Project Overview

## Purpose

FulboUY is a .NET 10 and React application for organizing amateur football matches. It supports player registration, match participation, team balancing, cost sharing, payment confirmation, and an administrator-managed product catalog.

## Architecture

The backend follows a four-layer Clean Architecture:

- `FulboUY.Domain`: entities and domain types without infrastructure dependencies.
- `FulboUY.Application`: DTOs, service contracts, repository contracts, and business rules.
- `FulboUY.Infrastructure`: Entity Framework Core, SQL Server persistence, repositories, and migrations.
- `FulboUY.API`: HTTP controllers, API request/response DTOs, authentication, authorization, and dependency injection.

The React client is under `client/`. Backend unit tests are under `tests/FulboUY.Application.Tests/` and `tests/FulboUY.API.Tests/`.

## Current State

Implemented backend features:

- JWT authentication and Admin/Player roles
- Player profiles
- Matches with an organizer, who can also remove participants
- Invite links: guests join with only a name
- Team balancing by level, and swaps between teams
- Cost split; confirming and undoing payments
- Product CRUD / US15

Product CRUD is backend-only. Admin Management has not started and is outside the MVP. The React client covers the whole match journey. The app is deployed on Azure for a pilot that has not started: see [the deployment](21-azure-deployment.md) and [the roadmap](11-roadmap.md).

## Verification Baseline

- SDK pinned to .NET `10.0.301` or later 10.0 by `global.json`.
- Backend build passes.
- Backend tests: 208 passed, 0 failed, 0 skipped (2026-12-30).
- End-to-end tests: 21 passed on a local SQL Server (2026-12-30). See `docs/09_TEST_STRATEGY.md`.
- CI builds and tests the backend and the client on every pull request.
- Docker Compose was verified on 2026-12-22 with .NET 10, for local use only.

See [API Spec](08_API_SPEC.md), [Test Strategy](09_TEST_STRATEGY.md), and the [deployment record](21-azure-deployment.md). The root [HANDOFF](../HANDOFF.md) is from July 2026 and is kept as history.
