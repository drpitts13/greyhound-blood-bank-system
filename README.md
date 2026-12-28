# HemoCore

An original, safety-critical Blood Bank Laboratory Information System built on C# / .NET, SQL Server, and EF Core, using a layered, API-first architecture. Accuracy, traceability, auditability, and workflow controls are prioritized over development speed.

## Regulatory status

This product is a **hospital transfusion-service LIS** (patients, specimens, compatibility, issue, transfusion). It is **not** a blood-collection establishment and does not implement donor eligibility under 21 CFR 630/640. Software cannot be AABB- or FDA-certified by code alone. A licensed facility still needs SOPs, user-facility BECS validation, and — if the product is marketed as a BECS — 510(k) clearance. ISBT 128 product/ABO tables require an ICCBBA license before clinical use. Do not treat this repository as an AABB or FDA certification claim.

This repository is being built in phases. See [`docs/`](docs/) for the full design:
[architecture](docs/architecture.md), [data model](docs/erd.md), [workflows](docs/workflows.md),
[safety rules](docs/safety-rules.md), [HL7](docs/hl7-design.md), [printing & billing](docs/printing-billing.md),
[validation plan](docs/validation-plan.md), [traceability matrix](docs/traceability-matrix.md), [risk register](docs/risk-register.md).

## Status

- Phase 0 — Architecture and planning: complete (`docs/`).
- Phase 1 — Foundation: complete (solution, core entities, DbContext, audit pipeline, initial migration, seed data, tests).
- Phase 2 — Inventory: complete (intake, search, guarded status transitions, location transfers, expiration sweep, discard workflow, append-only status history).
- Phase 3 — Patient / specimen / results: complete (specimen accessioning + rejection with computed expiry, versioned result entry/verification/correction, append-only ABO/Rh blood-type history with delta check, append-only antibody history, manual ABO/Rh override as an audited dangerous action).
- Phase 4 — Compatibility & issuing: complete (ABO/Rh compatibility matrix by component class, serologic + electronic crossmatch with eligibility gating, allocation/reservation, the full issue gate, standard + emergency-release issue with authorized overrides, return-to-inventory with reissue evaluation, transfusion documentation; every state change guarded, history-tracked, and audited).
- Phase 5 — HL7 interface: complete (original in-house v2.x parser/generator that honors message-declared encoding characters, safe location-path accessors, escape/unescape, MLLP framing; inbound ADT demographics upsert and ORM/OML order creation through the same audited use cases; ACK/NAK with `AA`/`AE`/`AR`; persisted message log with parsed status and error queue; control-id + business-key idempotency; message replay; outbound ORU builder for verified results; optional, config-gated MLLP TCP listener).
- Phase 6 — Printing: complete (isolated printing layer with a renderer-agnostic `LabelDocument`, `ILabelRenderer` behind which a `ZplLabelRenderer` — ZPL II with `^FH` hex-escaping of control characters — and a `PreviewLabelRenderer` proof renderer sit; standard specimen-label and compatibility-tag/P-tag templates selected by `TemplateCode`; a `PrintService` that assembles the data model from audited domain records, renders, and records every print to `PrintJobs` with payload + rendered output; reprint as a reason-gated dangerous action that emits a `Reprint` audit event).
- Phase 7 — Billing: complete (event-driven charge capture isolated from clinical decisions: data-driven `ChargeCodes` + `ChargeRules` plus `TestServiceBillings` / `ProductBillings` catalogs map triggers — `TestVerified`, `UnitIssued` — to charges; a `BillingService` translates committed clinical actions into `BillingEvents` with a deterministic, unique `DedupeKey` so a repeated trigger can never double-charge; capture is wired into the verify-result and issue endpoints so a blocked/failed action never bills; a review queue with `Pending -> Reviewed -> Exported` flow plus reason-gated, audited `Cancelled`; capture also queues a standard outbound DFT^P03 with billing code and no price).
- Phase ISBT 128 — Blood-component identification & workflow: complete (normalization pipeline, scan session, expanded inventory state machine, versioned lookup/rules tables, identity correction, docs in `docs/isbt128-module.md`). Not a certification claim.
- Phase 8 — Security & validation: complete (identity model — `Users`/`Roles`/`Permissions`/`RolePermissions`/`UserRoles` — with a stable permission-code catalog and seeded roles `Administrator`/`Supervisor`/`Technologist`/`ReadOnly`; permission-based, default-deny authorization enforced at the API boundary via a `RequirePermission` endpoint filter and a pure `PermissionPolicy` so the same decision applies to every HTTP caller; request-scoped, header-based current-user resolution that still falls back to the system account for startup/seed; append-only `ElectronicSignatures` with a `SignatureService`, and an issue-override path gated on reason + a valid, owner-bound electronic signature; per-workflow validation scripts in `docs/validation-scripts.md`).
- Phase 9 — Product modification: complete (admin-configured `ModificationRules` catalog mapping source product + modification type — divide/pool/irradiate/thaw/volume-reduction/leukoreduction — to a target product with an expiration offset code such as `24H`/`5D`; a unified `BloodProductModificationService` execution path that guards eligibility, retires source unit(s) to the terminal `Modified` status, creates result unit(s) in `Quarantine` with capped expiration (`min(PerformedUtc + offset, earliest source expiry)`), links everything via `UnitModification`/`UnitModificationUnit`, and audits every modification; a clinical UI to perform modifications and an admin UI to manage the rules catalog).

