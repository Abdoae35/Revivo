# Project History

## Current state

The mobile Figma design has eight pages, 51 feature-screen designs, an Arabic specimen, a reusable design system, and 43 prototype frames with 88 verified main journey links. `docs/MOBILE_DESIGN_HANDOFF.md` covers the design. The source-verified Flutter/backend package now consists of `docs/REVIVO_FLUTTER_BACKEND_HANDOFF.md`, `docs/REVIVO_API_ENDPOINT_INDEX.md`, `docs/REVIVO_FLUTTER_IMPLEMENTATION_CHECKLIST.md`, and `docs/REVIVO_BACKEND_GAPS.md`. Backend functionality is unchanged.

The current checkout is `master`, tracking `origin/master`, with vehicle sharing included in commit `f72e91e`. The public README and Mermaid ERD document the implemented backend and latest EF Core snapshot. Prior history records 71/71 passing default tests; no tests or SQL migration-state check were run for the current documentation task. SQL integration tests remain opt-in and need a reachable configured SQL Server.

## Operations

### 2026-11-18 — Create self-contained Flutter/backend handoff

- Audited all 39 mapped business endpoints, Program.cs, DTOs, domain calculators, infrastructure services, EF configurations/migrations, Identity/JWT, tests, the design handoff, and the single Postman collection. Wrote the four documentation files listed in Current state; no application code or database was changed.
- Compared method/path pairs from endpoint modules with the index (39/39 exact) and Postman (all mapped routes covered among 101 collection requests). Parsed all handoff JSON examples. Documented per-route ownership, inputs, outputs, status codes, UI triggers, full flows, gaps and schema relationships.
- Started the API in Development using disposable configuration and fetched actual OpenAPI 3.1.1 metadata. It contains 39 operations but no response JSON schemas, and labels every response `200` despite actual 201/204 responses. Did not ship a misleading `docs/openapi/revivo-openapi.json`; explicit backend response metadata is needed first. Stopped the local app afterward.
- Limitations: no business endpoint HTTP integration run, SQL migration-state query, or test suite during this documentation-only task; framework-generated binding error bodies remain unverified. No commit or push requested or performed.

### 2026-11-16 — Build the editable Revivo mobile design and prototype

- Resumed the same new Figma file after the earlier tool restriction was resolved. Built all eight requested pages without reading or changing the older design.
- Created light/dark variable foundations, six typography styles, an elevation style, 27 main components, four variant sets, editable mobile screens, loading/error/empty states, an Arabic specimen, and a dedicated prototype canvas. Generated one illustrative Corolla image using Figma AI credits and labeled it in the design.
- Connected the registration, Corolla onboarding, oil-change recording, 10,000 km interval, odometer update, spending, warranty, and sharing workflows. Verified 88 main links and 193 interactive nodes from saved reactions. Shared history and spending have separate read-only destinations.
- Reviewed representative rendered screens and audited all pages for editable layers, fonts, and image use. Corrected content-height clipping and sample expense/date inconsistencies. Checked six key color pairs, all above 4.5:1 contrast.
- A rejected self-navigation reaction rolled back its script; links were reapplied and verified. The overlay-position setter is read-only, so the supported mileage overlay is centered. Prototype input and data remain scripted; user testing, full accessibility validation, and Arabic localization review have not been performed.
- Updated `docs/MOBILE_DESIGN_HANDOFF.md`, `AGENTS.md`, and this history. No application changes, build, tests, commit, or push were performed for the design-only task.

### 2026-11-16 — Audit mobile UX requirements and create new Figma file

- Inspected current routes, DTOs, authentication, maintenance/warranty/mileage calculators, sharing checks, notification service, and Postman feature folders.
- Created `Revivo — Mobile App | Complete UI/UX` at https://www.figma.com/design/YpH0vEGvFiVez3qJrFoZIh and opened a Figma work session. Did not inspect or modify the older design.
- Library discovery completed. The first read-only `use_figma` call failed with `MCP tool call requires approval, but approval policy is never`; no canvas content, design system, or prototype was created. Resume in the same file when the tool is permitted.
- Added `docs/MOBILE_DESIGN_HANDOFF.md` with screen/API mapping, proposed navigation, save behavior, backend gaps, and explicit incomplete-delivery status; refreshed `AGENTS.md` and this history. No application code changed.
- No build or tests run for this design investigation. No commit or push requested or performed. Remaining work is the actual editable design, prototype, and visual/accessibility validation.

### 2026-11-15 — Document the completed backend and database schema

