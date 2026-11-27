# Revivo Flutter implementation checklist

Use [the self-contained backend handoff](REVIVO_FLUTTER_BACKEND_HANDOFF.md) for exact wire contracts. A feature is complete only when success, loading, empty, validation, expired-session and access-revoked states work on a simulator and a physical device.

## Phase 1 — API foundation and account

- [ ] Configure environment-specific reachable HTTPS base URL for iOS Simulator, Android Emulator and physical devices; keep credentials outside source.
- [ ] Add Dio or equivalent with JSON codecs, connect/read/send timeouts, bearer interceptor, secure OS token storage and a single 401 session-expiry path.
- [ ] Parse `application/problem+json` `errors`, 409 `message`, empty-body 400/401/404/204, timeouts and offline failures.
- [ ] Model dates, time, UTC timestamps, nullable fields, decimal EGP amounts, large due-mileage integers and 12-month arrays faithfully.
- [ ] Build Welcome, Register, Login, read-only Profile/Settings. Register → login → store token → `/api/auth/me`; logout clears token locally.
- [ ] Test invalid credentials, duplicate email, Identity password rejection, expired token and app restart restoration.

## Phase 2 — catalog, garage and images

- [ ] Build make/model/year selectors using `/api/car-catalog/makes`, `/models?makeId=`, `/models/{modelId}/years`; save **model ID** to vehicle.
- [ ] Build owned Garage from GET `/api/vehicles` and shared Garage from GET `/api/vehicles/shared`; store `/auth/me.id` for permission display.
- [ ] Build Add/Edit/Delete Vehicle with full vehicle bodies, validations, 201/200/204 and 400/404/409 handling.
- [ ] Resolve make/model display names through catalog; show an empty state when catalog years are unavailable.
- [ ] Build image preview using `/api/car-catalog/car-image`; use a local placeholder for non-found states and show matching Unsplash photographer/photo links for a found image.
- [ ] Test multiple vehicles, cross-user 404, delete blocked by maintenance, and loss of image/network service.

## Phase 3 — service records and recurrence

- [ ] Build Vehicle Dashboard from detail, overview, upcoming, maintenance and optional latest odometer reading; each card has independent loading/error/empty state.
- [ ] Build paginated Maintenance History and detail via `V/maintenance?page=&pageSize=` and `V/maintenance/{id}`.
- [ ] Build Record/Edit Maintenance form with category/item text, date, mileage, decimal EGP cost and notes. Save `id` and `itemId` from response.
- [ ] Build Scheduling form after a record exists; PUT `V/maintenance-items/{itemId}/schedule`, then GET status/upcoming. Preserve partial-save state if schedule fails.
- [ ] Render backend `OnTrack`, `DueSoon`, `Overdue` and nullable due fields; show “No next service set” when no baseline/interval exists.
- [ ] Test pagination, vehicle-year/date checks, mileage/cost validation, same-item repeated services, status sorting and record delete conflict.

## Phase 4 — mileage, warranty and insights

- [ ] Build Update Mileage/check-in and Odometer History with POST `V/odometer` and paginated GET `V/odometer/history`; refetch dependent cards on success.
- [ ] Test equal, decreasing and negative readings; do not fabricate historical readings from vehicle or maintenance mileage.
- [ ] Build Warranty list/detail/form and deletion via `V/warranties` and `V/maintenance/{recordId}/warranty`; delete warranty before its record.
- [ ] Build Statistics/Expenses from overview, mileage and expenses endpoints with selected year.
- [ ] Render `Exact`, `Estimated`, `Unavailable`, `isPartial`, EGP, empty category/top lists, and `null` mileage as a chart gap.
- [ ] Test 12-month mapping, missing mileage coverage and stale dashboard refresh after writes.

## Phase 5 — alerts and sharing

- [ ] Build per-vehicle Alerts Center using `V/alerts`; aggregate across accessible vehicles in Flutter without fake unread state.
- [ ] Build Notification Settings using GET/PUT `V/notification-settings`; shared-user view is read-only. Do not claim weekly or push delivery works.
- [ ] Build Vehicle Sharing owner invite/list/revoke and recipient invitation inbox/accept/reject.
- [ ] Mark shared vehicles read-only across dashboard/history/insights/settings; hide all write actions and handle server 404 after revocation.
- [ ] Test duplicate/self/unregistered invitation, wrong recipient, rejected/revoked reinvite and independent owner/invitee sessions.

## Release validation

- [ ] Run the collection's happy and failure paths against a disposable configured backend.
- [ ] Verify device-specific base URLs, TLS, secure storage and app lifecycle on iOS Simulator, Android Emulator and at least one physical device.
- [ ] Compare every serialized model with §4 of the handoff; check pagination and empty/error states.
- [ ] Verify no token, password, signing secret or real personal data is logged or committed.
- [ ] Separate feature requests requiring backend changes from Flutter UI completion; see [confirmed gaps](REVIVO_BACKEND_GAPS.md).