## Tech stack

- .NET 10 (LTS) — note: the design docs reference .NET 8; .NET 10 is used because it is the installed LTS SDK and the "LTS for a regulated system" rationale still holds.
- SQL Server (runtime) with EF Core 10 code-first migrations.
- xUnit tests. Integration tests run against in-memory SQLite so they execute anywhere; SQL Server is the deployment/CI target.

## Solution layout

```
src/
  BloodBankLIS.Domain          entities, value objects, enums, pure safety rules
  BloodBankLIS.Application      use-case orchestration, abstractions, DTOs, CRUD services
  BloodBankLIS.Infrastructure   EF Core DbContext, configs, migrations, repositories, audit pipeline, seed
  BloodBankLIS.Security         permission evaluation + electronic signatures (persistence-agnostic)
  BloodBankLIS.HL7              in-house v2.x parser/generator, ADT/ORM/ORU mapping, ACK/NAK, replay
  BloodBankLIS.Printing         ZPL + preview renderers, label/P-tag templates, audited PrintService
  BloodBankLIS.Api              ASP.NET Core Web API boundary + composition root
tests/
  BloodBankLIS.Domain.Tests        pure rule tests
  BloodBankLIS.Application.Tests   service orchestration tests (no infrastructure)
  BloodBankLIS.HL7.Tests           parser/encoding/ACK/MLLP/mapper tests
  BloodBankLIS.Printing.Tests      ZPL renderer + template tests
  BloodBankLIS.Integration.Tests   DbContext + audit pipeline tests (SQLite)
```

## Build and test

```bash
dotnet build
dotnet test
```

### Vulnerable packages

`scripts/check-vulnerable-packages.sh` fails when any project uses a NuGet package with a known security advisory, directly or through another package. CI runs it on every push to `main`, every pull request, and weekly, so advisories published later are caught too (`.github/workflows/vulnerable-packages.yml`). Run it locally:

```bash
bash scripts/check-vulnerable-packages.sh
```

## Run the API

The API reads the connection string `ConnectionStrings:BloodBankLIS` (defaults to SQL Server Express on `localhost\SQLEXPRESS02`). In Development it will apply migrations and seed demo data when a database is reachable (controlled by `Database:AutoMigrate`). Integration tests continue to use in-memory SQLite independently.

```bash
dotnet run --project src/BloodBankLIS.Api
```