- Audited the solution projects, entities, EF Core snapshot and migrations, API route mappings, authorization, tests, and the single Postman collection. The latest migration is `20261115145958_AddVehicleShares`; no migration or application code was changed.
- Created root `README.md` with verified feature, architecture, API, setup, security, testing, Postman, and project-status sections. Its 39 documented routes match the 39 mapped routes.
- Created `docs/DATABASE_ERD.md` and standalone `docs/erd.mmd` with 18 EF-mapped tables (11 application, 7 Identity) and 19 foreign-key relationships. The Markdown and standalone Mermaid diagrams are identical. The ERD distinguishes user GUID fields without database foreign keys from actual Identity references.
- Refreshed this history and the bounded `AGENTS.md` handoff, replacing stale uncommitted feature-branch status.
- Verification: `dotnet build Revivo.slnx --no-restore -m:1 -nr:false` succeeded with zero warnings and errors; `dotnet test Revivo.slnx --no-build --no-restore -m:1 -nr:false` passed 71/71. The standard restore stalled while resolving packages in the restricted environment; a local-cache restore was also attempted. SQL integration tests were not run in this documentation pass.
- Git: the documentation work was performed on the checked-out `master` branch without switching or merging branches; commit and push status is recorded in the final report.

### 2026-11-15 — Implement vehicle sharing and access management

- Added `VehicleShare` with Pending, Accepted, and Rejected states; EF configuration and additive migration `20261115145958_AddVehicleShares` add vehicle/user foreign keys and a filtered unique index preventing duplicate pending or accepted shares.
- Added owner invitation, share listing and revocation; invited-user inbox, accept and reject; and accepted shared-vehicle listing. Email is used to find a registered user, with no email delivery. User identity for authorization comes from JWT claims.
- Centralized accepted-share read checks in `VehicleAccess` and applied them to vehicle detail, maintenance history, periodic status, warranty reads, odometer history, alerts, and statistics. Existing writes remain owner-only. Added workflow and permission documentation in `docs/VEHICLE_SHARING.md`.
- Updated the existing Postman collection with 20 sharing workflow and denial requests, validation scripts, and sample responses. No real credentials were added.
- Verification: restored all projects from the local NuGet cache after the default sandboxed restore stalled; `dotnet build Revivo.slnx --no-restore -m:1 -nr:false` succeeded with no warnings/errors; default tests passed 71/71; SQL-enabled tests passed 71/71 using `dotnet test ... -e REVIVO_SQL_INTEGRATION=1`. EF applied the migration. The SQL fixture rolled back its user, vehicle, maintenance, and share records.
- The first SQL-enabled test exposed an EF translation error in invitation sorting; sorting was moved before DTO projection and the full SQL-enabled suite passed on rerun. The environment-prefixed test command was denied a local socket by the sandbox; the supported `dotnet test -e` option ran successfully.
- Commit/push: `git add` succeeded, but `git commit -m "Add vehicle share model and persistence service"` failed with `Unable to create '/Users/macbookpro/Revivo/.git/index.lock': Operation not permitted`. The session approval policy does not allow escalation. No commit was created or pushed.
- Remaining work: commit and push the feature on `feature/vehicle-sharing` once Git index writes are available.

### 2026-11-15 — Implement statistics and expenses

- Added pure `MileageAnalyticsCalculator` in Domain. It linearly interpolates between UTC readings, never extrapolates beyond the first or last reading, marks estimated and unavailable periods, and marks the last covered month/year as partial. Annual distance is calculated directly at period boundaries to avoid summing rounded chart values.
- Added pure `ExpenseAnalyticsCalculator` and statistics contracts in Application. Expenses use maintenance dates and decimal EGP costs; annual responses include 12 months, category totals, five largest records, and operation count.
- Added `StatisticsService` in Infrastructure and three JWT-protected routes in API: `/api/vehicles/{vehicleId}/statistics/overview`, `/mileage`, and `/expenses`. All queries filter by authenticated vehicle owner. No database tables or migrations were added.
- Added nine requests and response scripts in the existing Postman collection under Statistics & Expenses. Added calculation, endpoint, and SQL integration tests; the SQL fixture inserts temporary data inside a transaction and rolls it back. Corrected the existing notification SQL test's environment gate because its dynamic skip was reported as a failure by this xUnit runner.
- Verification: `dotnet restore Revivo.slnx` succeeded; `dotnet build Revivo.slnx --no-restore -m:1 -nr:false` succeeded with zero warnings/errors; default `dotnet test Revivo.slnx --no-restore -m:1 -nr:false` passed 67/67; SQL-enabled `REVIVO_SQL_INTEGRATION=1 dotnet test Revivo.Api.Tests/Revivo.Api.Tests.csproj --no-build --no-restore -m:1 -nr:false` passed 67/67. The SQL fixture caught a 0.02 km annual rounding error, which was corrected before the passing rerun. `git diff --check` passed.
- The sandbox denied the SQL test runner's local socket; unrestricted execution passed. No persistent fixture data was left in SQL Server.
- Commit/push: pure analytics `f1a17ed` and API/Postman `a42a70b` pushed to `origin/feature/statistics-expenses`; this status update is documented in a follow-up commit.
- Remaining work: none for the requested API. A Flutter dashboard can consume the current endpoints.

