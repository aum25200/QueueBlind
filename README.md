# QueueBlind
### Know the queue before you reach the queue.

**QueueBlind** is an intelligent queue monitoring and waiting-time estimation platform designed to help people make informed decisions before visiting crowded service locations.

It combines camera-based people detection, staff updates and visitor-submitted reports to estimate queue lengths and waiting times. Visitors can compare service locations, monitor queue conditions and receive alerts, while staff and administrators manage queues, service counters and monitoring infrastructure.

The platform uses real-time communication, historical observations and confidence-based signal processing to provide more reliable queue information.

---

## Problem Statement

People often spend significant time waiting in queues at hospitals, government offices, banks and other public service locations because they have no reliable way to check current crowd conditions before arriving.

Existing queue management approaches frequently lack real-time visibility, making it difficult for visitors to choose less crowded locations or plan their visits efficiently.

QueueBlind addresses this problem by combining multiple sources of queue information into a centralized platform that provides:

- Visibility into current queue conditions.
- Estimated waiting times before reaching a location.
- Comparisons between different service locations.
- Real-time queue updates and threshold alerts.
- Administrative tools for monitoring and managing service operations.

## Key Features

### Visitor Portal
- Search and filter available service locations.
- Compare queue lengths and estimated waiting times.
- View historical queue activity and trends.
- Register and securely authenticate.
- Save frequently visited locations.
- Submit queue observations and reports.
- Subscribe to queue threshold notifications.

### Staff Management
- Manage assigned service locations and queues.
- Update queue counts and service durations.
- Manage active service counters.
- Monitor camera connectivity and device health.

### Administration Dashboard
- Manage organizations and service locations.
- Manage staff accounts and assignments.
- Register and configure monitoring cameras.
- Review visitor reports and queue observations.
- Monitor queue analytics and prediction accuracy.
- Access administrative audit logs.

### Intelligent Queue Monitoring
- Camera-based person detection using YOLO.
- Object tracking and configurable queue zones.
- Combine camera, staff and visitor observations.
- Apply signal freshness and quality adjustments.
- Estimate waiting times using queue length, service duration and active counters.
- Maintain historical queue observations for analytics.

### Real-Time Communication
- SignalR-powered queue updates.
- Live updates for subscribed browsers.
- Background processing for queue monitoring and notifications.

---

## Technology Stack

| Category | Technologies |
|---|---|
| Frontend | Angular 22, TypeScript |
| Backend | ASP.NET Core Web API, .NET 11 |
| Architecture | Clean Architecture |
| Database | PostgreSQL |
| ORM | Entity Framework Core |
| Authentication | ASP.NET Core Identity, JWT |
| Authorization | Role-Based Access Control |
| Real-Time Communication | SignalR |
| Computer Vision | Python, OpenCV, YOLO |
| Object Tracking | Tracking-based detection |
| API Documentation | OpenAPI |
| Testing | xUnit, Integration Testing |
| Containerization | Docker, Docker Compose |
| Frontend Deployment | Vercel |
| Backend Deployment | Render |
| Database Hosting | Neon PostgreSQL |

---

## System Architecture

QueueBlind follows a layered backend architecture that separates business logic, application workflows, infrastructure and API responsibilities.

```mermaid
flowchart TB
    Visitor[Visitor]
    Staff[Staff]
    Admin[Administrator]

    Frontend[Angular Frontend]
    API[ASP.NET Core Web API]

    Domain[Domain Layer]
    Application[Application Layer]
    Infrastructure[Infrastructure Layer]

    Database[(PostgreSQL)]
    CV[Python Computer Vision]
    Engine[Queue Processing and Prediction Engine]
    Worker[Background Services]
    SignalR[SignalR Hub]

    Visitor --> Frontend
    Staff --> Frontend
    Admin --> Frontend

    Frontend <--> API
    API --> Application
    Application --> Domain
    Application --> Infrastructure

    Infrastructure --> Database

    CV -->|Authenticated device observations| API
    API --> Engine
    Engine --> Database

    Worker --> Database
    Worker --> SignalR
    SignalR --> Frontend
```

### Backend Architecture

The backend is organized into four primary projects:

- **Domain:** Core entities, business rules and domain models.
- **Application:** Application workflows, services and business operations.
- **Infrastructure:** Database access, Entity Framework Core and external integrations.
- **API:** HTTP endpoints, authentication, authorization and real-time communication.

This separation improves maintainability, testability and the ability to extend the platform.

---

## Project Structure

```text
QueueBlind/
│
├── Backend/
│   ├── QueueBlind.API/
│   ├── QueueBlind.Application/
│   ├── QueueBlind.Domain/
│   ├── QueueBlind.Infrastructure/
│   └── QueueBlind.sln
│
├── Frontend/
│   └── queueblind-frontend/
│
├── ComputerVision/
│   ├── main.py
│   ├── tests/
│   └── requirements.txt
│
├── Tests/
│
├── docs/
│   ├── architecture/
│   ├── database/
│   ├── api/
│   └── thane-400604.md
│
├── docker-compose.yml
├── render.yaml
├── DEVELOPMENT_PROGRESS.md
└── README.md
```

---

## Getting Started

### Prerequisites

Install the following tools:

- .NET 11 SDK
- Node.js 26
- PostgreSQL 17 or later
- Docker Desktop with Docker Compose
- Python 3.12 (for computer vision)

### Run Using Docker

Clone the repository:

```bash
git clone https://github.com/aum25200/QueueBlind.git
cd QueueBlind
```

Start the application:

```bash
docker compose up --build
```

Once the containers are running, access:

| Service | URL |
|---|---|
| Frontend | http://localhost:4200 |
| Backend API | http://localhost:5000 |
| OpenAPI | http://localhost:5000/openapi/v1.json |

Development startup applies database migrations and seeds the local Thane 400604 service directory.

**Development accounts:**

| Role | Email |
|---|---|
| Administrator | admin@queueblind.local |
| Staff | staff@queueblind.local |
| Visitor | visitor@queueblind.local |

Local development password for all three accounts:

`QueueBlindDemo!2027`

These credentials are intended exclusively for local development.

The seeded directory does not contain a live queue feed by default. Real observations require staff or visitor submissions or an authorized camera connection.

---

## Running Without Docker

### 1. Backend Setup

Restore dependencies:

```bash
dotnet restore Backend/QueueBlind.sln
```

Build the solution:

```bash
dotnet build Backend/QueueBlind.sln
```

Configure the PostgreSQL connection string using:

```text
ConnectionStrings__QueueDb
```

Enable the development environment:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

Start the API:

```powershell
dotnet run --project Backend/QueueBlind.API --no-launch-profile --urls http://localhost:5000
```

### 2. Frontend Setup

Open another terminal:

```bash
cd Frontend/queueblind-frontend
npm ci
npm start
```

Configure the API address through `API_URL` during production builds.

Configure the backend CORS origin using:

```text
Cors__Origins__0
```

---

## Computer Vision Integration

QueueBlind includes a Python-based computer vision component for detecting and monitoring people in queue zones.

The detector supports:

- YOLO-based person detection.
- Object tracking.
- Configurable queue detection zones.
- Local video processing.
- Synthetic detection for testing.
- Authenticated communication with the backend.

### Run Synthetic Detection

```bash
cd ComputerVision
python main.py --synthetic --frames 20
```

Run computer vision unit tests:

```bash
python -m unittest discover -s tests -v
```

### Run Video-Based Detection

Install dependencies:

```bash
python -m pip install -r requirements.txt
```

Execute the detector:

```bash
python main.py --video sample.mp4 --weights /path/to/model.pt --zone '[[0,0],[640,0],[640,480],[0,480]]'
```

To transmit detection results, configure:

```text
QUEUEBLIND_API
QUEUEBLIND_DEVICE_ID
QUEUEBLIND_DEVICE_KEY
```

Then run the detector with the `--send` option.

Video is processed in memory and is not uploaded by the detector.

**Note:** YOLO and model weights have their own licensing requirements. Use appropriately licensed weights and authorized video footage.

---

## Queue Estimation Engine

One of QueueBlind's core components is its multi-source queue estimation engine.

Instead of relying on a single source, the system combines three observation sources:

| Observation Source | Base Weight |
|---|---:|
| Camera Detection | 50% |
| Staff Updates | 35% |
| Visitor Reports | 15% |

The engine further considers:

- Observation freshness.
- Signal quality.
- Historical agreement.
- Time-based decay.
- Recent per-user median visitor reports.

Observations older than 30 minutes are excluded by default.

### Waiting-Time Prediction

Estimated waiting times consider:

- Current queue length.
- Average service duration.
- Number of active service counters.
- Optional historical actual waiting times.
- Measured departure rates.

The system also exposes prediction accuracy through administrator analytics.

Confidence scores are heuristic indicators and should not be interpreted as calibrated statistical probabilities.

---

## Testing

QueueBlind includes backend unit tests, integration tests and computer vision tests.

### Backend Tests

```bash
cd Backend
dotnet test QueueBlind.sln
```

Integration tests require a running seeded development API.

Configure:

```text
QUEUEBLIND_TEST_URL
QUEUEBLIND_TEST_DB
```

Database workflow tests use a disposable PostgreSQL database to validate database-backed operations and isolation.

Tests requiring external services or test configuration are skipped when the required settings are unavailable.

### Frontend Build

```bash
cd Frontend/queueblind-frontend
npm run build
```

### Computer Vision Tests

```bash
cd ComputerVision
python -m unittest discover -s tests -v
```

---

## Deployment

QueueBlind supports deployment using cloud hosting services.

| Platform | Responsibility |
|---|---|
| Vercel | Angular frontend hosting |
| Render | ASP.NET Core backend hosting |
| Neon | PostgreSQL database hosting |

### Neon PostgreSQL

Provide a TLS-enabled PostgreSQL connection string using:

```text
ConnectionStrings__QueueDb
```

Keep database credentials in the hosting provider's secure environment-variable settings.

### Render Backend

The repository includes `render.yaml` for deployment configuration.

Configure the following environment variables:

```text
ConnectionStrings__QueueDb
Cors__Origins__0
Jwt__Key
Database__Migrate
```

Set:

```text
Database__Migrate=true
```

For initial administrator provisioning:

```text
Bootstrap__AdminEmail
Bootstrap__AdminPassword
Bootstrap__Organization
```

Remove the bootstrap password from the environment after provisioning the administrator.

### Vercel Frontend

Configure the Vercel project:

| Setting | Value |
|---|---|
| Root Directory | `Frontend/queueblind-frontend` |
| Build Command | `npm run build` |
| Output Directory | `dist/queueblind/browser` |
| Environment Variable | `API_URL` |

Set `API_URL` to the deployed HTTPS backend address.

The included frontend configuration supports client-side routing.

---

## Security and Data Management

QueueBlind incorporates security and data-management practices including:

- JWT-based authentication.
- ASP.NET Core Identity.
- Role-based authorization.
- Authenticated camera device communication.
- Organization-based data isolation.
- Audit logging for administrative activities.
- Configurable observation retention.

Optional data retention can be configured using:

```text
Retention__Days
```

Retention values of 30 days or greater enable daily cleanup of older observations and linked reports and detection events in batches of 1,000.

Retention is disabled by default.

Production deployments should additionally implement appropriate monitoring, database backups, secret rotation and distributed rate limiting.

---

## Current Limitations

- Camera detection accuracy depends on camera placement, occlusion, model weights and queue-zone calibration.
- Queue predictions and confidence scores require validation against real-world observations.
- Real-time camera monitoring requires authorized and correctly provisioned devices.
- The default seeded service directory does not provide live queue observations.
- Production deployments require operational monitoring, backups and secure secret management.
- Real-world camera validation requires access to authorized camera infrastructure and footage.

---

## Documentation

Additional technical documentation is available in the repository:

- `docs/architecture/README.md` – System architecture and component design.
- `docs/database/README.md` – Database structure and design.
- `docs/api/README.md` – API documentation.
- `docs/thane-400604.md` – Seeded service location directory.
- `DEVELOPMENT_PROGRESS.md` – Development progress and implementation details.

---

## Project Objective

QueueBlind aims to make everyday service visits more predictable by providing visibility into queue conditions before people arrive.

By combining computer vision, real-time communication, multi-source data processing and intelligent waiting-time estimation, the platform demonstrates how modern software engineering can solve a practical problem affecting public service accessibility and time management.

**QueueBlind — Make informed visits. Spend less time waiting.**