Endpoints:
- Patients: `GET/POST/PUT /api/patients`
- Inventory: `GET /api/inventory/units` (search), `GET /api/inventory/units/{id}`, `GET /api/inventory/units/{id}/history`, `POST /api/inventory/units` (intake), `POST /api/inventory/units/{id}/release`, `POST /api/inventory/units/{id}/transfer`, `POST /api/inventory/units/{id}/discard`, `POST /api/inventory/expire-due`
- Product modification: `GET /api/inventory/units/{id}/eligible-modifications`, `GET /api/inventory/units/{id}/modifications` (history), `POST /api/inventory/units/{id}/modifications/divide`, `POST /api/inventory/modifications/pool`, `POST /api/inventory/units/{id}/modifications/apply` (irradiate/thaw/volume-reduce/leukoreduce)
- Admin: `GET/POST/PUT /api/admin/modification-rules`, `POST /api/admin/modification-rules/{id}/activate`, `POST /api/admin/modification-rules/{id}/deactivate` (plus analogous CRUD for `products`, `tests`, `blood-attributes`, `specimen-types`, `subtests`, `test-groupers`, `reflex-rules`, `isbt-product-codes`, `providers`, `exceptions`, `locations`, `hl7/endpoints`, `users`, `roles`)
- Specimens: `POST /api/specimens` (accession), `GET /api/specimens/{id}`, `POST /api/specimens/{id}/reject`, `GET /api/patients/{patientId}/specimens`
- Results: `POST /api/results` (enter), `POST /api/results/abo-rh`, `GET /api/results/{id}`, `POST /api/results/{id}/verify`, `POST /api/results/{id}/correct`, `GET /api/specimens/{id}/results`
- Immunohematology: `GET /api/patients/{patientId}/blood-type` (current), `GET /api/patients/{patientId}/blood-type/history`, `POST /api/patients/{patientId}/blood-type` (manual override), `GET /api/patients/{patientId}/antibodies`, `GET /api/patients/{patientId}/antibodies/history`, `POST /api/patients/{patientId}/antibodies`, `POST /api/antibodies/{id}/deactivate`
- Compatibility: `POST /api/crossmatches`, `POST /api/allocations`, `POST /api/allocations/{id}/release`
- Issuing: `POST /api/issues` (runs the full issue gate), `POST /api/issues/{id}/return`, `POST /api/issues/{id}/transfusion`
- HL7: `POST /api/hl7/inbound` (accepts a raw `text/plain` HL7 v2.x message, returns the ACK/NAK; `200` on `AA`, `422` on `AE`/`AR`), `GET /api/hl7/messages`, `GET /api/hl7/messages/{id}` (includes raw text), `POST /api/hl7/messages/{id}/replay`, `GET /api/hl7/errors`, `POST /api/hl7/outbound/results/{resultId}` (queue an ORU for a verified result)
- Printing: `POST /api/print/specimen-labels/{specimenId}`, `POST /api/print/compatibility-tags/{issueId}` (build the P-tag from the issue record), `POST /api/print/component-labels/{unitId}` (ISBT component label from the unit), `POST /api/print/jobs/{id}/reprint` (requires `{ reason }`), `GET /api/print/jobs`, `GET /api/print/jobs/{id}` (includes rendered output). Each accepts an optional `{ format, templateCode, targetPrinter }` body; `format` is `Zpl` (default) or `Preview`.
- Billing: `GET /api/billing/charges` (review queue), `POST /api/billing/charges/{id}/review`, `POST /api/billing/charges/{id}/cancel` (requires `{ reason }`), `POST /api/billing/charges/{id}/export`, `POST /api/billing/capture/result/{resultId}`, `POST /api/billing/capture/issue/{issueId}` (manual, idempotent recapture). Verifying a result and issuing a unit automatically capture charges after they commit.
- Signatures: `POST /api/signatures` records an electronic signature for the current user (`{ action, meaningOfSignature, contextType?, contextId?, reauthenticationSecret? }`) and returns its id. Password/PIN re-authentication is required when the account has a local secret.
- Audit: read-only `GET /api/audit-events?skip=&take=` (max take 1000; no purge)
- Lookback: `GET /api/lookback/{din}`, `POST /api/lookback/{din}/recall`, `GET /api/lookback/recipient?mrn=&patientId=` (recipient traceback)
- Reactions: `GET/PUT /api/reaction-investigations`
- Deviations: `GET/POST /api/deviations`
- Special requirements: `GET/POST /api/patients/{id}/special-requirements`

### Authorization

Authorization is permission-based and default-deny, enforced at the API boundary. Interactive callers sign in with `POST /api/auth/login` and send `Authorization: Bearer <session-token>` on subsequent requests. A self-asserted `X-User` header is not trusted unless `Auth:AllowLegacyIdentityHeader` is explicitly enabled for a test host (forced off in Production). Requests with no valid session get `401`; an authenticated user lacking the required permission gets `403`. A future facility IdP (OIDC/Windows/smartcard) can still sit in front; this LIS does not invent that integration. The permission catalog lives in `PermissionCodes`; seeded demo accounts are `admin` (Administrator), `supervisor`, `tech1` (Technologist), and `viewer` (ReadOnly).

Issue overrides additionally require an electronic signature: record one via `POST /api/signatures` with `action: "IssueOverride"`, then re-issue with the returned id in the `X-Esignature-Id` header. An override without a reason and a valid, owner-bound signature is rejected.

Safety-gated endpoints return `422 Unprocessable Entity` with `{ blocked, overridable, hardStops[], warnings[] }` when the issue/compatibility gate blocks an action; a Warning-only block is `overridable` via an authorized override (reason + authorizer + electronic signature).

