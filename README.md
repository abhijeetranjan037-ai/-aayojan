# Aayojan — Event Management System (XYZ Events Pvt Ltd)

**Aayojan** is a full-stack Event Management System built with **ASP.NET Core Web API (.NET 11 / Clean Architecture)**, **EF Core + SQL Server**, **ASP.NET Core Identity + JWT**, and **React + TypeScript (Vite)** for **XYZ Events Pvt Ltd**.

It replaces manual Excel/email/Teams event coordination with role-secured event publishing, duplicate-free bookings, capacity control, automatic waitlist promotion, notifications, and attendance/executive reporting.

---

## Key Features by Role

| Role | Capabilities |
| :--- | :--- |
| **Participant** | Self-register, login/reset password, update profile, browse/filter published events, book seats or join waitlist, cancel bookings, view booking history & notifications |
| **Event Organiser** | Create draft events, edit/publish/cancel/complete own events, track seat occupancy & waitlists, view participant rosters, mark attendance, send reminders, view attendance reports |
| **Super Admin** | Full system visibility, manage users and roles (`Admin`, `Organiser`, `Participant`), activate/deactivate accounts, manage event categories, view org-wide dashboards & reports |

---

## Tech Stack

- **Backend:** ASP.NET Core Web API (`net11.0`), Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`), Repository + Unit of Work, FluentValidation, Global Exception Middleware, Swashbuckle Swagger (Bearer JWT), EF Core Health Check (`/health`)
- **Database:** Entity Framework Core + SQL Server Express (local) / Azure SQL (cloud)
- **Authentication:** ASP.NET Core Identity + JWT Bearer + Refresh Token Rotation
- **Frontend:** React 18 + TypeScript + Vite, React Router, Axios (with automatic JWT attach & refresh interceptor), responsive CSS layout
- **Testing:** xUnit + Moq + FluentAssertions (`23` unit tests)
- **CI/CD:** GitHub Actions (`ci.yml` & `deploy.yml`)

---

## Repository Structure

```text
├── .github/
│   ├── workflows/
│   │   ├── ci.yml
│   │   └── deploy.yml
│   └── pull_request_template.md
├── docs/
│   ├── architecture.md
│   ├── azure-deployment.md        # Added in Phase 4
│   └── screenshots/
├── frontend/                      # React + TypeScript (Vite) SPA
│   ├── src/
│   │   ├── api/
│   │   ├── components/
│   │   ├── context/
│   │   ├── pages/
│   │   ├── styles/
│   │   └── types/
│   ├── package.json
│   └── vite.config.ts
├── src/
│   ├── EventManagement.Domain/
│   ├── EventManagement.Application/
│   ├── EventManagement.Infrastructure/
│   └── EventManagement.API/
├── tests/
│   └── EventManagement.UnitTests/
├── Aayojan.sln
├── .gitignore
└── README.md
```

---

## Entity-Relationship (ER) Diagram

```mermaid
erDiagram
    ApplicationUser ||--o{ Event : "organises"
    ApplicationUser ||--o{ Booking : "places"
    ApplicationUser ||--o{ Notification : "receives"
    ApplicationUser ||--o{ RefreshToken : "owns"
    EventCategory ||--o{ Event : "categorises"
    Event ||--o{ Booking : "has"
    Event ||--o{ Notification : "triggers"

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string Department
        string JobTitle
        bool IsActive
    }
    EventCategory {
        int Id PK
        string Name
        string Slug UK
        bool IsActive
    }
    Event {
        int Id PK
        string Title
        string Location
        bool IsVirtual
        datetime StartDateUtc
        datetime EndDateUtc
        int Capacity
        int Status
        int CategoryId FK
        string OrganiserId FK
        bytes RowVersion
    }
    Booking {
        int Id PK
        int EventId FK
        string UserId FK
        int Status
        int WaitlistPosition
        string BookingReference UK
        bool Attended
        datetime BookedAtUtc
        datetime PromotedAtUtc
        datetime CancelledAtUtc
    }
    Notification {
        int Id PK
        string UserId FK
        int EventId FK
        int Type
        string Subject
        string Message
        bool IsRead
        datetime SentAtUtc
    }
    RefreshToken {
        int Id PK
        string UserId FK
        string Token UK
        datetime ExpiresAtUtc
        datetime RevokedAtUtc
    }
```

---

## Local Setup & Run Instructions

### Prerequisites
- [.NET 11 SDK](https://dotnet.microsoft.com/)
- SQL Server Express (`.\SQLEXPRESS` running)
- Node.js 20+ / npm

### 1. Configure Local Secrets (Never Commit Secrets)
`src/EventManagement.API/appsettings.Development.json` is gitignored. Create it locally (or use `dotnet user-secrets`):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=AayojanDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true;"
  },
  "JwtSettings": {
    "Secret": "Replace-With-Your-Own-32-Plus-Char-Local-Dev-Secret-Key!",
    "Issuer": "Aayojan.API",
    "Audience": "Aayojan.Client",
    "AccessTokenExpirationMinutes": 60,
    "RefreshTokenExpirationDays": 7
  },
  "Cors": {
    "AllowedOrigins": ["http://localhost:5173"]
  }
}
```

### 2. Run Backend API & Tests
```powershell
# Restore, build & run unit tests
dotnet build Aayojan.sln
dotnet test Aayojan.sln

# Start API (applies EF Core migrations & seeds roles, categories, demo users, sample events)
dotnet run --project src/EventManagement.API --launch-profile http
```
- **API Base:** `http://localhost:5242`
- **Swagger UI:** `http://localhost:5242/swagger`
- **Health Check:** `http://localhost:5242/health`

### 3. Run Frontend SPA
```powershell
cd frontend
npm install
npm run dev
```
- **Frontend URL:** `http://localhost:5173` (proxied to `http://localhost:5242/api`)

---

## Seeded Demo Credentials

| Role | Email | Password |
| :--- | :--- | :--- |
| **Super Admin** | `admin@xyzevents.com` | `Admin@123!` |
| **Event Organiser** | `organiser@xyzevents.com` | `Organiser@123!` |
| **Participant** | `participant@xyzevents.com` | `Participant@123!` |

---

## Core API Endpoints

| Area | Method & Route | Access |
| :--- | :--- | :--- |
| **Health** | `GET /health` | AllowAnonymous |
| **Auth** | `POST /api/auth/register`, `login`, `refresh`, `forgot-password`, `reset-password` | AllowAnonymous |
| **Auth** | `GET /api/auth/me`, `PUT /api/auth/profile`, `POST /api/auth/change-password`, `logout` | Authenticated |
| **Categories** | `GET /api/categories` | All Roles |
| **Categories** | `POST /api/categories` | Admin |
| **Events** | `GET /api/events`, `GET /api/events/{id}` | All Roles |
| **Events** | `GET /api/events/my`, `POST /api/events`, `PUT /api/events/{id}`, `DELETE /api/events/{id}` | Organiser, Admin |
| **Events** | `POST /api/events/{id}/publish`, `cancel`, `complete`, `reminders`, `GET /api/events/{id}/bookings` | Organiser, Admin |
| **Bookings** | `POST /api/bookings`, `GET /api/bookings/my`, `GET /api/bookings/{id}`, `POST /api/bookings/{id}/cancel` | All Roles |
| **Bookings** | `PATCH /api/bookings/{id}/attendance` | Organiser, Admin |
| **Notifications** | `GET /api/notifications/my`, `PATCH /api/notifications/{id}/read` | All Roles |
| **Reports** | `GET /api/reports/organiser/dashboard`, `GET /api/reports/attendance` | Organiser, Admin |
| **Reports** | `GET /api/reports/admin/dashboard` | Admin |
| **Users** | `GET /api/users`, `PUT /api/users/{id}/role`, `PATCH /api/users/{id}/status` | Admin |

---

## Architecture, Deployment & Demo Docs
- [Architecture Notes](docs/architecture.md)
- [Azure Deployment Guide](docs/azure-deployment.md)
- [Capstone Demo Script (5–10 min)](docs/demo-script.md)
