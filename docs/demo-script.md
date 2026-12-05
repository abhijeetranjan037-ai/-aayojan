# Aayojan — 5–10 Minute Capstone Demo Script

**Target Duration:** ~7–8 minutes  
**Presenter:** XYZ Events Pvt Ltd — Aayojan Event Management System

---

## 1. Problem & Architecture Overview (1 min)
- **Hook:** "XYZ Events previously managed conferences, trainings, workshops, webinars, hackathons, and cultural events across scattered Excel sheets, emails, and Teams chats—causing duplicate bookings, seat over-allocation, no role security, and manual attendance tracking."
- **Solution:** Show `README.md` Mermaid ER diagram & `docs/architecture.md`:
  - Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`)
  - Repository + Unit of Work, FluentValidation, Global Exception Middleware
  - ASP.NET Identity + JWT with refresh token rotation and strict default-deny authorization (`FallbackPolicy`)
  - React + TypeScript SPA with Axios JWT interceptor and role-based route guards

---

## 2. Participant Registration & Login Flow (1 min)
1. Open the deployed Frontend URL (or `http://localhost:5173`).
2. Click **Create Participant account** -> register a new user (e.g., `ananya@xyzevents.com`).
3. Highlight that public registration strictly assigns `Participant` (preventing privilege escalation) and immediately issues JWT + refresh token.
4. Show **Browse Events** with search, category filter (`Conference`, `Workshop`, `Hackathon`, etc.), and virtual/in-person filter.

---

## 3. Booking, Duplicate Check, Waitlist & Auto-Promotion (2 min)
1. **Capacity-1 Demo Setup (pre-created or created by Organiser):**
   - Participant 1 (`participant@xyzevents.com`) clicks **Book Seat** -> badge turns **`Confirmed`**.
   - Attempt to re-book or hit API via Swagger -> show **`409 Conflict`** duplicate booking protection + DB unique index `IX_Bookings_UserId_EventId`.
2. **Waitlist Trigger:**
   - Switch to newly registered Participant 2 (`ananya@xyzevents.com`) -> button says **Join Waitlist** -> click it -> status becomes **`Waitlisted #1`**.
   - Check **Notifications** page -> show `WaitlistAdded` notification.
3. **Auto-Promotion on Cancellation:**
   - Participant 1 opens **My Bookings** -> clicks **Cancel**.
   - Switch to Participant 2 -> refresh **My Bookings** & **Notifications** -> Participant 2 is **automatically promoted to `Confirmed`** with `WaitlistPromoted` notification!

---

## 4. Event Organiser Flow (1.5 min)
1. Sign out and log in as **Organiser** (`organiser@xyzevents.com`).
2. Show **Organiser Dashboard** (KPIs: total events, capacity, confirmed, waitlisted, attended).
3. Open **Manage Events** -> create a new Draft event -> click **Publish** -> click **Remind** (logs `[EMAIL STUB]` reminder dispatch).
4. Open event **Roster** -> mark Participant 2 as **Present**.
5. Open **Attendance Reports** -> show updated occupancy % and attendance %.

---

## 5. Super Admin Flow & Security (1 min)
1. Log in as **Super Admin** (`admin@xyzevents.com`).
2. Show **Admin Dashboard** (org-wide users, events by status, category distribution, top events, overall attendance rate).
3. Open **Users & Roles** -> demonstrate promoting a Participant to Organiser, toggling active status, and adding a new Event Category.

---

## 6. CI/CD, Tests & Live Azure Deployment (1.5 min)
1. Show GitHub repo branches (`main`, `develop`, `feature/*`), Conventional Commits, and `.github/workflows/ci.yml` + `deploy.yml`.
2. Show passing **23 xUnit unit tests** (`dotnet test`) + Code Coverage artifact.
3. Open Azure Portal / live Azure URLs:
   - `https://<your-api>.azurewebsites.net/health` -> `Healthy` (`database: Healthy`)
   - `https://<your-api>.azurewebsites.net/swagger` -> Swagger with Bearer JWT
   - Azure App Settings (no secrets in Git) & Application Insights telemetry stream.