Inbound MLLP TCP listeners start automatically for each **enabled** inbound MLLP interface in Admin → Interface Setup (API process, all interfaces / `0.0.0.0`). Restart the API after enabling or changing a port. Optionally force a fallback listener with `Hl7:Mllp:Enabled=true` (`Hl7:Mllp:Port`, default `2575`). The HTTP `POST /api/hl7/inbound` endpoint exercises the same processing pipeline without binding a socket. Messages must be MLLP-framed (`0x0B` … `0x1C 0x0D`).

## Desktop vs. shared-server hosting

The Web UI reads `DesktopHost:Mode` (`Desktop` by default, or `Server`).

- **Desktop** (the `scripts/desktop/Start-BloodBankLIS.ps1` shortcut, which also sets `DesktopHost:ShutdownOnExit=true`): one PC, one user. Closing the last browser tab or choosing **Exit** stops the Web UI and the background API.
- **Server**: one shared server for many workstations. The Web UI never stops itself when browser sessions close, never stops or starts the API process, and hides **Exit** (users only **Sign out**). Run the API and Web UI as long-lived services (IIS, Windows services, or containers) pointed at SQL Server.

To run in Server mode, set the environment variable `DesktopHost__Mode=Server` on the Web process, or put the `DesktopHost` section from `src/BloodBankLIS.Web/appsettings.Server.json` into that host's `appsettings.Production.json`. (Running the Web process with `ASPNETCORE_ENVIRONMENT=Server` also loads that file.) Leave `DesktopHost:ShutdownOnExit` unset on servers; it is ignored in Server mode.

## Database migrations

The EF Core CLI is pinned as a local tool (`dotnet-tools.json`).

```bash
# apply migrations to the configured database
dotnet ef database update --project src/BloodBankLIS.Infrastructure --startup-project src/BloodBankLIS.Infrastructure

# add a new migration
dotnet ef migrations add <Name> --project src/BloodBankLIS.Infrastructure --startup-project src/BloodBankLIS.Infrastructure --output-dir Persistence/Migrations
```

## Migrate from SQLite to SQL Server Express

Development previously used SQLite at `%LOCALAPPDATA%\BloodBankLIS\bloodbank.dev.db`. To copy that data into SQL Server Express:

1. Ensure the `MSSQL$SQLEXPRESS02` service is running.
2. Stop the API so the SQLite file is not locked.
3. Run the migrator:

```powershell
.\scripts\database\Migrate-SqliteToSqlServer.ps1
```

Or directly:

```bash
dotnet run --project src/BloodBankLIS.DbMigrator
```

The tool applies EF migrations to SQL Server, copies all tables in FK-safe order (preserving IDs, omitting `RowVersion`), and aborts if the target database already contains data.

4. Start the API — startup runs `MigrateAsync()` plus the idempotent seeder (which skips tables that already have rows).
5. Verify patients, inventory, and orders in the UI or with:

```sql
SELECT COUNT(*) FROM Patients;
SELECT COUNT(*) FROM BloodProducts;
SELECT COUNT(*) FROM Orders;
```

6. Optionally archive or delete `bloodbank.dev.db` after verifying SQL Server data.

**Schema only** (empty or missing SQLite file):

```powershell
$env:BLOODBANK_CONNECTION = "Server=localhost\SQLEXPRESS02;Database=BloodBankLIS;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
dotnet tool restore
dotnet ef database update --project src/BloodBankLIS.Infrastructure --startup-project src/BloodBankLIS.Infrastructure
```

## Install on a server

[docs/INSTALLATION.md](docs/INSTALLATION.md) covers the package, a first installation, updates with a trial on a restored copy, and going back.

## Health checks and logs

| Address | Healthy when |
|---|---|
| API `/health/live` | the program answers |
| API `/health/ready` | it can also read its database |
| Web `/health/live` | the site answers |
| Web `/health/ready` | the API and its database answer too |

They need no sign-in and return only `Healthy` or `Unhealthy`.

Outside Development, both programs write one JSON log line for each event. The API writes one line for each request: method, route pattern, status, time taken, user, and a request id, which is also in the `X-Request-Id` response header. Addresses and search text are left out because they can identify a patient.

## Tests

`dotnet test BloodBankLIS.slnx` runs everything except the browser tests. To run those too, on a computer with Microsoft Edge:

```powershell
$env:BLOODBANK_E2E = "1"; $env:BLOODBANK_E2E_BROWSER = "msedge"; dotnet test tests/BloodBankLIS.E2E.Tests
```

They start the API and the site on free ports with a temporary database. `.github/workflows/ci.yml` runs all of it on each pull request, and fails when a package has a known vulnerability.
