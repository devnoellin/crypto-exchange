# Crypto Exchange — Agent Instructions

Inherits the global engineering constitution from `side-project-factory`. Only project-specific rules and invariants are listed below.

## Stack & Layout

- **Monorepo**: `frontend/` (Vue 3 + TypeScript + Pinia + Tailwind + Lightweight Charts + SignalR) + `backend/` (.NET 10 Clean Vertical DDD + EF Core + PostgreSQL 16 + SignalR).
- **Specs & Contracts**: `docs/SPEC.md` (Capability Map), `docs/DECISIONS.md`, `docs/contracts/{api-contract,realtime-events,design-tokens}.md`.

## Module & Boundary Rules

- **Frontend Modules**: Capability-first under `frontend/src/modules/<capability>/` or two-level `frontend/src/modules/<domain>/<capability>/` (zero `*Module` suffixes, zero UI-container directory names, max 1 Store per capability).
- **Shared UI**: Stateless controls under `frontend/src/components/<controlType>/` with direct `.vue` / `.types.ts` imports and zero `index.ts` barrels; no imports from `@/modules/**`, router, http, toast, or mocks.
- **Strict Frontend Layers**: Pure-state `use*Store.ts` (`ref`/`reactive`/`computed` only, zero functions or side effects); zero Vue lifecycle hooks in `use*Action.ts`; declarative views only; unit tests centralized in `frontend/tests/`.
- **Backend Layers**: `Api -> Application -> Domain` and `Infrastructure -> Application -> Domain`; vertical `Features/*` + `Ports/`, one public type per file, tests in `backend/tests/` (`CryptoExchange.Domain.Tests`).

## Domain Invariants

- **Precision**: Use `decimal` (`numeric(28,8)`) for all prices, quantities, fees, and balances; never `float` or `double`.
- **Concurrency & Idempotency**: Lock affected `wallet_balances` in fixed ascending `(AccountId, Asset)` order via `SELECT ... FOR UPDATE`, enforce EF Core optimistic concurrency (`Version`), guard order placement with `ClientOrderId` idempotency, and serialize matching per symbol.
- **Commit-Before-Broadcast**: Emit SignalR events (`MarketHub`) only after PostgreSQL transaction commit succeeds.
- **Auth & Mock Isolation**: In-memory `AccessToken` + `HttpOnly` `SameSite=Lax` refresh cookie (`vx_rt`) — zero `localStorage`/`sessionStorage` auth tokens; `frontend/src/mocks/` is DEV-only (`import.meta.env.DEV && __APP_ENABLE_MOCK__`) and strictly excluded from production builds.

## Verification Commands

- Full DoD gate: `npm run verify`
- Frontend + guardrails: `npm run verify:frontend`
- Backend tests: `dotnet test backend/CryptoExchange.sln`

## Commit & Forbidden Terms

- Commit types: `[Feature|Fix|Docs|Test|Chore]` in Taiwan Traditional Chinese (`<verb><concise description>`), enforced by `.husky/commit-msg`.
- Forbidden copy & identifiers are centrally maintained in `side-project-factory`'s shared `rules/forbidden-terms.json` and checked by `scripts/verify-guardrails.mjs`.
