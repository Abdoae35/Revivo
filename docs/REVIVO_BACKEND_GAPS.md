# Confirmed backend gaps for Flutter

Verified against the mapped routes, DTOs and services on 18 November 2026. See [the complete handoff](REVIVO_FLUTTER_BACKEND_HANDOFF.md) for available behavior. “Gap” here means there is no corresponding implemented API or durable backend behavior; it is not a commitment to build it.

| Priority | Gap | Current behavior | Flutter impact / safe action |
|---|---|---|---|
| P0 | Refresh token and server logout | Login issues a single JWT; no refresh/revoke endpoint | Securely clear expired token and prompt login; logout is local |
| P0 | Password recovery / reset | No forgot/reset routes | Do not render a working recovery flow without backend work |
| P0 | Durable Unsplash attribution | Vehicle stores only `imageUrl`; image search returns attribution transiently | Keep found response with visible image; stored URL cannot be safely credited on a later session without persistence |
| P1 | Actual push and scheduled weekly reminders | Settings and on-demand alerts exist; no worker/Firebase/delivery | Settings screen may save preference, but cannot promise delivery |
| P1 | Alert read/dismiss/snooze state | Alerts are recalculated arrays with no per-alert state | No unread count or dismissal sync; use local presentation only if clearly labeled |
| P1 | Profile editing and account deletion | `/api/auth/me` is read-only | Profile screen is view-only; no save/delete action |
| P1 | Image upload | Vehicle accepts only a URL string | No upload picker-to-server workflow |
| P1 | Invitation email delivery | Invite requires an already registered user and creates a pending database row | Recipient discovers invitation in app; no email claim |
| P2 | Server maintenance category/item catalog search | Category and item are free text in maintenance POST/PUT | Any suggestions must be local; do not call nonexistent search routes |
| P2 | Make/model display fields and explicit access role in vehicle DTO | Vehicle has model ID and owner GUID only | Resolve catalog names and derive owner/shared from `/auth/me` and lists |
| P2 | Global alerts endpoint | Only per-vehicle `V/alerts` | Aggregate per accessible vehicle in Flutter |
| P2 | Backdated odometer readings | POST accepts mileage only, server stamps UTC time | Check-in is current time; no historical date entry |
| P2 | Trim-specific model year validation | Catalog bounds are approximate; vehicle creation validates global year only | Offer catalog years as guidance, not trim certification |
| P2 | Complete generated OpenAPI response schemas | Runtime OpenAPI 3.1.1 has all 39 operations but zero response JSON schemas; each advertises an empty `200` response, even actual 201/204 routes | Add explicit response/error metadata before client code generation; no misleading export included |

**Already available:** registration, login/current user, garage/catalog, vehicle CRUD, maintenance/schedules/warranties, odometer, statistics/expenses, preference storage, on-demand alerts and accepted-share read access. **Flutter-only:** secure token storage, logout, theme/language, charts, placeholders, app navigation, local alert aggregation and explicit loading/error/empty states.

Live SQL migration application state was not reverified in this documentation pass. Runtime OpenAPI response metadata was checked and found incomplete as above. The source's latest migration is `20261115145958_AddVehicleShares`.
