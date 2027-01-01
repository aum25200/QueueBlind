# Architecture

The API depends on Application and Infrastructure. Application depends on Domain. Infrastructure implements persistence and coordinates queue calculations. Domain has no framework dependencies.

```mermaid
flowchart LR
  UI[Angular] --> API[ASP.NET Core API]
  CV[Python detector] -->|device key| API
  API --> Engine[Queue engine and predictor]
  API --> DB[(PostgreSQL)]
  Worker[Background worker] --> DB
  Worker --> Hub[SignalR hub]
  Hub --> UI
```

The worker refreshes areas every 30 seconds. PostgreSQL advisory transaction locks serialize refreshes per area across replicas. SignalR groups carry public area and location updates. Device credentials are scoped to one camera and stored as SHA-256 hashes.
