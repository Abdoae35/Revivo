# Revivo API endpoint index

39 mapped business endpoints, audited 18 November 2026. See [the complete Flutter/backend handoff](REVIVO_FLUTTER_BACKEND_HANDOFF.md#3-complete-api-reference) for exact fields, status codes, errors, examples and screen integration. `P` public; `A` JWT required; `O` owner; `R` owner or accepted share; recipient access is checked by invitation identity. The development-only framework route `/openapi/v1.json` is not a business endpoint.

| # | Method | Route | Authorization | Purpose / Flutter use |
|---:|---|---|---|---|
| 1 | POST | `/api/auth/register` | P | Register submit; then show login, no token yet |
| 2 | POST | `/api/auth/login` | P | Login submit; securely store token |
| 3 | GET | `/api/auth/me` | A | Bootstrap Account and owner identity |
| 4 | GET | `/api/car-catalog/makes` | P | Populate/search make picker |
| 5 | GET | `/api/car-catalog/models` | P | Populate model picker after make |
| 6 | GET | `/api/car-catalog/models/{modelId}/years` | P | Populate year picker |
| 7 | GET | `/api/car-catalog/car-image` | P | Vehicle image preview; retain attribution with image |
| 8 | POST | `/api/vehicles` | A,O | Add Vehicle save; add to owned garage |
| 9 | GET | `/api/vehicles` | A,O | Owned Garage list |
| 10 | GET | `/api/vehicles/{id}` | A,R | Vehicle dashboard detail |
| 11 | PUT | `/api/vehicles/{id}` | A,O | Edit vehicle, refresh dashboard |
| 12 | DELETE | `/api/vehicles/{id}` | A,O | Delete confirmation, remove from garage |
| 13 | GET | `/api/vehicles/shared` | A, recipient | Shared Garage list |
| 14 | POST | `/api/vehicles/{vehicleId}/shares` | A,O | Sharing invite submit |
| 15 | GET | `/api/vehicles/{vehicleId}/shares` | A,O | Sharing management |
| 16 | DELETE | `/api/vehicles/{vehicleId}/shares/{shareId}` | A,O | Revoke, remove access row |
| 17 | GET | `/api/vehicle-invitations` | A, recipient | Invitation inbox |
| 18 | POST | `/api/vehicle-invitations/{shareId}/accept` | A, recipient | Accept, refetch shared garage |
| 19 | POST | `/api/vehicle-invitations/{shareId}/reject` | A, recipient | Reject, remove inbox card |
| 20 | POST | `/api/vehicles/{vehicleId}/odometer` | A,O | Check-in, refresh vehicle/status/statistics |
| 21 | GET | `/api/vehicles/{vehicleId}/odometer/history` | A,R | Paginated odometer history |
| 22 | POST | `/api/vehicles/{vehicleId}/maintenance` | A,O | Record service; save `itemId`, refresh mileage/history |
| 23 | GET | `/api/vehicles/{vehicleId}/maintenance` | A,R | Paginated history |
| 24 | GET | `/api/vehicles/{vehicleId}/maintenance/{id}` | A,R | Record detail |
| 25 | PUT | `/api/vehicles/{vehicleId}/maintenance/{id}` | A,O | Edit record, refresh derived data |
| 26 | DELETE | `/api/vehicles/{vehicleId}/maintenance/{id}` | A,O | Delete record after warranty removal |
| 27 | PUT | `/api/vehicles/{vehicleId}/maintenance-items/{itemId}/schedule` | A,O | Save recurrence after record |
| 28 | GET | `/api/vehicles/{vehicleId}/maintenance-status` | A,R | Schedule overview |
| 29 | GET | `/api/vehicles/{vehicleId}/upcoming-maintenance` | A,R | Upcoming timeline |
| 30 | PUT | `/api/vehicles/{vehicleId}/maintenance/{recordId}/warranty` | A,O | Warranty form save |
| 31 | GET | `/api/vehicles/{vehicleId}/warranties` | A,R | Warranty list |
| 32 | GET | `/api/vehicles/{vehicleId}/maintenance/{recordId}/warranty` | A,R | Warranty detail |
| 33 | DELETE | `/api/vehicles/{vehicleId}/maintenance/{recordId}/warranty` | A,O | Remove warranty, permit record delete |
| 34 | GET | `/api/vehicles/{vehicleId}/notification-settings` | A,R | Settings display |
| 35 | PUT | `/api/vehicles/{vehicleId}/notification-settings` | A,O | Save owner preferences |
| 36 | GET | `/api/vehicles/{vehicleId}/alerts` | A,R | Per-vehicle alert list |
| 37 | GET | `/api/vehicles/{vehicleId}/statistics/overview` | A,R | Dashboard/Insights summary |
| 38 | GET | `/api/vehicles/{vehicleId}/statistics/mileage` | A,R | Driving chart |
| 39 | GET | `/api/vehicles/{vehicleId}/statistics/expenses` | A,R | Spending chart |
