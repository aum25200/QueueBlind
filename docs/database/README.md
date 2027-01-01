# Database

EF Core maps Identity users and roles plus organizations, locations, service areas, counters, observations, snapshots, predictions, reports, staff updates, cameras, detection events, subscriptions, notifications and audit records. Location ownership determines tenant scope. User-location rows store saved and assigned locations.

Migrations live in Backend/QueueBlind.Infrastructure/Migrations. Apply with `dotnet ef database update --project QueueBlind.Infrastructure --startup-project QueueBlind.API` from Backend. Use a TLS-enabled PostgreSQL connection string for Neon. Back up production databases before applying migrations.
