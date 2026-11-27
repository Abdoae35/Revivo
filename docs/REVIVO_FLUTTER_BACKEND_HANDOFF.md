# Revivo Flutter ↔ backend implementation handoff

**Source audit:** 18 November 2026. This guide describes the checked-in .NET 10 implementation, not a proposed API. It is portable: the source paths below identify provenance for future audits, but all mobile contracts needed to start implementation are reproduced here. The 39 mapped business routes are indexed below. `/openapi/v1.json` is a development-only framework route, discussed at the end.

## 1. Product and mobile journey

Revivo helps a vehicle owner keep a garage, record completed maintenance and cost, schedule the next service, check warranties, log odometer readings, inspect driving and expense statistics, receive in-app alert lists, and grant another registered user read-only vehicle access. The intended mobile navigation is Garage, Alerts, Account; within a vehicle, Overview, History, Insights, Warranty, and Sharing. A new owner registers, signs in, chooses make → model → year, creates a vehicle, records services, optionally configures schedules and warranties, and checks mileage and expenses. An invited person signs in, accepts an invitation, and reads the shared vehicle. Flutter composes several endpoint responses for dashboards; the backend owns identity, persistence, validation, access checks, and calculated maintenance/warranty/statistics states.

Available today: all routes in §3, including preferences and on-demand alerts. Flutter-only work: navigation, local theme/language, secure session persistence, local image placeholders, chart rendering and client aggregation of alerts across vehicles. Backend changes needed for password recovery, account editing, refresh tokens, uploads, stored photo attribution, read/dismiss alert state, scheduled reminders, push delivery and invitation email. The Figma design is a scripted prototype; its example data is not a live backend contract. The mobile design inventory is eight pages, 51 feature screens, an Arabic specimen and 43 prototype frames.

## 2. Architecture and wire conventions

Projects: `Revivo.Api` (Minimal API routes, JWT, middleware), `Revivo.Application` (interfaces, input and output records, alert/expense selection), `Revivo.Domain` (entities and pure due/warranty/mileage calculators), `Revivo.Infrastructure` (EF Core SQL Server, Identity, service implementations, Unsplash client, DI and migrations), `Revivo.Api.Tests` (endpoint, calculator and opt-in SQL integration tests). All target .NET 10. `Program.cs` adds OpenAPI, infrastructure, JWT bearer authentication and authorization; in Development it maps OpenAPI. Pipeline: HTTPS redirection → authentication → authorization → endpoint binder/handler → scoped service → EF Core/SQL Server or Unsplash → `IResult` JSON. No controller, role authorization policy or explicit `AddProblemDetails` middleware is configured. Identity uses `IdentityUser<Guid>` plus nullable `Name`; `UserManager` handles password hashing and validation. JWT signing key and SQL connection string must be supplied outside committed configuration. Unsplash uses `HttpClientFactory` and in-memory cache.

All JSON property names below are **camelCase** via ASP.NET Core web defaults. Dates are `YYYY-MM-DD` (`DateOnly`), times are JSON time strings (`TimeOnly`, e.g. `"09:00:00"`), timestamps are ISO 8601 offsets (`DateTimeOffset`), GUIDs are strings, decimals are JSON numbers, and enum-derived statuses are strings. Nullable DTO properties are serialized as explicit `null` under the default JSON options; no ignore-null option is configured. Use `Content-Type: application/json` for bodies and `Authorization: Bearer <access-token>` for protected routes. Absent/malformed mandatory query or body data can fail at ASP.NET Minimal API binding before handler validation; exact framework-generated body for those binding errors is **unverified**, so clients must tolerate non-JSON 400 responses.

