# Azure Deployment Guide — Aayojan Event Management System

This guide covers deploying **Aayojan** (ASP.NET Core Web API + Azure SQL + React SPA) to **Microsoft Azure** using free/low-cost tiers, GitHub Actions CI/CD, Application Insights, and `/health` monitoring.

---

## 1. Prerequisites
- Active Azure Subscription
- [Azure CLI (`az`)](https://learn.microsoft.com/cli/azure/install-azure-cli) installed and authenticated (`az login`)
- GitHub repository with `main` and `develop` branches

Set consistent shell variables (PowerShell):
```powershell
$RG = "rg-aayojan-prod"
$LOCATION = "centralindia"
$PLAN = "plan-aayojan-free"
$WEBAPP = "aayojan-events-api"          # Must be globally unique
$SQL_SERVER = "aayojan-sql-srv"         # Must be globally unique (lowercase)
$SQL_DB = "AayojanDb"
$SQL_ADMIN = "aayojanadmin"
$SQL_PASS = "<Strong-Unique-SQL-Password-123!>"
$SWA_NAME = "aayojan-events-web"
$JWT_SECRET = "<Generate-64-Char-Random-Secret-Key>"
```

---

## 2. Provision Azure Resources (Azure CLI)

### Step 1: Resource Group
```powershell
az group create --name $RG --location $LOCATION
```

### Step 2: Azure SQL Server & Azure SQL Database (Free Offer / Basic)
> **Tip:** Azure offers the **Azure SQL Database Free Offer** (`100,000` vCore seconds/month + `32 GB` storage free). In the Azure Portal, select **Azure SQL Database -> Apply free offer** or use **Basic (`5 DTU`)** via CLI.

```powershell
# Create SQL logical server
az sql server create `
  --name $SQL_SERVER `
  --resource-group $RG `
  --location $LOCATION `
  --admin-user $SQL_ADMIN `
  --admin-password $SQL_PASS

# Allow Azure App Service & internal Azure services
az sql server firewall-rule create `
  --resource-group $RG `
  --server $SQL_SERVER `
  --name "AllowAzureServices" `
  --start-ip-address 0.0.0.0 `
  --end-ip-address 0.0.0.0

# Create database (Basic tier; or choose Free Offer in Azure Portal)
az sql db create `
  --resource-group $RG `
  --server $SQL_SERVER `
  --name $SQL_DB `
  --service-objective Basic
```

### Step 3: App Service Plan (Free `F1` or Basic `B1`) & Web App
```powershell
# Free tier (F1) or Basic (B1)
az appservice plan create `
  --name $PLAN `
  --resource-group $RG `
  --location $LOCATION `
  --sku F1 `
  --is-linux

az webapp create `
  --name $WEBAPP `
  --resource-group $RG `
  --plan $PLAN `
  --runtime "DOTNETCORE:10.0"
```
> **Note on `.NET` runtime & Staging Slots:**
> 1. If your Azure region does not yet list `.NET 11` in App Service runtime dropdowns, either deploy as a **self-contained** publish (`--self-contained -r linux-x64`) or set `<TargetFramework>net10.0</TargetFramework>` / choose the latest `.NET` runtime available in Portal (**Configuration -> Stack Settings**).
> 2. **Deployment / Staging Slots** require **Standard (`S1`)** or higher App Service Plan. On **Free (`F1`)** or **Basic (`B1`)**, staging slots are unavailable; use `develop` + GitHub Actions CI validation before merging to `main` (and document `az webapp deployment slot create --slot staging` if upgraded to `S1`).

### Step 4: Application Insights
```powershell
az monitor app-insights component create `
  --app "aayojan-insights" `
  --location $LOCATION `
  --resource-group $RG `
  --application-type web

$AI_CONN = az monitor app-insights component show `
  --app "aayojan-insights" `
  --resource-group $RG `
  --query connectionString -o tsv
```

### Step 5: Frontend (Azure Static Web Apps — Free Tier)
```powershell
az staticwebapp create `
  --name $SWA_NAME `
  --resource-group $RG `
  --location "eastasia" `
  --sku Free
```
Retrieve the Static Web App URL and deployment token:
```powershell
$SWA_HOST = az staticwebapp show --name $SWA_NAME --resource-group $RG --query defaultHostname -o tsv
$SWA_TOKEN = az staticwebapp secrets list --name $SWA_NAME --resource-group $RG --query properties.apiKey -o tsv
$FRONTEND_URL = "https://$SWA_HOST"
```
*(Alternative: If you prefer hosting the frontend inside the same App Service, copy `frontend/dist/*` into `src/EventManagement.API/wwwroot` and add `app.UseDefaultFiles(); app.UseStaticFiles();` + SPA fallback.)*

---

## 3. Production App Settings & Connection Strings

Configure all secrets in **Azure Portal -> Web App -> Settings -> Environment variables** (never in `appsettings.json` or Git):

```powershell
$SQL_CONN = "Server=tcp:$SQL_SERVER.database.windows.net,1433;Initial Catalog=$SQL_DB;Persist Security Info=False;User ID=$SQL_ADMIN;Password=$SQL_PASS;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"

# Connection String
az webapp config connection-string set `
  --name $WEBAPP `
  --resource-group $RG `
  --connection-string-type SQLAzure `
  --settings DefaultConnection="$SQL_CONN"

# App Settings
az webapp config appsettings set `
  --name $WEBAPP `
  --resource-group $RG `
  --settings `
    ASPNETCORE_ENVIRONMENT="Production" `
    JwtSettings__Secret="$JWT_SECRET" `
    JwtSettings__Issuer="Aayojan.API" `
    JwtSettings__Audience="Aayojan.Client" `
    JwtSettings__AccessTokenExpirationMinutes="60" `
    JwtSettings__RefreshTokenExpirationDays="7" `
    Cors__AllowedOrigins__0="$FRONTEND_URL" `
    APPLICATIONINSIGHTS_CONNECTION_STRING="$AI_CONN" `
    EnableSwagger="true" `
    SeedUsers__AdminPassword="<Strong-Initial-Admin-Password>"
```

> **Portal Health Check Setup:**
> In **Azure Portal -> Web App -> Monitoring -> Health check**:
> 1. Click **Enable**
> 2. Set **Path** to `/health`
> 3. Save — Azure App Service pings `/health` automatically (which verifies both the API process and `AppDbContext` connectivity to Azure SQL).

---

## 4. Database Migration Strategy

1. **Automatic Startup Migration (Configured):** `Program.cs` calls `DbInitializer.SeedAsync(app.Services)`, which runs `await context.Database.MigrateAsync()` with EF Core's `SqlServerRetryingExecutionStrategy` (`EnableRetryOnFailure`) and idempotently seeds roles (`Admin`, `Organiser`, `Participant`), default categories, demo users, and sample events.
2. **Idempotent SQL Script Alternative (Zero-Downtime / DBA Review):**
   ```powershell
   dotnet ef migrations script --idempotent `
     --project src/EventManagement.Infrastructure `
     --startup-project src/EventManagement.API `
     --output docs/migration.sql
   ```

---

## 5. GitHub Secrets & Variables Required for `deploy.yml`

In **GitHub Repo -> Settings -> Secrets and variables -> Actions**:

### Repository Secrets
| Secret Name | How to Obtain |
| :--- | :--- |
| `AZURE_WEBAPP_PUBLISH_PROFILE` | Azure Portal -> Web App -> **Overview -> Download publish profile** (paste entire XML) |
| `AZURE_STATIC_WEB_APPS_API_TOKEN` | Output of `$SWA_TOKEN` above (or Azure Portal -> Static Web App -> **Manage deployment token**) |

### Repository Variables
| Variable Name | Example Value |
| :--- | :--- |
| `AZURE_WEBAPP_NAME` | `aayojan-events-api` |
| `VITE_API_BASE_URL` | `https://aayojan-events-api.azurewebsites.net/api` |

> **OIDC Alternative (Recommended for Enterprise):** Instead of `AZURE_WEBAPP_PUBLISH_PROFILE`, create a Microsoft Entra App Registration with Federated Credentials for your GitHub repo (`main` branch), add `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` secrets, and use `azure/login@v2` before `azure/webapps-deploy@v3`.

---

## 6. Monitoring & Application Insights Verification

- **Live Health Endpoint:** `https://<your-webapp>.azurewebsites.net/health` -> returns `{ "status": "Healthy", "checks": [{ "name": "database", "status": "Healthy" }] }`.
- **Log Stream:** Azure Portal -> Web App -> **Monitoring -> Log stream** (emits structured JSON logs in Production).
- **Sample Application Insights KQL Query:**
  ```kusto
  requests
  | where timestamp > ago(1h)
  | summarize count(), avg(duration) by name, resultCode
  | order by count_ desc
  ```

---

## 7. Capstone Screenshot Checklist (`docs/screenshots/`)

Save clear screenshots in `docs/screenshots/` for final evaluation:
- [ ] `01-swagger-api.png` — Swagger UI showing JWT Authorize button & endpoints
- [ ] `02-health-endpoint.png` — `/health` returning `Healthy` on Azure
- [ ] `03-participant-events.png` — Participant browsing events & capacity progress bar
- [ ] `04-waitlist-promotion.png` — Booking history showing `Confirmed` / `Waitlisted` / promoted state
- [ ] `05-organiser-dashboard.png` — Organiser dashboard, event creation, and participant roster/attendance
- [ ] `06-admin-dashboard.png` — Super Admin dashboard & Users/Roles management
- [ ] `07-github-actions-ci.png` — Passing `ci.yml` (tests + coverage) & `deploy.yml` runs
- [ ] `08-azure-resources.png` — Azure Resource Group showing App Service, Azure SQL, Static Web App & App Insights
