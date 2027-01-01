# API

OpenAPI is served at /openapi/v1.json. JSON requests use camelCase. Authenticated requests use an Authorization Bearer token.

- /api/auth/register, /login, /profile, /saved, /alerts and /notifications manage visitor sessions.
- /api/locations supports search, category, page, size and `sort=wait`. Provide both latitude and longitude to order by proximity. /api/locations/{id} returns areas and statuses.
- /api/locations/areas/{id}/reports accepts visitor counts and optional wait minutes. /staff accepts staff counts.
- /api/locations/areas/{id}/history and /api/areas/{id}/status and /predictions expose public history and current estimates.
- /api/areas/{id}/duration, /departure-rate and /counters/{counter} require assigned staff or an organization administrator.
- /api/camera/{id}/observations requires X-Device-Key.
- /api/admin contains organization, location, area, counter, staff, camera, report, analytics and audit operations.
- /hubs/queue supports SubscribeArea and SubscribeLocation. Events are QueueUpdated, WaitTimeChanged, QueueAlert and LocationStatusChanged.

See OpenAPI for request schemas and validation responses.
