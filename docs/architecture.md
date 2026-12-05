# Aayojan Architecture Notes

## 1. Clean Architecture Layering

Aayojan follows strict dependency inversion across four backend projects:

```mermaid
flowchart LR
    API["EventManagement.API (Controllers, Middleware, Filters, AuthN/AuthZ)"] --> App["EventManagement.Application (DTOs, Validators, Services, Interfaces)"]
    API --> Infra["EventManagement.Infrastructure (EF Core, Identity, Repositories, UoW)"]
    Infra --> App
    Infra --> Domain["EventManagement.Domain (Entities, Enums, Role Constants)"]
    App --> Domain
```

- **EventManagement.Domain**: Zero EF Core or ASP.NET Web dependencies. Contains `ApplicationUser`, `EventCategory`, `Event`, `Booking`, `Notification`, `RefreshToken`, `AppRoles`, and lifecycle enums (`EventStatus`, `BookingStatus`, `NotificationType`).
- **EventManagement.Application**: Contains pure business logic (`EventService`, `BookingService`, `CategoryService`), FluentValidation validators, custom exceptions (`AppException` hierarchy), `PagedResult<T>`, `ApiResponse<T>`, and repository/service contracts (`IUnitOfWork`, `INotificationService`, `IAuthService`).
- **EventManagement.Infrastructure**: Implements `AppDbContext` (`IdentityDbContext<ApplicationUser>`), Fluent API entity configurations, `Repository<T>`, `UnitOfWork` (with SQL Server retry-resilient execution strategy transactions), `JwtTokenService`, `AuthService`, `NotificationService`, `ReportService`, `UserManagementService`, and `DbInitializer`.
- **EventManagement.API**: Exposes REST endpoints, JWT Bearer authentication, strict authorization fallback policy, `ExceptionHandlingMiddleware`, `FluentValidationFilter`, Swagger with Bearer auth, and `/health`.

---

## 2. Security & Authorization Model

1. **Default-Deny Authorization**: `Program.cs` registers a global `AuthorizationPolicy` fallback requiring an authenticated user for every route unless explicitly marked `[AllowAnonymous]` (such as `/api/auth/login`, `/api/auth/register`, `/api/auth/refresh`, `/api/auth/forgot-password`, `/api/auth/reset-password`, and `/health`).
2. **Role-Based Access Control (RBAC)**: Every controller and sensitive action explicitly defines `[Authorize(Roles = ...)]` using `AppRoles.Admin`, `AppRoles.Organiser`, and `AppRoles.Participant`.
3. **Privilege Escalation Prevention**: Public registration (`POST /api/auth/register`) always assigns `Participant`. Only an authenticated `Admin` can promote users to `Organiser` or `Admin` via `PUT /api/users/{id}/role`.
4. **Resource Ownership Enforcement**: Organisers can only view/edit/publish/cancel/delete/mark attendance for events where `Event.OrganiserId == currentUser.UserId` (unless the caller has the `Admin` role).
5. **JWT + Refresh Token Rotation**: Short-lived JWT access tokens (`60` minutes default) paired with persisted, rotatable `RefreshToken` rows that are revoked on logout or password reset.

---

## 3. Booking Concurrency & Waitlist Auto-Promotion

To prevent overbooking and duplicate registrations under concurrent requests:
- `Bookings` enforces a **unique composite index** `IX_Bookings_UserId_EventId` on `(UserId, EventId)` and a unique index on `BookingReference`.
- `Event` carries a SQL Server `rowversion` concurrency token.
- `BookingService` wraps booking creation and cancellation inside `IUnitOfWork.ExecuteInTransactionAsync` (using `CreateExecutionStrategy()` so it works alongside `EnableRetryOnFailure` on SQL Server / Azure SQL).

```mermaid
sequenceDiagram
    participant P1 as "Participant 1"
    participant P2 as "Participant 2"
    participant API as "BookingService + UnitOfWork"
    participant DB as "SQL Server"
    participant Notif as "INotificationService"

    P1->>API: "Book Event (Cap=1)"
    API->>DB: "Check duplicate & ConfirmedCount (0 < 1)"
    API->>DB: "Save Confirmed Booking"
    API->>Notif: "Send BookingConfirmation (P1)"

    P2->>API: "Book Event (Cap=1)"
    API->>DB: "Check duplicate & ConfirmedCount (1 >= 1)"
    API->>DB: "Save Waitlisted (#1)"
    API->>Notif: "Send WaitlistAdded (P2)"

    P1->>API: "Cancel Confirmed Booking"
    API->>DB: "Mark P1 Cancelled & fetch next Waitlisted (P2)"
    API->>DB: "Promote P2 -> Confirmed, re-index waitlist"
    API->>Notif: "Send BookingCancelled (P1) & WaitlistPromoted (P2)"
```

---

## 4. Database Entity Relationships

- `ApplicationUser` 1 -> N `Event` (`Restrict` delete)
- `ApplicationUser` 1 -> N `Booking` (`Restrict` delete, avoids SQL Server multiple cascade paths)
- `EventCategory` 1 -> N `Event` (`Restrict` delete)
- `Event` 1 -> N `Booking` (`Cascade` delete)
- `ApplicationUser` 1 -> N `Notification` (`Cascade` delete)
- `Event` 1 -> N `Notification` (`SetNull` delete)
- `ApplicationUser` 1 -> N `RefreshToken` (`Cascade` delete)
