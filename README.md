# QueueBlind

**Know the queue before you reach the queue.**

QueueBlind helps visitors compare service locations using current queue counts and estimated waiting times. It combines camera counts, staff updates and visitor reports, with freshness and quality checks.

## Features

- Search and filter locations, compare waits and inspect queue history.
- Register, save locations, report queues and subscribe to threshold alerts.
- Staff manage assigned queues, counters and service duration, and monitor camera health.
- Administrators manage their organization, locations, staff, cameras and reports, and review analytics and audit logs.
- SignalR delivers queue updates to subscribed browsers.
- A Python detector supports local video, YOLO person detection, tracking and configurable queue zones.

## Technology

.NET 11, ASP.NET Core Identity, JWT, EF Core, PostgreSQL, SignalR, Angular 22, TypeScript, Python and OpenCV. The backend uses separate Domain, Application, Infrastructure and API projects.

## Project layout

```text
QueueBlind/
  Backend/          API, Application, Domain, Infrastructure and solution
  Frontend/         Angular application and Nginx configuration
  ComputerVision/   Detector, tracking, queue zones and integration
  Tests/            Unit and PostgreSQL-backed integration tests
  docs/             Architecture, database, API and screenshots
  docker-compose.yml
  render.yaml
```

## Architecture

```mermaid
flowchart LR
  UI[Angular] --> API[ASP.NET Core API]
  CV[Python detector] -->|device key| API
  API --> Engine[Queue engine and predictor]
  API --> DB[(PostgreSQL)]
  Worker[Background service] --> DB
  Worker --> Hub[SignalR]
  Hub --> UI
```

## Run locally with Docker

Install Docker with Compose, then run from this directory.

```sh
docker compose up --build
```

Open http://localhost:4200. The API is at http://localhost:5000 and OpenAPI at http://localhost:5000/openapi/v1.json. Development startup applies migrations and seeds the [Thane 400604 directory](docs/thane-400604.md). Local development accounts are `admin@queueblind.local`, `staff@queueblind.local` and `visitor@queueblind.local`, all with password `QueueBlindDemo!2027`. These credentials are for local development only.

The directory has no live queue feed by default. Verify service areas and counters with the location operator, then submit real staff or visitor observations or connect an authorized camera.

## Run without Docker

Install the .NET 11 SDK, Node.js 26, PostgreSQL 17 or later and Python 3.12. Create a PostgreSQL database and user matching the development connection string, or set `ConnectionStrings__QueueDb` to your own connection string.

```sh
dotnet restore Backend/QueueBlind.sln
dotnet build Backend/QueueBlind.sln
```

Set `ASPNETCORE_ENVIRONMENT=Development` before starting the API to enable local migrations and seed data. In PowerShell, run the following from the project root.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project Backend/QueueBlind.API --no-launch-profile --urls http://localhost:5000
```

In a second terminal, from the project root,

```sh
cd Frontend/queueblind-frontend
npm ci
npm start
```

The frontend defaults to http://localhost:5000. Set `API_URL` during `npm run build` to configure a deployed API address. Set `Cors__Origins__0` on the API to the frontend origin.

## Computer vision

Synthetic counting needs only Python.

```sh
cd ComputerVision
python main.py --synthetic --frames 20
python -m unittest discover -s tests -v
```

For video, install the requirements in a virtual environment and supply a locally provisioned YOLO weights file.

```sh
python -m pip install -r requirements.txt
python main.py --video sample.mp4 --weights /path/to/model.pt --zone '[[0,0],[640,0],[640,480],[0,480]]'
```

Register a camera in the administration workspace. Copy the one-time key and set `QUEUEBLIND_API`, `QUEUEBLIND_DEVICE_ID` and `QUEUEBLIND_DEVICE_KEY` in the detector environment. Add `--send` to transmit counts. For Compose, set the device ID and key in `.env` and run `docker compose --profile vision up --build`. The vision container uses synthetic boxes by default. Video is processed in memory and is never uploaded by the detector.

Ultralytics and model weights have licensing terms that must be reviewed for your deployment. Provision weights and footage you are authorized to use.

## Testing

```sh
cd Backend
dotnet test QueueBlind.sln
```

Integration tests require a running seeded development API. Set `QUEUEBLIND_TEST_URL` to its base URL. Database isolation and workflow tests additionally require `QUEUEBLIND_TEST_DB` pointing to the same disposable database. Tests without these settings are skipped.

```sh
cd Frontend/queueblind-frontend
npm run build
```

## Deployment

- **Neon** — supply a TLS-enabled PostgreSQL connection string through `ConnectionStrings__QueueDb`. Keep credentials in the hosting secret store.
- **Render** — use `render.yaml` and set the database connection and `Cors__Origins__0`. Supply a random `Jwt__Key` of at least 32 bytes. `Database__Migrate=true` applies migrations on startup. For the initial administrator set `Bootstrap__AdminEmail`, `Bootstrap__AdminPassword` and `Bootstrap__Organization`, then remove the password from the environment after provisioning. Repeat with a new email and organization to provision another tenant.
- **Vercel** — set the project root to `Frontend/queueblind-frontend`, use `npm run build`, output `dist/queueblind/browser`, and set `API_URL` to the HTTPS API URL. The included configuration handles client-side routes.

## Queue calculations

The engine weights camera, staff and visitor signals at 0.50, 0.35 and 0.15 before quality, historical agreement and time decay adjustments. Visitor reports use a recent per-user median. Signals older than 30 minutes are excluded. Confidence is a heuristic score and has no calibrated probability interpretation. Wait predictions use queue length, service duration and active counters, with optional historical actuals and measured departure rates. Prediction accuracy is exposed in administrator analytics.

Configure `QueueEngine__MaxAgeMinutes`, `QueueEngine__HalfLifeMinutes` and source weights to tune fusion. Optional `Retention__Days` values of 30 or greater enable daily deletion of old observations and their linked reports and detection events, in batches of 1,000. Retention is disabled by default. Review retention requirements before enabling it.

## Screenshots

The screenshot shows an earlier development dataset. The current directory contains Thane listings.

![QueueBlind location overview](docs/screenshots/overview.png)

## Further documentation

See [architecture](docs/architecture/README.md), [database](docs/database/README.md), [API](docs/api/README.md) and [development progress](DEVELOPMENT_PROGRESS.md).

## Limitations

Camera accuracy depends on placement, occlusion, model weights and zone calibration. The mathematical prediction and confidence heuristics require field validation. Device secrets must be provisioned securely. Production deployments should add operational monitoring, backups, secret rotation and distributed rate limiting. Cloud deployment and physical camera validation require external access.
