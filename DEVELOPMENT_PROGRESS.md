# Development progress

## Implemented

- Layered .NET API with Identity, JWT, role authorization and tenant-scoped management.
- PostgreSQL persistence with four EF Core migrations, relationships, indexes and development seeding.
- Weighted queue fusion, freshness decay, outlier filtering, historical agreement, confidence scoring and wait prediction.
- Visitor reports, saved locations, threshold alerts and notifications.
- Staff queue, counter, duration and departure-rate updates, camera health monitoring.
- Administrator organization, location, staff, camera, moderation, analytics and audit workflows.
- SignalR publishing and background aggregation, device health checks and optional retention cleanup.
- Responsive Angular application with discovery, queue details, history charts and role workspaces.
- Python YOLO adapter, OpenCV video processing, tracking, queue zones and authenticated ingestion.
- Docker Compose, Render and Vercel configuration, environment templates and documentation.

## Verification

- .NET solution restore and build succeeded with SDK 11.0.101.
- Angular 22 production build succeeded.
- Six xUnit unit tests and four PostgreSQL-backed API integration tests passed.
- Live SignalR client smoke test received a queue update.
- Two Python tracking tests, syntax compilation and dependency checks passed.
- YOLO processed a locally generated video from the official Ultralytics sample image. Its count reached the API and prediction engine through authenticated device ingestion.
- Docker Compose configuration validation passed. The Docker daemon was unavailable, so container builds and startup remain unverified.
- The overview screenshot was captured from the running application with seeded data.

## Limitations and next tasks

- Validate Docker images and Compose startup on a machine with a running Docker daemon.
- Deploy to Render, Vercel and Neon using the environment variables in the README. Cloud credentials were unavailable.
- Evaluate authorized real camera footage, zone placement and detection accuracy. The YOLO smoke test used a video generated from a sample image.
- Calibrate queue confidence and wait predictions against observed outcomes. The current model is heuristic.
- Review deployment security, retention policy, monitoring, backup and distributed rate limiting before production use.
