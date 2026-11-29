# IrajeGuard PAM  
### Explainable Privileged Access Management Prototype

<p align="center">
  <b>A full-stack cybersecurity prototype for Just-in-Time privileged access, command risk scoring, real-time monitoring, and audit visibility.</b>
</p>

<p align="center">
  <a href="https://iraje-guard-production.up.railway.app" target="_blank">
    <img src="https://img.shields.io/badge/Live%20Demo-Railway-8b5cf6?style=for-the-badge&logo=railway&logoColor=white" alt="Live Demo" />
  </a>
  <a href="https://github.com/vinit44/IRAJE-GUARD" target="_blank">
    <img src="https://img.shields.io/badge/GitHub-Repository-111827?style=for-the-badge&logo=github&logoColor=white" alt="GitHub Repo" />
  </a>
  <img src="https://img.shields.io/badge/.NET%208-Backend-512bd4?style=for-the-badge&logo=.net&logoColor=white" />
  <img src="https://img.shields.io/badge/React-Frontend-0ea5e9?style=for-the-badge&logo=react&logoColor=white" />
  <img src="https://img.shields.io/badge/MySQL-Database-f59e0b?style=for-the-badge&logo=mysql&logoColor=white" />
  <img src="https://img.shields.io/badge/SignalR-Real--Time-22c55e?style=for-the-badge" />
</p>

---

## 📌 Project Overview

**IrajeGuard PAM** is a full-stack cybersecurity prototype inspired by enterprise **Privileged Access Management (PAM)** solutions used in regulated sectors such as banking, healthcare, telecom, insurance, and defense.

The system allows users to:

- authenticate securely using **HttpOnly cookies**
- request **Just-in-Time (JIT)** privileged sessions
- analyze simulated commands using an **Explainable AI-style risk engine**
- receive **real-time monitoring updates** using SignalR
- track actions through an **asynchronous audit pipeline**
- enforce **Role-Based Access Control (RBAC)** with `401 Unauthorized` and `403 Forbidden`

This project was built to demonstrate practical skills in:

- React.js
- Redux Toolkit
- ASP.NET Core
- Entity Framework Core
- MySQL
- SignalR
- Background Services
- Secure authentication and authorization
- Explainable AI concepts in cybersecurity

---

## 🎯 Problem Statement

In many organizations, privileged access is risky because administrators or developers may receive elevated access for too long, without sufficient monitoring or explanation of risky behavior.

**IrajeGuard PAM solves this by:**

- granting only temporary access
- monitoring high-risk commands
- explaining why a command is risky
- pushing updates live to administrators
- maintaining auditable history for compliance and investigation

---

## 🚀 Key Features

### 1) Secure Authentication & Authorization
- HttpOnly cookie-based authentication
- SameSite=Strict cookie policy
- Role-based access:
  - **Developer**
  - **SuperAdmin**
- Correct use of:
  - `401 Unauthorized`
  - `403 Forbidden`

### 2) Just-in-Time Privileged Sessions
- Start temporary privileged access sessions
- Target systems like:
  - `prod-mysql-01`
  - `fin-core-db`
  - `ad-domain-01`
- Store justification, owner, expiry, and session status in MySQL

### 3) Explainable AI-Style Risk Engine
- Analyze user-entered commands
- Assign risk score from **0 to 100**
- Detect:
  - destructive commands
  - privilege escalation attempts
  - access to sensitive paths
  - off-hours activity
- Return human-readable explanation for every risk score

### 4) Real-Time Monitoring with SignalR
- Live updates pushed to the React dashboard
- Monitor:
  - session creation
  - command execution
  - high-risk alerts
  - session termination

### 5) Async Audit Queue
- Audit events are added to an in-memory queue
- Background worker writes audit events asynchronously
- Demonstrates a **RabbitMQ-style producer-consumer pattern**

### 6) Multilingual Dashboard
- Built using **i18next**
- Supports:
  - English (`EN`)
  - Hindi (`HI`)
  - Marathi (`MR`)

### 7) Admin Visibility & Control
- SuperAdmin can:
  - view all sessions
  - inspect command logs
  - review explainable risk alerts
  - terminate active risky sessions
  - view audit trail

---

## 🏗️ System Architecture

```mermaid
flowchart LR
    A[React Frontend<br/>Redux Toolkit + i18next] --> B[ASP.NET Core Web API]
    B --> C[Cookie Authentication]
    B --> D[RBAC Authorization]
    B --> E[JIT Session Service]
    B --> F[Risk Analysis Engine]
    B --> G[SignalR Hub]
    B --> H[Audit Queue]
    H --> I[Background Audit Worker]
    B --> J[Entity Framework Core]
    J --> K[(MySQL Database)]
    G --> A

    classDef frontend fill:#0ea5e9,color:#ffffff,stroke:#0284c7,stroke-width:2px;
    classDef backend fill:#8b5cf6,color:#ffffff,stroke:#6d28d9,stroke-width:2px;
    classDef service fill:#22c55e,color:#ffffff,stroke:#15803d,stroke-width:2px;
    classDef db fill:#f59e0b,color:#111827,stroke:#d97706,stroke-width:2px;
    classDef worker fill:#ef4444,color:#ffffff,stroke:#b91c1c,stroke-width:2px;

    class A frontend;
    class B,C,D,E,F,G service;
    class H,I worker;
    class J backend;
    class K db;
```

