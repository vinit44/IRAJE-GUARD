# IrajeGuard PAM

### Explainable Privileged Access Management Prototype

IrajeGuard PAM is a full-stack cybersecurity prototype
designed to monitor privileged access, assess command
risk and provide real-time security notifications.

This is an independent educational project inspired
by enterprise Privileged Access Management systems.
It is not an official Iraje Software product.

## Developer

Vinit Dabholkar
MCA - NMITD
B.Sc. Information Technology

## Key Features

- HttpOnly cookie-based authentication
- Role-Based Access Control (RBAC)
- Developer and SuperAdmin roles
- HTTP 401 and 403 authorization
- Mock LDAP and Active Directory identity mapping
- Just-in-Time privileged sessions
- Automatic 15-minute session expiry
- Explainable command risk assessment
- Real-time monitoring using SignalR
- Administrator session termination
- Asynchronous audit logging
- RabbitMQ-style producer-consumer architecture
- Multilingual dashboard: English, Hindi and Marathi

## Technology Stack

| Layer | Technology |
|---|---|
| Frontend | React.js, Vite |
| State Management | Redux Toolkit |
| Backend | C#, ASP.NET Core 8 |
| ORM | Entity Framework Core |
| Database | MySQL |
| Real-Time Communication | SignalR |
| Background Processing | BackgroundService |
| Message Queue | ConcurrentQueue |
| Internationalization | i18next |
| Authentication | HttpOnly Cookies |
| Authorization | RBAC |
| Risk Analysis | Explainable Rule-Based Engine |

## System Architecture

```mermaid
flowchart TD
    A[React Dashboard] --> B[ASP.NET Core REST API]
    B --> C[Authentication and RBAC]
    B --> D[JIT Session Management]
    B --> E[Explainable Risk Engine]
    B --> F[Entity Framework Core]
    F --> G[(MySQL Database)]
    B --> H[SignalR Hub]
    H --> A
    B --> I[ConcurrentQueue]
    I --> J[Background Audit Worker]
    J --> G
```

## Database Tables

- ad_users
- privileged_sessions
- session_command_logs
- audit_events

## Explainable Risk Engine

The command risk engine identifies security signals
and assigns configurable risk weights.

| Risk Feature | Weight |
|---|---:|
| Destructive Operation | 65 |
| Privilege Modification | 45 |
| Sensitive Resource | 25 |
| Off-Hours Activity | 10 |

Final Risk = Minimum of 100 and total feature weights.

Risk Classification:

- Low: 0-39
- Medium: 40-69
- High: 70-100

The application provides human-readable explanations
for each detected risk contribution.

The current engine is rule-based and is not a trained
machine learning model.

## User Roles

### Developer

- Request temporary privileged access
- View personal sessions
- Analyze simulated commands
- View personal risk alerts
- Inspect directory identity

### SuperAdmin

- Monitor all privileged sessions
- Inspect command history
- Review high-risk alerts
- Terminate active sessions
- View global audit records

## Installation

### Prerequisites

- .NET 8 SDK
- Node.js 22
- MySQL Server 8
- Git

### Database Setup

Create the MySQL database:

```sql
CREATE DATABASE IF NOT EXISTS irajeguard;
```

Entity Framework Core creates the required tables
when the database is empty.

### Backend Setup

Open PowerShell:

```powershell
cd backend

dotnet restore

$env:ASPNETCORE_ENVIRONMENT = "Development"

$password = Read-Host "Enter MySQL password"

$env:ConnectionStrings__Pam = "Server=localhost;Port=3306;Database=irajeguard;User=root;Password=$password"

Remove-Variable password

$env:Demo__DeveloperPassword = Read-Host "Enter Developer password"

$env:Demo__AdminPassword = Read-Host "Enter SuperAdmin password"

dotnet run --no-launch-profile --urls http://localhost:5080
```

Demo account passwords must contain at least 12
characters when users are first created.

Existing seeded account passwords remain unchanged.

### Frontend Setup

Open a separate terminal:

```powershell
cd frontend

npm install

npm run dev
```

Application URL:

http://localhost:5173

Backend API:

http://localhost:5080

## Demo Accounts

| Username | Role |
|---|---|
| vinit | Developer |
| admin | SuperAdmin |

Passwords are configured locally and are not
included in the repository.

## Security Features

- Password hashing
- HttpOnly authentication cookies
- SameSite Strict cookie policy
- Role-based endpoint authorization
- Session ownership verification
- Automatic access expiry
- Custom-header CSRF defense
- Restricted real-time notifications
- Persistent command and audit records

## Prototype Limitations

- Commands are simulated and never executed.
- Active Directory identities are mocked.
- RabbitMQ is represented by an in-memory queue.
- The risk engine uses explainable heuristic rules.
- Pending audit messages may be lost on restart.
- Production deployment requires further security
  hardening and comprehensive testing.

## Future Enhancements

- Real LDAP / Active Directory integration
- RabbitMQ message broker integration
- Multi-Factor Authentication
- Enterprise credential vault
- Approval-based privileged access
- Isolation Forest anomaly detection
- SHAP-based ML explanations
- Session recording and playback
- Durable audit processing
- Docker-based deployment

## Project Objective

To demonstrate enterprise full-stack development,
identity security, real-time communication,
asynchronous processing and explainable security
risk assessment using the ASP.NET Core ecosystem.