Handler-produced validation uses HTTP 400 `application/problem+json` with fields `type`, `title`, `status`, and `errors` (field names in `errors` follow each handler's literal keys; some are PascalCase). ASP.NET may add `traceId`; do not depend on it. Example:

```json
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"One or more validation errors occurred.","status":400,"errors":{"mileageKm":["Mileage cannot be negative."]}}
```

`Results.Unauthorized()` is 401 with no handler JSON body; `Results.NotFound()` is 404 with no handler JSON body; `Results.NoContent()` is 204 with no body; `Results.BadRequest()` on two maintenance routes is bare 400. The authentication middleware's unauthenticated challenge is 401; its exact headers/body should be treated as framework behavior. Owner/read access failures are deliberately 404 to avoid exposing another user's resource. `409` responses are the `{ "message": "..." }` objects listed below. Endpoint errors not explicitly handled (SQL failures, network faults outside the image service) may return 5xx; no stable JSON error contract is defined.

## 3. Complete API reference

**Notation:** `V=/api/vehicles/{vehicleId}`. Every `id`, `vehicleId`, `modelId`, `itemId`, `recordId`, `shareId` path segment is a route-constrained integer; `/api/vehicles/shared` is a literal route. `A` = authenticated, `O` = owner only, `R` = owner or accepted share. `P` = public. `—` means no JSON request body. The response schema names are defined exhaustively in §4. Each row is one mapped endpoint; auth and permissions, request parameters, success status/body, error specifics and Flutter trigger are given together. Unless stated otherwise, an authenticated route may return 401, missing/inaccessible resource 404, and validation failure 400. No roles are required.

| # | Method and full route | Access | Request and validation | Success | Specific errors | Flutter use |
|---:|---|---|---|---|---|---|
| 1 | POST `/api/auth/register` | P | `RegisterInput`; trimmed name 1–100, valid trimmed email ≤256, nonempty password; Identity password rules additionally apply | 201 `{ "id": GUID }` | 400 `Name`, `Email`, `Password`; 409 duplicate email | Register submit; then show login, no token yet |
| 2 | POST `/api/auth/login` | P | `LoginInput`; valid trimmed email ≤256 and nonempty password | 200 `{ "accessToken": string }` | 400 `Credentials`; 401 bad/locked credentials | Login submit; securely store token |
| 3 | GET `/api/auth/me` | A | — | 200 `{ "id": GUID, "name": string|null, "email": string|null }` | 401 missing/invalid subject or deleted user | Bootstrap Account and owner identity |
| 4 | GET `/api/car-catalog/makes` | P | `search?` string, trimmed case-insensitive substring | 200 `CarMake[]` | — | Populate/search make picker |
| 5 | GET `/api/car-catalog/models` | P | `makeId` required positive integer; `search?` substring | 200 `CarModel[]` | 400 `makeId`; unknown make gives `[]` | Populate model picker after make |
| 6 | GET `/api/car-catalog/models/{modelId}/years` | P | positive model ID | 200 `int[]`, descending; missing/unknown bounds give `[]` | 400 `modelId` | Populate year picker |
| 7 | GET `/api/car-catalog/car-image` | P | `modelId` positive; `year` 1886..UTC current year+1 and model known range | 200 `CarImage` | 400 `modelId`/`year`; 404 unknown model | Vehicle image preview; retain attribution with image |
| 8 | POST `/api/vehicles` | A,O | `VehicleInput`; model exists, year 1886..UTC next year, mileage ≥0, nickname ≤100, imageUrl ≤2048 | 201 `Vehicle`, `Location: /api/vehicles/{id}` | 400 `CarModelId`, `Year`, `CurrentMileageKm`, `Nickname`, `ImageUrl` | Add Vehicle save; add to owned garage |
| 9 | GET `/api/vehicles` | A,O | — | 200 `Vehicle[]` owned, newest first | — | Owned Garage list |
| 10 | GET `/api/vehicles/{id}` | A,R | — | 200 `Vehicle` | 404 inaccessible/missing | Vehicle dashboard detail |
| 11 | PUT `/api/vehicles/{id}` | A,O | full `VehicleInput`; same create rules; mileage cannot be below highest maintenance mileage | 200 `Vehicle` | 400 including `CurrentMileageKm`; 404 | Edit vehicle, refresh dashboard |
| 12 | DELETE `/api/vehicles/{id}` | A,O | — | 204 | 404; 409 `Delete maintenance records before deleting this vehicle.` | Delete confirmation, remove from garage |
| 13 | GET `/api/vehicles/shared` | A, recipient | — | 200 `Vehicle[]` accepted shares | — | Shared Garage list |
| 14 | POST `V/shares` | A,O | `InviteInput`; valid registered email ≤256, cannot self-invite | 201 `VehicleShare` | 400 `email`; 404; 409 `An active invitation or share already exists.` | Sharing invite submit |
| 15 | GET `V/shares` | A,O | — | 200 `VehicleShare[]` pending/accepted | 404 | Sharing management |
| 16 | DELETE `V/shares/{shareId}` | A,O | positive IDs | 204 | 400 `vehicleId`/`shareId`; 404 | Revoke, remove access row |
| 17 | GET `/api/vehicle-invitations` | A, recipient | — | 200 `VehicleShare[]` pending only | — | Invitation inbox |
| 18 | POST `/api/vehicle-invitations/{shareId}/accept` | A, recipient | positive share ID; no body | 200 `VehicleShare` | 400 `shareId`; 404; 409 `Invitation is no longer pending.` | Accept, refetch shared garage |
| 19 | POST `/api/vehicle-invitations/{shareId}/reject` | A, recipient | positive share ID; no body | 200 `VehicleShare` | same as #18 | Reject, remove inbox card |
| 20 | POST `V/odometer` | A,O | `{ "mileageKm": int }` ≥ current mileage and ≥0 | 200 `OdometerUpdate` | 400 `mileageKm`; 404 | Check-in, refresh vehicle/status/statistics |
| 21 | GET `V/odometer/history` | A,R | `page?` ≥1 default 1; `pageSize?` 1..100 default 20 | 200 `OdometerHistory` | 400 `vehicleId`/`page`/`pageSize`; 404 | Paginated odometer history |
| 22 | POST `V/maintenance` | A,O | `MaintenanceInput`; see §5 | 201 `Maintenance`, `Location` detail | 400 field errors/date before vehicle year; 404 | Record service; save `itemId`, refresh mileage/history |
| 23 | GET `V/maintenance` | A,R | `page?` ≥1 default 1; `pageSize?` 1..100 default 20; page must avoid skip multiplication overflow | 200 `MaintenancePage` | 400; 404 | Paginated history |
| 24 | GET `V/maintenance/{id}` | A,R | positive IDs | 200 `Maintenance` | bare 400 for nonpositive IDs; 404 | Record detail |
| 25 | PUT `V/maintenance/{id}` | A,O | full `MaintenanceInput` | 200 `Maintenance` | 400; 404 | Edit record, refresh derived data |
| 26 | DELETE `V/maintenance/{id}` | A,O | positive IDs | 204 | bare 400; 404; 409 `Delete the warranty before deleting this maintenance record.` | Delete record after warranty removal |
| 27 | PUT `V/maintenance-items/{itemId}/schedule` | A,O | `ScheduleInput`; item must already have a record or schedule for this vehicle | 200 `MaintenanceStatus` | 400 intervals/thresholds; 404 | Save recurrence after record |
| 28 | GET `V/maintenance-status` | A,R | — | 200 `MaintenanceStatus[]` | 400 `vehicleId`; 404 | Schedule overview |
| 29 | GET `V/upcoming-maintenance` | A,R | — | 200 `MaintenanceStatus[]` due soon/overdue | 400 `vehicleId`; 404 | Upcoming timeline |
| 30 | PUT `V/maintenance/{recordId}/warranty` | A,O | `WarrantyInput`; record must belong to vehicle | 201 `Warranty` + `Location` if new; 200 `Warranty` if update | 400; 404 | Warranty form save |
| 31 | GET `V/warranties` | A,R | — | 200 `Warranty[]` by expiration | 400 `vehicleId`; 404 | Warranty list |
| 32 | GET `V/maintenance/{recordId}/warranty` | A,R | positive IDs | 200 `Warranty` | 400 `recordId`; 404 | Warranty detail |
| 33 | DELETE `V/maintenance/{recordId}/warranty` | A,O | positive IDs | 204 | 400 `recordId`; 404 | Remove warranty, permit record delete |
| 34 | GET `V/notification-settings` | A,R | — | 200 `NotificationSettings` (virtual defaults if no row) | 400 `vehicleId`; 404 | Settings display |
| 35 | PUT `V/notification-settings` | A,O | full `NotificationSettingsInput`; day 0..6, valid time and system time-zone ID | 200 `NotificationSettings` | 400 `vehicleId`, `reminderDayOfWeek`, `reminderTime`, `timeZoneId`; 404 | Save owner preferences |
| 36 | GET `V/alerts` | A,R | — | 200 `VehicleAlerts` | 400 `vehicleId`; 404 | Per-vehicle alert list |
| 37 | GET `V/statistics/overview` | A,R | — | 200 `StatisticsOverview` | 400 `vehicleId`; 404 | Dashboard/Insights summary |
| 38 | GET `V/statistics/mileage` | A,R | `year?` 1886..UTC current year, default current | 200 `MileageStatistics` | 400 `vehicleId`/`year`; 404 | Driving chart |
| 39 | GET `V/statistics/expenses` | A,R | `year?` same as #38 | 200 `ExpenseStatistics` | 400 `vehicleId`/`year`; 404 | Spending chart |

**Curl examples (replace placeholders; use a reachable HTTPS base URL):**

```sh
curl -i -X POST "$BASE_URL/api/auth/register" -H 'Content-Type: application/json' -d '{"name":"Sample Driver","email":"driver@example.com","password":"ExamplePass123!"}'
curl -i -X POST "$BASE_URL/api/auth/login" -H 'Content-Type: application/json' -d '{"email":"driver@example.com","password":"ExamplePass123!"}'
curl -i "$BASE_URL/api/auth/me" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/car-catalog/makes?search=toyota"
curl -i "$BASE_URL/api/car-catalog/models?makeId=1&search=corolla"
curl -i "$BASE_URL/api/car-catalog/models/1/years"
curl -i "$BASE_URL/api/car-catalog/car-image?modelId=1&year=2024"
curl -i -X POST "$BASE_URL/api/vehicles" -H "Authorization: Bearer $ACCESS_TOKEN" -H 'Content-Type: application/json' -d '{"carModelId":1,"year":2024,"currentMileageKm":40000,"nickname":"Family car","imageUrl":null}'
curl -i "$BASE_URL/api/vehicles" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/vehicles/1" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i -X PUT "$BASE_URL/api/vehicles/1" -H "Authorization: Bearer $ACCESS_TOKEN" -H 'Content-Type: application/json' -d '{"carModelId":1,"year":2024,"currentMileageKm":40000,"nickname":"Daily car","imageUrl":null}'
curl -i -X DELETE "$BASE_URL/api/vehicles/1" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/vehicles/shared" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i -X POST "$BASE_URL/api/vehicles/1/shares" -H "Authorization: Bearer $ACCESS_TOKEN" -H 'Content-Type: application/json' -d '{"email":"invitee@example.com"}'
curl -i "$BASE_URL/api/vehicles/1/shares" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i -X DELETE "$BASE_URL/api/vehicles/1/shares/2" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/vehicle-invitations" -H "Authorization: Bearer $INVITEE_ACCESS_TOKEN"
curl -i -X POST "$BASE_URL/api/vehicle-invitations/2/accept" -H "Authorization: Bearer $INVITEE_ACCESS_TOKEN"
curl -i -X POST "$BASE_URL/api/vehicle-invitations/2/reject" -H "Authorization: Bearer $INVITEE_ACCESS_TOKEN"
curl -i -X POST "$BASE_URL/api/vehicles/1/odometer" -H "Authorization: Bearer $ACCESS_TOKEN" -H 'Content-Type: application/json' -d '{"mileageKm":41000}'
curl -i "$BASE_URL/api/vehicles/1/odometer/history?page=1&pageSize=20" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i -X POST "$BASE_URL/api/vehicles/1/maintenance" -H "Authorization: Bearer $ACCESS_TOKEN" -H 'Content-Type: application/json' -d '{"category":"Engine","itemName":"Engine oil","maintenanceDate":"2026-11-01","mileageKm":41000,"costEgp":2500.00,"notes":"Oil and filter"}'
curl -i "$BASE_URL/api/vehicles/1/maintenance?page=1&pageSize=20" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/vehicles/1/maintenance/3" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i -X PUT "$BASE_URL/api/vehicles/1/maintenance/3" -H "Authorization: Bearer $ACCESS_TOKEN" -H 'Content-Type: application/json' -d '{"category":"Engine","itemName":"Engine oil","maintenanceDate":"2026-11-01","mileageKm":41000,"costEgp":2600.00,"notes":"Updated receipt"}'
curl -i -X DELETE "$BASE_URL/api/vehicles/1/maintenance/3" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i -X PUT "$BASE_URL/api/vehicles/1/maintenance-items/4/schedule" -H "Authorization: Bearer $ACCESS_TOKEN" -H 'Content-Type: application/json' -d '{"intervalKm":10000,"intervalMonths":null,"warningKm":1000,"warningDays":30}'
curl -i "$BASE_URL/api/vehicles/1/maintenance-status" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/vehicles/1/upcoming-maintenance" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i -X PUT "$BASE_URL/api/vehicles/1/maintenance/3/warranty" -H "Authorization: Bearer $ACCESS_TOKEN" -H 'Content-Type: application/json' -d '{"durationMonths":12,"startDate":null,"warningDays":30,"provider":"Service shop","brand":"Battery brand","notes":null}'
curl -i "$BASE_URL/api/vehicles/1/warranties" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/vehicles/1/maintenance/3/warranty" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i -X DELETE "$BASE_URL/api/vehicles/1/maintenance/3/warranty" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/vehicles/1/notification-settings" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i -X PUT "$BASE_URL/api/vehicles/1/notification-settings" -H "Authorization: Bearer $ACCESS_TOKEN" -H 'Content-Type: application/json' -d '{"weeklyReminderEnabled":true,"reminderDayOfWeek":1,"reminderTime":"09:00:00","timeZoneId":"UTC","maintenanceAlertsEnabled":true,"warrantyAlertsEnabled":true}'
curl -i "$BASE_URL/api/vehicles/1/alerts" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/vehicles/1/statistics/overview" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/vehicles/1/statistics/mileage?year=2026" -H "Authorization: Bearer $ACCESS_TOKEN"
curl -i "$BASE_URL/api/vehicles/1/statistics/expenses?year=2026" -H "Authorization: Bearer $ACCESS_TOKEN"
```

The `1/2/3/4` IDs are illustrative; substitute IDs returned by this environment. The delete and reject examples are alternatives to the continuing happy path.

## 4. Exact request and response models

The following are **complete** property sets, in JSON spelling. `?` means nullable; `[]` means an array. Request value-type fields omitted from a JSON body bind to C# defaults (for example `0`, `false`, or `0001-01-01`) and then may fail handler validation. Send full bodies, especially PUT bodies. Nullable inputs may be omitted or sent as `null`. Response date/time fields always use the formats in §2. `Location` is a response header, not a body property.

| Model | Exact fields and JSON types |
|---|---|
| `RegisterInput` | `name: string?`, `email: string?`, `password: string?` (handler requires all) |
| `LoginInput` | `email: string?`, `password: string?` (handler requires both) |
| `CarMake` | `id: integer`, `name: string` |
| `CarModel` | `id: integer`, `carMakeId: integer`, `name: string`, `yearStart: integer?`, `yearEnd: integer?` |
| `CarImage` | `status: string`, `imageUrl: string?`, `photographerName: string?`, `photographerUrl: string?`, `photoUrl: string?`, `unsplashUrl: string?`, `isExactVehicle: boolean`, `message: string` |
| `VehicleInput` | `carModelId: integer`, `year: integer`, `currentMileageKm: integer`, `nickname: string?`, `imageUrl: string?` |
| `Vehicle` | `id: integer`, `ownerId: GUID`, `carModelId: integer`, `year: integer`, `currentMileageKm: integer`, `nickname: string?`, `imageUrl: string?`, `createdAt: timestamp` |
| `InviteInput` | `email: string?` (required by handler) |
| `VehicleShare` | `id: integer`, `vehicleId: integer`, `invitedUserId: GUID`, `invitedUserEmail: string`, `invitedByUserId: GUID`, `status: "Pending"|"Accepted"|"Rejected"`, `createdAt: timestamp`, `respondedAt: timestamp?` |
| `OdometerUpdate` | `readingId: integer`, `vehicleId: integer`, `currentMileageKm: integer`, `recordedAt: timestamp` |
| `OdometerReading` | `id: integer`, `vehicleId: integer`, `mileageKm: integer`, `recordedAt: timestamp`, `recordedByUserId: GUID` |
| `OdometerHistory` | `items: OdometerReading[]`, `page: integer`, `pageSize: integer`, `totalCount: integer` |
| `MaintenanceInput` | `category: string?`, `itemName: string?`, `maintenanceDate: date`, `mileageKm: integer`, `costEgp: number`, `notes: string?` |
| `Maintenance` | `id: integer`, `vehicleId: integer`, `itemId: integer`, `category: string`, `itemName: string`, `maintenanceDate: date`, `mileageKm: integer`, `costEgp: number`, `notes: string?`, `createdAt: timestamp` |
| `MaintenancePage` | `page: integer`, `pageSize: integer`, `totalCount: integer`, `items: Maintenance[]` |
| `ScheduleInput` | `intervalKm: integer?`, `intervalMonths: integer?`, `warningKm: integer?`, `warningDays: integer?` |
| `MaintenanceStatus` | `itemId: integer`, `category: string`, `itemName: string`, `intervalKm: integer?`, `intervalMonths: integer?`, `warningKm: integer`, `warningDays: integer`, `lastMaintenanceDate: date?`, `lastMaintenanceMileage: integer?`, `nextDueDate: date?`, `nextDueMileageKm: integer?` (C# `long`), `remainingDays: integer?`, `remainingKm: integer?` (C# `long`), `status: "OnTrack"|"DueSoon"|"Overdue"` |
| `WarrantyInput` | `durationMonths: integer`, `startDate: date?`, `warningDays: integer?`, `provider: string?`, `brand: string?`, `notes: string?` |
| `Warranty` | `maintenanceRecordId: integer`, `vehicleId: integer`, `itemId: integer`, `itemName: string`, `durationMonths: integer`, `startDate: date`, `expirationDate: date`, `warningDays: integer`, `remainingDays: integer`, `status: "Active"|"ExpiringSoon"|"Expired"`, `provider: string?`, `brand: string?`, `notes: string?`, `createdAt: timestamp` |
| `NotificationSettingsInput` | `weeklyReminderEnabled: boolean`, `reminderDayOfWeek: integer?`, `reminderTime: time?`, `timeZoneId: string?`, `maintenanceAlertsEnabled: boolean`, `warrantyAlertsEnabled: boolean` |
| `NotificationSettings` | `id: integer`, `vehicleId: integer`, `userId: GUID`, `weeklyReminderEnabled: boolean`, `reminderDayOfWeek: integer`, `reminderTime: time`, `timeZoneId: string`, `maintenanceAlertsEnabled: boolean`, `warrantyAlertsEnabled: boolean` |
| `VehicleAlerts` | `vehicleId: integer`, `maintenance: MaintenanceStatus[]`, `warranties: Warranty[]` |
| `StatisticsOverview` | `vehicleId: integer`, `currentMileageKm: integer`, `thisMonthDistanceKm: number?`, `thisMonthDistanceStatus: "Exact"|"Estimated"|"Unavailable"`, `thisMonthIsPartial: boolean`, `thisYearDistanceKm: number?`, `thisYearDistanceStatus: same`, `thisYearIsPartial: boolean`, `averageMonthlyDistanceKm: number?`, `lifetimeMaintenanceCost: number`, `thisMonthMaintenanceCost: number`, `thisYearMaintenanceCost: number`, `maintenanceOperationsCount: integer`, `currency: "EGP"` |
| `MonthlyMileage` | `month: integer` (1..12), `distanceKm: number?`, `status: "Exact"|"Estimated"|"Unavailable"`, `isPartial: boolean` |
| `MileageStatistics` | `vehicleId: integer`, `year: integer`, `currentMileageKm: integer`, `totalYearDistanceKm: number?`, `totalYearDistanceStatus: same confidence`, `isPartial: boolean`, `averageMonthlyDistanceKm: number?`, `monthlyDistanceKm: MonthlyMileage[]` (12) |
| `MonthlyExpense` | `month: integer`, `amountEgp: number`, `operationsCount: integer` |
| `CategoryExpense` | `category: string`, `amountEgp: number`, `operationsCount: integer` |
| `ExpensiveMaintenance` | `id: integer`, `maintenanceDate: date`, `category: string`, `itemName: string`, `costEgp: number` |
| `ExpenseStatistics` | `vehicleId: integer`, `year: integer`, `totalExpenses: number`, `maintenanceOperationsCount: integer`, `currency: "EGP"`, `monthlyExpenses: MonthlyExpense[]` (12), `expensesByCategory: CategoryExpense[]`, `topExpensiveMaintenanceRecords: ExpensiveMaintenance[]` (up to 5) |

Representative complete responses (actual DTO field sets; values illustrate a valid state):

Authentication and catalog examples: register `201` `{"id":"11111111-1111-1111-1111-111111111111"}`; login `200` `{"accessToken":"<JWT>"}`; current user `200` `{"id":"11111111-1111-1111-1111-111111111111","name":"Sample Driver","email":"driver@example.com"}`; makes `200` `[{"id":1,"name":"Toyota"}]`; models `200` `[{"id":2,"carMakeId":1,"name":"Corolla","yearStart":2024,"yearEnd":2026}]`; years `200` `[2026,2025,2024]` for that illustrative catalog row. Arrays may be empty. The actual years endpoint returns **all** years in its computed range. A found image response has all fields:

```json
{"status":"found","imageUrl":"https://images.unsplash.com/photo-example","photographerName":"Example Photographer","photographerUrl":"https://unsplash.com/@example?utm_source=revivo&utm_medium=referral","photoUrl":"https://unsplash.com/photos/example?utm_source=revivo&utm_medium=referral","unsplashUrl":"https://unsplash.com/?utm_source=revivo&utm_medium=referral","isExactVehicle":false,"message":"Illustrative photo; the exact vehicle is not verified."}
```

For the other car-image statuses, the same object contains null for all URL/name fields, `isExactVehicle:false` and the status-specific `message` stated in the endpoint code: `noImage` → `No suitable photo was found; display a local placeholder.`, `rateLimited` → `Image search is temporarily rate limited; display a local placeholder.`, `notConfigured` → `Car images are not configured; display a local placeholder.`, `unavailable` → `Image search is temporarily unavailable; display a local placeholder.`

Vehicle, sharing, odometer and pagination examples:

```json
{"id":7,"ownerId":"11111111-1111-1111-1111-111111111111","carModelId":2,"year":2024,"currentMileageKm":41000,"nickname":"Family car","imageUrl":null,"createdAt":"2026-11-01T10:00:00+00:00"}
```

```json
{"id":9,"vehicleId":7,"invitedUserId":"22222222-2222-2222-2222-222222222222","invitedUserEmail":"invitee@example.com","invitedByUserId":"11111111-1111-1111-1111-111111111111","status":"Pending","createdAt":"2026-11-01T10:00:00+00:00","respondedAt":null}
```

```json
{"readingId":11,"vehicleId":7,"currentMileageKm":41000,"recordedAt":"2026-11-18T10:00:00+00:00"}
```

```json
{"items":[{"id":11,"vehicleId":7,"mileageKm":41000,"recordedAt":"2026-11-18T10:00:00+00:00","recordedByUserId":"11111111-1111-1111-1111-111111111111"}],"page":1,"pageSize":20,"totalCount":1}
```

```json
{"page":1,"pageSize":20,"totalCount":1,"items":[{"id":3,"vehicleId":7,"itemId":4,"category":"Engine","itemName":"Engine oil","maintenanceDate":"2026-11-01","mileageKm":41000,"costEgp":2500.00,"notes":"Oil and filter","createdAt":"2026-11-01T10:00:00+00:00"}]}
```

```json
{"id":3,"vehicleId":1,"itemId":4,"category":"Engine","itemName":"Engine oil","maintenanceDate":"2026-11-01","mileageKm":41000,"costEgp":2500.00,"notes":"Oil and filter","createdAt":"2026-11-01T10:00:00+00:00"}
```

```json
{"itemId":4,"category":"Engine","itemName":"Engine oil","intervalKm":10000,"intervalMonths":null,"warningKm":1000,"warningDays":30,"lastMaintenanceDate":"2026-11-01","lastMaintenanceMileage":41000,"nextDueDate":null,"nextDueMileageKm":51000,"remainingDays":null,"remainingKm":10000,"status":"OnTrack"}
```

```json
{"maintenanceRecordId":3,"vehicleId":1,"itemId":4,"itemName":"Battery","durationMonths":12,"startDate":"2026-11-01","expirationDate":"2027-11-01","warningDays":30,"remainingDays":348,"status":"Active","provider":"Service shop","brand":"Battery brand","notes":null,"createdAt":"2026-11-01T10:00:00+00:00"}
```

`remainingDays` is evaluated on request date; the illustrative value above assumes 18 November 2026. Empty list endpoints return `[]` or an object with `items: []`, rather than 404, when the vehicle is readable.

Additional wire examples for composed screens:

```json
{"vehicleId":7,"currentMileageKm":41000,"thisMonthDistanceKm":null,"thisMonthDistanceStatus":"Unavailable","thisMonthIsPartial":false,"thisYearDistanceKm":null,"thisYearDistanceStatus":"Unavailable","thisYearIsPartial":false,"averageMonthlyDistanceKm":null,"lifetimeMaintenanceCost":2500.00,"thisMonthMaintenanceCost":2500.00,"thisYearMaintenanceCost":2500.00,"maintenanceOperationsCount":1,"currency":"EGP"}
```

```json
{"id":1,"vehicleId":7,"userId":"11111111-1111-1111-1111-111111111111","weeklyReminderEnabled":false,"reminderDayOfWeek":1,"reminderTime":"09:00:00","timeZoneId":"UTC","maintenanceAlertsEnabled":true,"warrantyAlertsEnabled":true}
```

```json
{"vehicleId":7,"maintenance":[],"warranties":[]}
```

```json
{"vehicleId":7,"year":2026,"currentMileageKm":41000,"totalYearDistanceKm":null,"totalYearDistanceStatus":"Unavailable","isPartial":false,"averageMonthlyDistanceKm":null,"monthlyDistanceKm":[{"month":1,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":2,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":3,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":4,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":5,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":6,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":7,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":8,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":9,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":10,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":11,"distanceKm":null,"status":"Unavailable","isPartial":false},{"month":12,"distanceKm":null,"status":"Unavailable","isPartial":false}]}
```

```json
{"vehicleId":7,"year":2026,"totalExpenses":2500.00,"maintenanceOperationsCount":1,"currency":"EGP","monthlyExpenses":[{"month":1,"amountEgp":0,"operationsCount":0},{"month":2,"amountEgp":0,"operationsCount":0},{"month":3,"amountEgp":0,"operationsCount":0},{"month":4,"amountEgp":0,"operationsCount":0},{"month":5,"amountEgp":0,"operationsCount":0},{"month":6,"amountEgp":0,"operationsCount":0},{"month":7,"amountEgp":0,"operationsCount":0},{"month":8,"amountEgp":0,"operationsCount":0},{"month":9,"amountEgp":0,"operationsCount":0},{"month":10,"amountEgp":0,"operationsCount":0},{"month":11,"amountEgp":2500.00,"operationsCount":1},{"month":12,"amountEgp":0,"operationsCount":0}],"expensesByCategory":[{"category":"Engine","amountEgp":2500.00,"operationsCount":1}],"topExpensiveMaintenanceRecords":[{"id":3,"maintenanceDate":"2026-11-01","category":"Engine","itemName":"Engine oil","costEgp":2500.00}]}
```

The following lists every handler validation key and additional rule so a form can map a 400 to the right control. Messages are plain English in the source; use the server's `errors` array as the displayed message instead of duplicating text. A syntactically malformed JSON or invalid primitive may fail during framework binding before these keys are produced.

| Endpoint(s) | Handler validation keys and conditions |
|---|---|
| Register | `Name` empty/whitespace or trimmed >100; `Email` invalid or trimmed >256; `Password` empty or Identity password errors |
| Login | `Credentials` invalid/blank email or missing password |
| Models/years/image | `makeId` positive; `modelId` positive; `year` global range or model known range |
| Vehicle create/update | `CarModelId` positive/existing; `Year` global range; `CurrentMileageKm` nonnegative or below highest maintenance on update; `Nickname` ≤100; `ImageUrl` ≤2048 |
| Share invite/revoke/respond | `vehicleId` positive; `email` registered, valid, ≤256 and not owner; `shareId` positive |
| Odometer POST/history | `mileageKm` nonnegative and not below current; `vehicleId` positive; `page` positive; `pageSize` 1..100 |
| Maintenance create/update | `vehicleId` positive; `id` positive on update; `category` and `itemName` trimmed 1..100; `maintenanceDate` within 1886..UTC today and not before vehicle year; `mileageKm` nonnegative; `costEgp` nonnegative decimal(18,2) range; `notes` ≤2000 |
| Maintenance GET/DELETE detail | Positive IDs; invalid IDs give bare 400, not `ValidationProblem` |
| Maintenance list | `vehicleId` positive; `page` positive and safe for `(page−1)*pageSize`; `pageSize` 1..100 |
| Schedule PUT | `vehicleId`,`itemId` positive; `intervalKm` null or >0; `intervalMonths` null or 1..1200; `warningKm`,`warningDays` null or ≥0 |
| Warranty PUT | `vehicleId`,`recordId` positive; `durationMonths` 1..1200; `startDate` null or 1886..UTC today; `warningDays` null or ≥0; `provider`,`brand` ≤150; `notes` ≤2000 |
| Settings PUT | `vehicleId` positive; `reminderDayOfWeek` 0..6; `reminderTime` valid/non-null; `timeZoneId` valid server time zone ≤100 |
| Status/upcoming, warranty/settings/alerts GET | `vehicleId` positive; warranty detail/delete also require positive `recordId` (error key `recordId`) |
| Statistics | `vehicleId` positive; `year` 1886..UTC current year on mileage/expenses |

Success/error body shape is uniform across the corresponding row in §3: DTO for 200/201, no body for 204/401/404 and bare maintenance-detail 400, validation problem for the keys above, and `{ "message": string }` for 409. The server does not guarantee a JSON error envelope for network/5xx failures.

## 5. Auth and session

Sequence: `POST /api/auth/register` → `201 id` → `POST /api/auth/login` → `200 accessToken` → save token in OS-backed secure storage → send `Authorization: Bearer ...` → `GET /api/auth/me`. Register does not sign in. JWT contains `sub` (user GUID), `email`, issuer, audience, `nbf`, `exp`; it is HMAC SHA-256, configurable positive lifetime (committed setting 60 minutes), strict zero clock skew. It has no role claims. On 401, remove token and return to login; retrying with the expired token cannot refresh it. Logout is client-side token deletion. Do not log tokens or put them in plain preferences. Refresh, forgot/reset password, email confirmation workflow, profile edit/delete and server logout routes are absent. `EmailConfirmed` is an Identity column but registration/login do not require confirmation.

## 6. Vehicle catalog, garage and images

`CarMake.id` identifies a manufacturer; **vehicle creation takes `CarModel.id`**, not make ID. Fetch makes → models with `makeId` → model years → send `carModelId`. Catalog search uses trimmed case-insensitive substring. Model year bounds may be approximate imported dataset bounds, not trim-specific guarantees. `GET years` returns descending years from `yearStart` through the lesser of `yearEnd` or UTC next year; null/invalid start gives `[]`. Vehicle create checks existence of model and global year range, but does **not** enforce the model's catalog year bounds. Multiple owned vehicles are allowed; `GET /api/vehicles` omits shared vehicles. Vehicle DTO has no make/model names or access-level flag; resolve names from catalog and compare `ownerId` with `/auth/me` or use owned/shared lists. Vehicle delete is blocked while maintenance records exist; vehicle update is a full replacement and may set mileage lower than previous mileage if it is not lower than highest maintenance mileage. Unlike odometer check-in, vehicle edit does not create an odometer reading.

The optional `Vehicle.imageUrl` is only a stored URL string. `/car-image?modelId=&year=` searches Unsplash using make/model/year; result `status` is `found`, `noImage`, `rateLimited`, `notConfigured`, or `unavailable` on HTTP 200. Invalid model is 404 and out-of-range year is 400. `found` has HTTPS `images.unsplash.com` URL, photographer name, attributed photographer/photo URLs and `unsplashUrl`; `isExactVehicle` is always false in current service. The image is illustrative and may not show exact year/trim. Other states have null URL/attribution and require a bundled placeholder. In-memory cache: found 6h, noImage 15m, rateLimited 1m; unavailable/notConfigured are not cached. Cache is process-local. Photo attribution is **not persisted** with a vehicle: storing only `imageUrl` loses credits. Render remote URLs only as images, validate/handle failures, show photographer credit and clickable Unsplash attribution links when showing a found result, retain the response together while displayed, and do not credit a newly fetched different photo for an old stored URL. Persistent image attribution requires a backend change.

## 7. Maintenance, schedule and warranty

Maintenance category and item are free text, not selected from an API catalog. Handler trims each, requires 1–100 chars; the service finds or creates a case-insensitive unique category and item within it. `maintenanceDate` must be 1886-01-01 through current UTC date and cannot precede vehicle year; `mileageKm ≥ 0`; `costEgp` must be 0..9999999999999999.99 with at most two decimal places; notes ≤2000. A record creates/updates the vehicle mileage to `max(current, record mileage)` but does not insert an odometer reading. Maintenance pages sort service date, created timestamp, ID descending. Save the record first, keep response `id` and `itemId`, then configure recurrence and optional warranty. Failed second step must be retried without duplicating the record.

Schedule `intervalKm` and `intervalMonths` may each be null, or both may be set; `intervalKm >0`, `intervalMonths 1..1200`, warnings nonnegative and default to 1000 km/30 days when null. The API permits both intervals null: status has no next due target. For each item with history or schedule, select latest record by maintenance date, then created time, then ID. `nextDueDate = last date + intervalMonths`; `nextDueMileageKm = last service mileage + intervalKm` using 64-bit arithmetic. Remaining days = due date minus UTC today; remaining km = due mileage minus vehicle current mileage. `Overdue` if remaining days <0 **or** remaining km ≤0. Else `DueSoon` if days ≤ warningDays **or** km ≤ warningKm. Otherwise `OnTrack`. Missing schedule or last completion yields null due/remaining fields and `OnTrack`; present this as “No next service set,” not confirmed healthy. `/upcoming-maintenance` includes only DueSoon/Overdue, overdue first. All these fields are backend calculations; Flutter must display returned values and status, not independently recalculate them.

Warranty is optional one-to-one with a maintenance record. PUT creates or updates. `durationMonths` 1..1200; `startDate` null defaults to record's maintenance date and otherwise cannot be future or before 1886; `warningDays` null defaults 30, otherwise ≥0; provider/brand ≤150, notes ≤2000. Expiration = start date + duration months. Remaining = expiration date minus UTC today. Status `Expired` for remaining <0, `ExpiringSoon` for 0..warningDays, else `Active`. Warranty due dates are separate from periodic service due dates. Record delete returns 409 while its warranty exists; delete warranty first. Updating record date does not automatically shift a warranty start date already saved unless warranty is PUT again with null startDate.

## 8. Odometer, expenses, driving statistics and alerts

Odometer check-in accepts only an integer ≥ vehicle current mileage; equal mileage is allowed and creates a reading. It conditionally updates vehicle and inserts a UTC `recordedAt` reading in one transaction. `recordedAt` is server generated; there is no backdated input. History is newest first, 20/page by default. After success, refetch vehicle detail, maintenance status/upcoming, alerts, overview and mileage statistics. A vehicle's initial mileage and maintenance-driven mileage increase do **not** seed odometer history; analytics can remain unavailable until readings cover a period.

Mileage analytics use odometer readings only, normalized to UTC, sorted by timestamp; duplicate timestamps take the maximum reading. For a month/year, both period boundaries (or current partial finish) must be bracketed by readings; no extrapolation before first or after last. Exact means the necessary boundaries coincide with actual readings. Estimated means at least one boundary was linearly interpolated in elapsed UTC time between readings. Unavailable means insufficient coverage, future period, negative segment, or insufficient points; distance is `null`, not zero. Results are rounded to two decimals. Partial flags mark covered current periods; `averageMonthlyDistanceKm` averages complete calculable months only and is null if none. Year total is independently calculated at year boundaries, not necessarily the sum of rounded monthly bars. Treat `status` and `isPartial` as chart labels, and show `null` as missing data.

Expenses sum maintenance `costEgp` by maintenance **date**, not creation date. Overview has lifetime/current UTC month/current UTC year totals and operation count. Annual expenses return 12 month buckets (zero amount/count when empty), categories sorted by amount descending then name, and up to five most expensive records (cost desc, date desc, ID desc). Currency is `EGP`; no conversion or other currency endpoint exists.

`GET notification-settings` returns per-user/per-vehicle defaults without inserting a row: `id:0`, weekly false, Monday `1`, `09:00:00`, `UTC`, maintenance and warranty alerts true. Owner PUT persists a full preference object; accepted shared users can read but not update. `timeZoneId` must resolve on the server's `TimeZoneInfo` and be ≤100 chars. `GET alerts` returns `maintenance` and `warranties` arrays, selected from upcoming maintenance and warranties whose status is `ExpiringSoon` or `Expired`; each array empties when its switch is disabled. Weekly reminder preference is stored but no scheduled job, Firebase push, delivery receipt, read/dismiss/snooze state or global alerts endpoint exists. Flutter can implement settings, per-vehicle alerts and a locally aggregated Alerts Center today; it must not show fabricated unread counts.

## 9. Sharing permissions and invitation sequence

Owner sends registered recipient email → POST share returns `Pending` and share ID → recipient GET invitations → POST accept returns `Accepted` → GET shared vehicles → read vehicle. Rejection returns `Rejected`, after which owner may invite again; owner share list omits rejected rows. Revoke deletes an active share. No invitation email is sent.

| Route family | Owner | Accepted share | Other authenticated user |
|---|---|---|---|
| Owned list `/api/vehicles` | Own vehicles | Not listed | Not listed |
| Shared list `/api/vehicles/shared` | If separately invited, accepted entries | Shared vehicles | Empty |
| Vehicle detail | Read | Read | 404 |
| Maintenance detail/list, status/upcoming, warranties, odometer history, statistics, alerts, settings GET | Read | Read | 404 |
| Vehicle create/edit/delete; maintenance write; schedule PUT; warranty write; odometer POST; settings PUT; share invite/list/revoke | Allowed for owned vehicle | 404 on vehicle-specific writes | 404 |
| Invitations GET/accept/reject | Only invitations addressed to this user | Same | Not another user's invitation (404) |

No `403` response is deliberately produced by these handlers; access is determined by owner GUID or accepted share, not role. Shared users should see a persistent read-only badge and no write controls, while still handling 404 if access is revoked during a session.

## 10. Database design verified from EF model/configurations and migrations

SQL Server via EF Core. The model has 11 application tables and 7 Identity tables. Latest source migration is `20261115145958_AddVehicleShares`; migration **application state on a live SQL Server was not rechecked for this handoff**. Prior project history records a successful SQL-enabled run, but it is not current proof. Do not treat source migrations as applied merely because files exist.

| Table | Key, foreign keys and constraints |
|---|---|
| `CarMakes` | int PK; required unique `Name` ≤100 |
| `CarModels` | int PK; FK `CarMakeId→CarMakes` Restrict; unique `(CarMakeId,Name)`; name ≤100; nullable year bounds, check start ≥1886 and end ≥start |
| `Vehicles` | int PK; FK `CarModelId→CarModels` Restrict; `OwnerId` GUID **no DB FK**; year and nonnegative mileage checks; nullable nickname ≤100/imageUrl ≤2048; indexes OwnerId, CarModelId |
| `MaintenanceCategories` | int PK; unique required name ≤100, case-insensitive collation |
| `MaintenanceItems` | int PK; FK category Restrict; unique `(MaintenanceCategoryId,Name)` with case-insensitive name |
| `MaintenanceRecords` | int PK; FKs vehicle/item both Restrict; date UTC-today bound and 1886 floor; mileage/cost nonnegative checks, cost decimal(18,2), notes ≤2000; index `(VehicleId,MaintenanceDate desc,CreatedAt desc,Id desc)` |
| `MaintenanceSchedules` | int PK; FKs vehicle Cascade, item Restrict; unique `(VehicleId,MaintenanceItemId)`; nullable positive intervals and nonnegative warnings checks |
| `MaintenanceWarranties` | `MaintenanceRecordId` PK/FK to record Restrict; start date/duration/warning checks; provider/brand ≤150, notes ≤2000; expiration computed in domain, not stored |
| `OdometerReadings` | int PK; vehicle FK Cascade; nonnegative mileage; `RecordedByUserId` GUID **no DB FK**; `(VehicleId,RecordedAt desc,Id desc)` index |
| `NotificationSettings` | int PK; vehicle FK Cascade; `UserId` GUID **no DB FK**; unique `(UserId,VehicleId)`; day 0..6 check; timezone ≤100 |
| `VehicleShares` | int PK; vehicle FK Cascade; invitee and inviter GUID FKs to users Restrict; status string ≤16; filtered unique `(VehicleId,InvitedUserId)` for Pending/Accepted; `(InvitedUserId,Status)` index |
| Identity seven | `AspNetUsers`, `AspNetRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserRoles`, `AspNetUserTokens`; standard Identity Guid-key schema, role/user claim and login/token relations; `AspNetUsers.Name` nullable ≤100 |

`CreatedAt`, `RecordedAt`, `RespondedAt`, nullable names/URLs/notes, nullable intervals and year bounds appear in the exact tables above. Domain validation plus API validation impose rules such as vehicle-year alignment that are **not** database FKs/checks. Database foreign keys do not connect vehicle owner, odometer recorder or notification user GUIDs to `AspNetUsers`; service code checks these identities. The invitation user references *are* database FKs.

```mermaid
erDiagram
  AspNetUsers ||--o{ AspNetUserClaims : has
  AspNetUsers ||--o{ AspNetUserLogins : has
  AspNetUsers ||--o{ AspNetUserRoles : has
  AspNetUsers ||--o{ AspNetUserTokens : has
  AspNetRoles ||--o{ AspNetRoleClaims : has
  AspNetRoles ||--o{ AspNetUserRoles : has
  CarMakes ||--o{ CarModels : has
  CarModels ||--o{ Vehicles : classifies
  MaintenanceCategories ||--o{ MaintenanceItems : has
  MaintenanceItems ||--o{ MaintenanceRecords : classifies
  Vehicles ||--o{ MaintenanceRecords : has
  Vehicles ||--o{ MaintenanceSchedules : has
  MaintenanceItems ||--o{ MaintenanceSchedules : schedules
  MaintenanceRecords ||--o| MaintenanceWarranties : warranty
  Vehicles ||--o{ OdometerReadings : has
  Vehicles ||--o{ NotificationSettings : preferences
  Vehicles ||--o{ VehicleShares : shares
  AspNetUsers ||--o{ VehicleShares : invited_user
  AspNetUsers ||--o{ VehicleShares : inviter
```

## 11. Postman and Flutter integration

The single project-wide collection is `postman/Revivo.postman_collection.json`, with folders Authentication, Vehicle Management, Mileage Tracking, Car Images, Maintenance Tracking, Periodic Maintenance, Warranty Tracking, Notification Settings & Alerts, Statistics & Expenses, Vehicle Sharing & Access. The local environment contains `baseUrl`, `accessToken`, `testEmail`, `testPassword`; collection variables include token/vehicle/model/make/record/item/share IDs, invitee email, and test auxiliary IDs. Keep actual credentials only in local private environment values; committed collection uses placeholders. Collection tests capture IDs and token and validate example success/failure responses. Execute auth before protected routes; catalog before vehicle creation; vehicle before maintenance/odometer; maintenance before schedule/warranty; registered second user before invitation; invitee token before accept/reject. The collection has duplicate routes for failure scenarios and no missing mapped business route (see verification). Some tests rely on collection variables populated by earlier requests; isolated execution can fail for setup reasons. For manual end-to-end testing, run folder sequences in this order and use a disposable database/test users; DELETE and reject examples change state.

In Flutter, configure base URL per build environment. Use Dio (or equivalent) with JSON serialization, connect/read/send timeouts, bearer interceptor reading secure storage, and a single 401 session-expired path. Parse problem `errors` and conflict `message`; also handle empty-body 400/401/404/204, timeout and network errors. Generate models from the field sets in §4, preserving nullable numeric fields and 64-bit due mileage. Page until `page * pageSize >= totalCount`; deduplicate by ID when refreshing. Render loading/error/empty separately for every composed dashboard card. Treat backend due statuses, warranty states, confidence and partial flags as authoritative. A user can edit only when `vehicle.ownerId == /auth/me.id`. Do not store photos without reliable matching attribution. Build charts from returned month arrays, showing missing mileage as gaps rather than zero.

`localhost` on iOS Simulator generally refers to the host; Android Emulator uses its host alias such as `10.0.2.2`; physical devices need a reachable development host address and valid network/TLS setup. Set the base URL through build configuration, never hard-code a machine IP or secret. Do not globally disable TLS validation. HTTPS redirection is enabled by the API; account for it in local device networking.

## 12. Complete screen-to-API matrix

| Screen | User action | Endpoint(s) | Request data → expected result | UI state |
|---|---|---|---|---|
| Welcome | Start | none | local navigation | Register/Login |
| Register | Submit | POST `/api/auth/register` | name,email,password → 201 id | Prompt login; show 400/409 |
| Login | Submit | POST `/api/auth/login`, GET `/api/auth/me` | credentials → token → profile | Enter garage; 401 error |
| Garage | Open/switch | GET `/api/vehicles`, GET `/api/vehicles/shared` | token → two lists | Owned/shared cards, empty state |
| Add Vehicle | Choose make/model/year/save | GET catalog makes/models/years, POST `/api/vehicles`; optional GET car-image | makeId/modelId/year/body → Vehicle | Insert owned card; attribution/placeholder |
| Vehicle Dashboard | Open | GET `V`, `V/statistics/overview`, `V/upcoming-maintenance`, `V/maintenance`, `V/odometer/history` | vehicleId → composed data | Cards and latest reading if any |
| Maintenance History | Page/detail/edit/delete | GET/POST/PUT/DELETE `V/maintenance` and `{id}` | page, record data → page/record/204 | Refresh list, costs, status |
| Record Maintenance | Save | POST `V/maintenance` | category,itemName,date,mileage,cost,notes → 201 record | Keep id/itemId; optional next steps |
| Maintenance Scheduling | Configure | PUT `V/maintenance-items/{itemId}/schedule`, GET `V/maintenance-status` | intervals/warnings → MaintenanceStatus | Show returned due values |
| Upcoming Maintenance | Open | GET `V/upcoming-maintenance` | vehicleId → due items | Timeline/empty state |
| Warranty Details | List/save/delete | GET `V/warranties`, GET/PUT/DELETE `V/maintenance/{recordId}/warranty` | recordId, duration etc. → Warranty/204 | Refresh warranty and alerts |
| Update Mileage | Check in | POST `V/odometer` | mileageKm → OdometerUpdate | Refresh mileage-derived screens |
| Odometer History | Page | GET `V/odometer/history` | page/pageSize → OdometerHistory | Append readings |
| Statistics | View year | GET `V/statistics/overview`, `/mileage?year=`, `/expenses?year=` | selected year → chart models | Render confidence, nulls, EGP |
| Alerts Center | Open | GET `V/alerts` for each accessible vehicle | vehicleId → VehicleAlerts | Client aggregation; no read status |
| Notification Settings | Open/save | GET/PUT `V/notification-settings` | full preferences → settings | Owner editable, shared read-only |
| Vehicle Sharing | Invite/manage | POST/GET `V/shares`, DELETE `V/shares/{shareId}` | email/shareId → share/list/204 | Pending/accepted/revoked |
| Invitations | Receive/respond | GET `/api/vehicle-invitations`, POST `/{shareId}/accept` or `/reject` | shareId → updated share | Inbox and shared garage refresh |
| Profile and Settings | View/logout/theme/language | GET `/api/auth/me`; other actions local | token → profile | Read-only profile; clear token on logout; profile edit unsupported |

For a shared vehicle, all write actions in this matrix are hidden and server 404 is handled as access loss. Profile editing, alert dismissal, upload and push permission success have no corresponding API.

## 13. End-to-end request flows

**A — New user:** register (201, save user ID only if useful) → login (200, save token) → `/auth/me` (200, save user GUID) → catalog makes (200, save make ID) → models (200, save **model ID**) → years (200) → optional car-image (200 found/fallback) → create vehicle (201, save vehicle ID) → GET vehicle/overview/upcoming/history (200). Duplicate email 409, invalid model/year 400, expired token 401.

**B — Oil change and 10,000 km:** POST maintenance (201, save record ID and `itemId`; vehicle mileage may rise) → PUT schedule with `intervalKm:10000`, `intervalMonths:null`, `warningKm:1000`, `warningDays:30` (200) → GET maintenance-status/upcoming (200). An on-track item is absent from upcoming. If schedule fails 404/400, keep the saved record and retry schedule only.

**C — Odometer/statistics:** POST odometer with mileage ≥ current (200, save reading ID/timestamp) → GET vehicle (200) → GET maintenance-status and alerts (200) → GET statistics overview/mileage/expenses (200). Negative/decreasing mileage 400; statistics distance remains Unavailable if readings cannot bracket a period.

**D — Battery/warranty:** POST maintenance for category `Electrical`, item `Battery` (201, save record ID) → PUT warranty `durationMonths:12`, `startDate:null` (201) → GET warranty detail/list (200) → GET alerts (200). A just-created 12-month warranty is usually Active and absent from alert list until warning window. Deleting record first yields 409; delete warranty (204) then record (204).

**E — Share:** owner POST invite to an already registered different email (201, save share ID) → invitee login (200, separate token) → invitee GET invitations (200) → accept share (200) → GET `/api/vehicles/shared` and vehicle detail/history/statistics (200) → attempt write only in a test client (404), while Flutter hides it. Duplicate pending/accepted invite 409, unknown invitee 400, wrong recipient 404. Owner revoke (204) makes subsequent shared reads 404.

## 14. Gaps, verification and OpenAPI

Available now: the 39 routes in §3, including on-demand alerts, per-vehicle settings and sharing. Flutter-only: secure storage/logout, local appearance/language, device URL configuration, aggregation, empty/loading/error/partial chart states and attribution display while image result is in memory. Backend change: refresh/password recovery/email confirmation workflow, profile update/delete, image upload and durable attribution, alert read/dismiss state, scheduled weekly reminder/push delivery, invitation email. Future/optional: richer catalog/trim-specific year data, global alert aggregation, server-side make/model display enrichment.

The source maps `/openapi/v1.json` only in Development (`AddOpenApi`/`MapOpenApi`). I started the actual application with disposable configuration and fetched that route without touching SQL Server. The JSON parsed as OpenAPI 3.1.1 and contained all **39** business operations on 29 paths, but **every operation lacks a response JSON schema**; each advertises only an empty `200` response, including actual 201/204 routes. It exposes nine component schemas, primarily for request bodies. Consequently **no** `docs/openapi/revivo-openapi.json` is shipped: it would be misleading as an implementation contract. This is a confirmed discrepancy between runtime OpenAPI metadata and actual endpoint behavior, not a missing business route. To generate a usable specification, add explicit response and error metadata (including the actual 201/204 statuses) in a separate backend change, start in Development, fetch `/openapi/v1.json`, validate the JSON and audit every operation against §3–4. Do not synthesize an OpenAPI file from this guide.

Audit method: enumerated `MapGet/Post/Put/Delete` in all mapped endpoint modules and `Program.cs`; compared unique method/path pairs with the single Postman collection; read every Application contract and route handler; traced calculations, ownership, EF configurations/migrations and relevant tests. The development-only OpenAPI route was checked at runtime with disposable configuration; no business endpoint, SQL migration-status query or full test suite was executed in this handoff. Framework-generated binding error bodies and live migration state remain unverified. Example JSON in this guide is syntactically valid and contains placeholders only. No application code, database, branch, commit or push changes are part of this package.