---

## 🔄 Request Flow

```mermaid
sequenceDiagram
    participant U as User
    participant FE as React Frontend
    participant API as ASP.NET Core API
    participant DB as MySQL
    participant HUB as SignalR Hub
    participant Q as Audit Queue
    participant W as Audit Worker

    U->>FE: Login
    FE->>API: POST /api/login
    API->>DB: Validate user
    API-->>FE: Set HttpOnly cookie

    U->>FE: Start JIT session
    FE->>API: POST /api/sessions
    API->>DB: Save session
    API->>Q: Enqueue audit event
    API->>HUB: Broadcast session update
    HUB-->>FE: Live dashboard update

    U->>FE: Analyze command
    FE->>API: POST /api/sessions/{id}/commands
    API->>API: Calculate risk & explanation
    API->>DB: Save command log
    API->>Q: Enqueue audit event
    API->>HUB: Broadcast command/high-risk alert
    HUB-->>FE: Real-time alert update

    W->>Q: Read queued event
    W->>DB: Persist audit event
```

---

## 🧠 Explainable Risk Engine

The command risk engine uses **feature-based heuristic scoring**.

### Risk Features

| Feature | Example | Weight |
|---|---|---:|
| Destructive operation | `drop`, `rm -rf`, `truncate` | 65 |
| Privilege escalation | `sudo`, `chmod 777`, `net user administrator` | 45 |
| Sensitive path or secrets | `/etc/passwd`, `credentials`, `secret`, `token` | 25 |
| Off-hours execution | late-night activity | 10 |

### Risk Formula

```text
Final Risk Score = Min(100, Sum of matched feature weights)
```

### Risk Classification

| Score Range | Category |
|---|---|
| 0 – 39 | Low |
| 40 – 69 | Medium |
| 70 – 100 | High |

### Example

**Command:**  
```bash
DROP TABLE demo_credentials
```

**Possible explanation:**  
- `+65: destructive database operation detected`
- `+25: sensitive credential-related target detected`
- `+10: executed during off-hours`

**Final Risk Score:** `100/100`

This helps explain security decisions clearly, which is useful for both analysts and interview discussions around **Explainable AI in cybersecurity**.

---

## 🗄️ Database Schema

```mermaid
erDiagram
    ad_users ||--o{ privileged_sessions : creates
    privileged_sessions ||--o{ session_command_logs : contains
    ad_users ||--o{ audit_events : performs

    ad_users {
        int id PK
        string username
        string display_name
        string role
        string distinguished_name
        string password_hash
    }

    privileged_sessions {
        int id PK
        int user_id FK
        string target
        string reason
        string status
        int risk
        datetime created_at
        datetime expires_at
    }

    session_command_logs {
        int id PK
        int session_id FK
        string command
        int risk
        string explanation
        datetime created_at
    }

    audit_events {
        int id PK
        int actor_id FK
        string action
        int session_id
        datetime created_at
    }
```

---

## 🖥️ User Roles

### 👨‍💻 Developer
A Developer can:

- log in
- request JIT access
- view own sessions
- analyze commands within own active sessions
- inspect explainable risk output
- view own identity information

### 🛡️ SuperAdmin
A SuperAdmin can:

- view all sessions
- view all command logs
- monitor high-risk activity
- inspect explanations
- terminate active sessions
- view complete audit history

---

## 🧰 Tech Stack

| Layer | Technology |
|---|---|
| Frontend | React.js, Vite |
| State Management | Redux Toolkit |
| Internationalization | i18next, react-i18next |
| Icons/UI | lucide-react |
| Real-Time | SignalR |
| Backend | ASP.NET Core 8 |
| ORM | Entity Framework Core |
| Database | MySQL |
| Authentication | Cookie Authentication |
| Authorization | Role-Based Access Control |
| Background Processing | BackgroundService |
| Async Queue | ConcurrentQueue |
| Deployment | Railway |
| Containerization | Docker |

---

## 📁 Project Structure

```text
IRAJE-GUARD/
│
├── backend/
│   ├── Data/
│   ├── DTOs/
│   ├── Hubs/
│   ├── Models/
│   ├── Services/
│   ├── Program.cs
│   └── IrajeGuard.Api.csproj
│
├── frontend/
│   ├── public/
│   ├── src/
│   │   ├── components/
│   │   ├── pages/
│   │   ├── redux/
│   │   ├── services/
│   │   ├── App.jsx
│   │   ├── i18n.js
│   │   ├── main.jsx
│   │   └── styles.css
│   ├── package.json
│   └── vite.config.js
│
├── screenshots/
├── Dockerfile
├── .dockerignore
├── .gitignore
└── README.md
```