### 2026-11-15 — Implement notification settings and alerts

- Added `NotificationSettings` domain rules, application contracts and alert selection, EF mapping, service, and migration `20261115135625_AddNotificationSettings`. A unique index enforces one row per user and vehicle; GET supplies defaults without inserting a row.
- Added JWT-protected GET/PUT `/api/vehicles/{vehicleId}/notification-settings` and GET `/api/vehicles/{vehicleId}/alerts`. The alert service reuses periodic maintenance and warranty services and respects enabled preferences.
- Added nine requests with response scripts under Notification Settings & Alerts in the existing `postman/Revivo.postman_collection.json`.
- Added domain, EF mapping, endpoint, alert selection, and opt-in SQL integration tests. The SQL test writes a temporary vehicle and settings inside a transaction and rolls it back.
- Verification: `dotnet restore Revivo.slnx` succeeded; `dotnet build Revivo.slnx --no-restore` succeeded with no warnings or errors; `REVIVO_SQL_INTEGRATION=1 dotnet test Revivo.Api.Tests/Revivo.Api.Tests.csproj --no-restore -m:1 -nr:false` passed 54/54 with no skips. EF applied the additive migration and listed all nine migrations as applied. `git diff --check` passed.
- A draft integration test first failed to compile because this xUnit version lacks `Assert.Skip`; it was corrected. The sandboxed test runner was denied a local socket; the same test command passed with unrestricted execution.
- Commit/push: implementation committed as `0ff666b` and pushed to `origin/feature/notifications`; this history status update is documented in a follow-up commit.
- Remaining work: none for settings and alert retrieval. Push delivery awaits the separate Flutter/Firebase feature.

### 2026-11-15 — Implement mileage tracking

- Added `OdometerReading` domain entity, application contracts, EF mapping, service, and migration `20261115132509_AddOdometerReadings`; the service updates vehicle mileage and inserts a reading in one transaction with a conditional update that rejects decreases.
- Added authenticated POST `/api/vehicles/{vehicleId}/odometer` and paginated GET `/api/vehicles/{vehicleId}/odometer/history`. Existing periodic maintenance endpoints read current mileage and use the existing calculator, so they reflect committed updates.
- Added the seven requested requests and response scripts to the existing `postman/Revivo.postman_collection.json` under Mileage Tracking. Added endpoint, domain, mapping, and calculator tests in `Revivo.Api.Tests/OdometerTests.cs`.
- Verification: `dotnet restore Revivo.slnx` succeeded; `dotnet build Revivo.slnx --no-restore` succeeded with no warnings or errors; `dotnet test Revivo.slnx --no-restore` passed 50/50 tests; `git diff --check` passed. SQL Server integration and data persistence were not tested.
- Database application: `dotnet ef database update --project Revivo.Infrastructure --startup-project Revivo.Api --no-build` failed both in the sandbox and with unrestricted network access: SQL Server connection refused (error 10061). No database reset or data removal was attempted.
- Commit/push: implementation committed as `dc0e7ac` and pushed to `origin/feature/mileage-notifications`; this history status update is documented in a follow-up commit.
- Remaining work: apply the migration and run SQL Server integration checks when the configured server is reachable.

### 2026-11-15 — Remove the tast skill from the application repo

- Removed `.agents/skills/design-taste-frontend/` and its entry from `skills-lock.json`.
- Removed the skill-specific usage instructions from `docs/PRODUCT_REQUIREMENTS.md`; retained its visual design direction as ordinary product guidance.
- Updated `AGENTS.md` with the current handoff.
- The initial sandboxed directory removal was denied by file permissions; the requested removal completed after filesystem escalation.
- Verification: searched for active skill references (only this history and the handoff mention the removed skill), reviewed Git status, and ran `git diff --check` successfully. No tests were run because this change only removes documentation and skill assets.
- Commit/push: not performed.
- Remaining work: none.