---

## 🌐 Live Demo

- **Live Application:**  
  [https://iraje-guard-production.up.railway.app](https://iraje-guard-production.up.railway.app)

- **GitHub Repository:**  
  [https://github.com/vinit44/IRAJE-GUARD](https://github.com/vinit44/IRAJE-GUARD)

---

## 🔌 Main API Endpoints

### Authentication
| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/login` | Log in and create HttpOnly cookie |
| POST | `/api/logout` | Log out |
| GET | `/api/me` | Get current authenticated user |

### Health
| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/health` | Check database connection |

### Sessions
| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/sessions` | Get sessions |
| POST | `/api/sessions` | Start JIT privileged session |
| POST | `/api/sessions/{id}/terminate` | Terminate a session |

### Commands
| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/commands` | Get command logs |
| POST | `/api/sessions/{id}/commands` | Analyze command and log risk |

### Audit & Admin
| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/audit` | View audit trail |
| GET | `/api/admin/check` | Check SuperAdmin-only access |

### SignalR
| Endpoint | Description |
|---|---|
| `/hubs/monitor` | Live monitoring hub |

---

## 🧪 Demo Accounts

> Passwords are configured through environment variables and are **not stored in GitHub**.

| Username | Role |
|---|---|
| `vinit` | Developer |
| `admin` | SuperAdmin |

---

## ⚙️ Local Setup

### Prerequisites
- .NET 8 SDK
- Node.js 22+
- MySQL 8+
- Git

---

### 1) Clone Repository

```bash
git clone https://github.com/vinit44/IRAJE-GUARD.git
cd IRAJE-GUARD
```

---

### 2) Backend Setup

```powershell
cd backend
dotnet restore
```

Set environment variables:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__Pam = "Server=localhost;Port=3306;Database=irajeguard;User=root;Password=YOUR_MYSQL_PASSWORD"
$env:Demo__DeveloperPassword = "YOUR_DEVELOPER_PASSWORD"
$env:Demo__AdminPassword = "YOUR_ADMIN_PASSWORD"
```

Run backend:

```powershell
dotnet run --no-launch-profile --urls http://localhost:5080
```

---

### 3) Frontend Setup

Open another terminal:

```powershell
cd frontend
npm install
npm run dev
```

Frontend URL:

```text
http://localhost:5173
```

Backend URL:

```text
http://localhost:5080
```

---

## ☁️ Deployment

This project is deployed on **Railway** using:

- **Dockerfile**
- **Railway MySQL**
- **ASP.NET Core backend**
- **built React frontend served through backend**
- **Railway environment variables**

### Production Components
- app service: `IRAJE-GUARD`
- database service: `MySQL`
- public domain: Railway generated domain
- database connection: injected using Railway variables

---

## 🔐 Security Features

- HttpOnly cookie authentication
- SameSite=Strict session cookie
- role-based endpoint protection
- explicit `401` and `403` behavior
- security header check for state-changing requests
- session ownership validation
- session expiry handling
- background audit persistence
- no hardcoded passwords in repository

---

## 📷 Screenshots

> Add screenshots in the `screenshots/` folder and update the paths below.

### Login Page
![Login](screenshots/login.png)

### Developer Dashboard
![Developer Dashboard](screenshots/developer-dashboard.png)

### SuperAdmin Dashboard
![SuperAdmin Dashboard](screenshots/admin-dashboard.png)

### Command Risk Analysis
![Command Analysis](screenshots/command-analysis.png)

### Explainable Risk Modal
![XAI Explanation](screenshots/xai-explanation.png)

### Audit Trail
![Audit Trail](screenshots/audit-trail.png)

---

## 🧭 Interview Explanation Summary

If asked in an interview, you can explain the project like this:

> “IrajeGuard PAM is a privileged access management prototype inspired by enterprise cybersecurity products. It implements secure cookie-based authentication, role-based access control, temporary privileged sessions, explainable command risk scoring, real-time monitoring via SignalR, and asynchronous audit logging. I built it to demonstrate full-stack engineering, secure architecture, and cybersecurity-focused design using React, ASP.NET Core, EF Core, and MySQL.”

---

## 🔮 Future Enhancements

- integrate real LDAP / Active Directory
- add MFA / OTP authentication
- replace in-memory queue with RabbitMQ
- use trained ML anomaly detection models
- add SHAP-style model explanations
- add approval workflow for JIT access
- add session recording & playback
- add command policy enforcement
- export reports for compliance teams
- Docker Compose support for local setup

---

## 👨‍💻 Author

**Vinit Dabholkar**  
MCA Student | Software Developer | Cybersecurity & AI/ML Enthusiast

- GitHub: [vinit44](https://github.com/vinit44)

---

## 📄 License

This project is an **independent educational prototype** created for learning, portfolio presentation, and interview demonstration.

It is **not an official Iraje Software product**.