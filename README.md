# Auth0rize - Identity Provider / SSO API

## Overview

Auth0rize is a centralized Single Sign-On (SSO) and identity provider system built with .NET 10, with an Angular 22 administrative dashboard. It provides authentication, authorization, user management, per-application access control, and OAuth 2.0 / OpenID Connect capabilities. The API is designed to be deployed independently and integrated with any frontend application (Angular, React, Ionic, etc.).

The **Auth0rize Dashboard** (`client_id = auth0rize-dashboard`) is the administration panel. Only users of type `ADMIN` or `SUPERADMIN` may authenticate there. Standard users (`USER`) sign in through the SSO of the business applications assigned to them.

## Architecture

The solution follows Clean Architecture with clear separation of concerns:

```
backend/
  Auth0rize.sln
  auth0rize.api/                 # Presentation layer (ASP.NET Core Web API)
    Controllers/                 # API endpoints
    Middleware/                  # Request pipeline components
    Filters/                     # Action/result filters
    Configuration/               # Service registration, JWT, CORS, Swagger
    appsettings.json             # Base configuration
    appsettings.Development.json # Local development overrides
  auth0rize.Application/         # Business logic layer
    Commands/                    # Write operations (CQRS)
    Queries/                     # Read operations (CQRS)
    DTOs/                        # Request/Response models
    Validators/                  # FluentValidation validators
    Services/                    # Application service implementations
    Interfaces/                  # Service contracts
    Security/                    # Permission catalog and authorization helpers
    Mapping/                     # Object mapping profiles
  auth0rize.Domain/              # Domain layer
    Entities/                    # Domain entities
    Enums/                       # Enumeration types
    ValueObjects/                # Value objects (PaginationParams, etc.)
    Exceptions/                  # Domain exceptions
    Rules/                       # Business rules
  auth0rize.Infrastructure/      # Infrastructure layer
    Data/                        # Dapper repositories, SQL queries
    Auth/                        # JWT token generation, authentication
    MFA/                         # TOTP multi-factor authentication
    Cryptography/                # AES-256 encryption, BCrypt
    Email/                       # Email sending (MailKit)
    OIDC/                        # OpenID Connect implementation
    Audit/                       # Audit event logging
    Security/                    # Security utilities
    Storage/                     # File/asset storage providers
    AI/                          # AI provider integration
  auth0rize.Tests/               # Unit tests
  sql/                           # Stored procedures and migrations
  db.sql                         # Full schema and seed data
  docker-compose.yml             # PostgreSQL + API containers

frontend/                        # Angular 22 admin dashboard (Auth0rize Dashboard)
  src/app/
    core/                        # Guards, interceptors, services, models
    features/                    # Auth, dashboard, users, applications, activity...
    shared/                      # Reusable UI components
```

## Tech Stack

| Category | Technology |
|----------|------------|
| Runtime | .NET 10 |
| Framework | ASP.NET Core Web API |
| Language | C# |
| Frontend | Angular 22 + Tailwind CSS |
| Database | PostgreSQL 14+ (Docker image: 16) |
| ORM | Dapper (NO Entity Framework) |
| DB Driver | Npgsql |
| Authentication | JWT (HMAC-SHA256) |
| Authorization | OAuth 2.0 / OpenID Connect |
| PKCE | S256 / plain |
| MFA | TOTP (OtpNet) |
| Password Hashing | BCrypt (BCrypt.Net-Next) |
| Secrets Encryption | AES-256 |
| Validation | FluentValidation |
| Logging | Serilog (Console + File) |
| API Docs | Swagger / OpenAPI (Swashbuckle) |
| Email | MailKit |
| Rate Limiting | AspNetCoreRateLimit |
| Health Checks | AspNetCore.HealthChecks.Npgsql |
| QR Codes | QRCoder |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [PostgreSQL 14+](https://www.postgresql.org/download/) (the Docker setup uses PostgreSQL 16)
- [Node.js 20+](https://nodejs.org/) and npm (for the Angular dashboard)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (optional, recommended for local development)
- SMTP server for email delivery (e.g., Gmail, SendGrid, Mailgun)

## Database Setup

### Option A - Docker (recommended)

The `backend/docker-compose.yml` file starts PostgreSQL 16, the API and the Angular dashboard. The database is initialized automatically with `backend/db.sql` and `backend/sql/stored_procedures.sql` the first time the volume is created.

```bash
docker compose -f backend/docker-compose.yml up -d --build
```

- PostgreSQL: `localhost:5433`, database `auth0rize_sso`, user `auth0rize`
- API: `http://localhost:5000`
- Dashboard: `http://localhost:4200` (the Angular build served by nginx, using the local API)
- Portal de usuarios: `http://localhost:8080` (el proyecto `portal/`, la pantalla de login que consumen las aplicaciones, con nginx delante de la API)

The `portal` project is the login screen that the integrated applications consume. It reads the application configuration from the URL (`client_id`, `redirect_uri`, `scope`, `state`, `code_challenge` and the optional `domain`), calls the public `GET /api/v1/public/sso/config` endpoint to load the **default design of each view** (`LOGIN`, `FORGOT_PASSWORD`, `RESET_PASSWORD`, `MFA`, `ACCOUNT_CONFIRMATION`) configured in the dashboard for that domain and renders it. Its forms keep the field names required by the templates (`username`, `password`, `email`, `confirmPassword`, `code`), so a custom design only changes the markup. When the user authenticates, the portal requests the authorization code and returns to `redirect_uri` with `code` and `state`. If a domain has no template, the portal renders its own integrated design.

The API redirects `/oauth/authorize` to `Sso:PortalBaseUrl` (falling back to `Frontend:BaseUrl`); in this stack it is `http://localhost:8080`. The application must register `redirect_uri` (and its PKCE challenge) exactly as it built the authorize request.

The schema scripts run only when the `auth0rize-pgdata` volume is created for the first time. To recreate the database from scratch (destructive), run `docker compose -f backend/docker-compose.yml down -v` and start the stack again.

### Option B - Manual PostgreSQL

The commands below assume the Docker defaults (port `5433`, user `auth0rize`). If you use a local PostgreSQL on the default port `5432`, create the `auth0rize` role or adjust the credentials, and update `ConnectionStrings__Default` accordingly.

1. Create the PostgreSQL database:

```sql
CREATE DATABASE auth0rize_sso;
```

2. Run the schema and seed script (from the `backend/` directory):

```bash
psql -U auth0rize -p 5433 -d auth0rize_sso -f db.sql
```

3. Run stored procedures:

```bash
psql -U auth0rize -p 5433 -d auth0rize_sso -f sql/stored_procedures.sql
```

4. For existing databases, apply the incremental migrations in order:

```bash
psql -U auth0rize -p 5433 -d auth0rize_sso -f sql/migrations/001_user_application_scope.sql
```

## Configuration

All configuration lives in `backend/auth0rize.api/appsettings.json` (with local overrides in `appsettings.Development.json`):

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5433;Database=auth0rize_sso;Username=auth0rize;Password=Auth0rize_2026!"
  },
  "Jwt": {
    "Issuer": "Auth0rize",
    "Audience": "Auth0rize.Api",
    "SigningKey": "YOUR_SECRET_KEY_HERE_MINIMUM_32_CHARACTERS_LONG!!",
    "ExpirationMinutes": 60,
    "RefreshExpirationDays": 30
  },
  "Encryption": {
    "Key": "YOUR_ENCRYPTION_KEY_HERE_32_CHARS!"
  },
  "Frontend": {
    "BaseUrl": "http://localhost:4200"
  },
  "Email": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "Username": "",
    "Password": "",
    "FromAddress": "noreply@auth0rize.com"
  },
  "Serilog": { ... },
  "RateLimiting": {
    "PermitLimit": 100,
    "WindowSeconds": 60,
    "QueueLimit": 10
  },
  "Cors": {
    "AllowedOrigins": [
      "http://localhost:3000",
      "http://localhost:4200",
      "http://localhost:5173"
    ]
  }
}
```

### Environment Variables

All secrets must be provided via environment variables (never commit secrets):

| Variable | Description |
|----------|-------------|
| `ConnectionStrings__Default` | PostgreSQL connection string |
| `Jwt__SigningKey` | HMAC-SHA256 signing key (min 32 chars) |
| `Jwt__Issuer` | JWT issuer |
| `Jwt__Audience` | JWT audience |
| `Encryption__Key` | AES-256 encryption key (32 chars) |
| `Frontend__BaseUrl` | Dashboard base URL used in emails/redirects |
| `Email__Host` | SMTP host |
| `Email__Port` | SMTP port |
| `Email__Username` | SMTP username |
| `Email__Password` | SMTP password |
| `Email__FromAddress` | Sender email address |

## Running

### With Docker (API + database + dashboard)

```bash
docker compose -f backend/docker-compose.yml up -d --build
```

### Locally with the .NET SDK

```bash
dotnet restore backend/Auth0rize.sln
dotnet build backend/Auth0rize.sln
dotnet run --project backend/auth0rize.api
```

The API will start at `http://localhost:5000` (or `https://localhost:5001` if HTTPS is configured).

Swagger UI is available at `http://localhost:5000/swagger`.

## Frontend (Auth0rize Dashboard)

The administrative dashboard is an Angular 22 application located in `frontend/`.

```bash
cd frontend
# With Node 22 LTS, `corepack enable` provides the pnpm version declared in
# package.json; skip it if pnpm is already on your PATH.
pnpm install
pnpm start -- --host 0.0.0.0 --port 4200
```

The dashboard is installed with **pnpm** only (`pnpm-lock.yaml`). `npm install` is rejected by the `preinstall` check in `frontend/scripts/check-package-manager.mjs`, because the dependency versions (including the `tar` override declared in `pnpm-workspace.yaml`) are only guaranteed by the pnpm lockfile.

The dashboard is available at `http://localhost:4200`. It expects the API at `http://localhost:5000` (see `frontend/proxy.conf.json` and `frontend/src/app/environments/environment.ts`).

Only `ADMIN` and `SUPERADMIN` users can sign in to the dashboard. `USER` accounts authenticate through the SSO of their assigned business applications.

## Actualizaciones desde GitHub

La API consulta el repositorio configurado y avisa en el panel de administración cuando hay commits nuevos en la rama desplegada, sin importar dónde se haya instalado (Docker, Render o una instalación manual).

Flujo:

1. Al subir un cambio a GitHub, la API lo detecta en la siguiente comprobación (cada `Updates:PollIntervalMinutes`, 15 minutos por defecto) o al pulsar **Comprobar** en el panel.
2. El panel muestra el aviso **Nueva versión disponible** con el commit corto, la rama, los commits y los archivos que cambian.
3. **Descargar actualización** guarda el paquete completo de esa versión (el `.tar.gz` de GitHub) en `updates/releases/<commit>/` y lo deja listo. La descarga la hace el servidor, así que funciona igual en cualquier instalación.
4. **Iniciar actualización** aplica la versión descargada según `Updates:Deployment:Mode`.

### Modos de aplicación

| Modo | Qué hace | Cuándo usarlo |
|------|----------|---------------|
| `Manual` | Muestra los comandos a ejecutar en el servidor, con un botón para copiarlos. | Valor por defecto, para instalaciones donde la API no puede reconstruirse a sí misma. |
| `DeployHook` | Hace `POST` al Deploy Hook del alojamiento, que reconstruye y despliega el servicio. | Render o cualquier host con Deploy Hook. |
| `Command` | Ejecuta `Updates:Deployment:Command` en `Updates:Deployment:WorkingDirectory`. | Servidores donde la API tiene acceso al repositorio y a Docker. |

Ejemplo en Render:

1. Render → `auth0rize-api` → **Settings → Deploy Hook** y copia la URL.
2. Añade `Updates__Deployment__DeployHookUrl` con esa URL y cambia `Updates__Deployment__Mode` a `DeployHook`.
3. El botón **Iniciar actualización** lanza el despliegue y Render reconstruye la imagen desde la rama.

Ejemplo en un servidor con Docker (la API aplica la actualización): el contenedor necesita el repositorio y el socket de Docker montados, y `git` y la CLI de Docker instalados.

```yaml
environment:
  Updates__Deployment__Mode: Command
  Updates__Deployment__WorkingDirectory: /srv/auth0rize
  Updates__Deployment__Command: "git -C /srv/auth0rize fetch origin main && git -C /srv/auth0rize merge --ff-only origin/main && docker compose -f /srv/auth0rize/backend/docker-compose.yml up -d --build"
```

### Variables

| Variable | Descripción |
|----------|-------------|
| `Updates__Enabled` | Activa el aviso de nuevas versiones. |
| `Updates__Repository` | Repositorio en formato `propietario/repositorio`. |
| `Updates__Branch` | Rama vigilada. Vacío = `RENDER_GIT_BRANCH` o `main`. |
| `Updates__CurrentVersion` | Commit instalado, si no se puede detectar solo. |
| `Updates__PollIntervalMinutes` | Minutos entre comprobaciones (mínimo 5). |
| `Updates__GitHubToken` | Token para repositorios privados o para ampliar el límite de GitHub. |
| `Updates__StoragePath` | Carpeta de estado y descargas (`updates`). |
| `Updates__Deployment__Mode` | `Manual`, `Command` o `DeployHook`. |
| `Updates__Deployment__Command` | Comando que aplica la actualización. |
| `Updates__Deployment__WorkingDirectory` | Carpeta donde se ejecuta el comando. |
| `Updates__Deployment__DeployHookUrl` | Deploy Hook del servicio de alojamiento. |
| `Updates__Deployment__TimeoutSeconds` | Tiempo máximo del comando (900). |

La versión instalada se detecta, por orden: `Updates__CurrentVersion`, `RENDER_GIT_COMMIT` (Render), el estado guardado en `updates/state.json` y, en el primer arranque sin ninguno de los anteriores, la última versión publicada (así solo se avisa de los cambios posteriores).

Endpoints: `GET /api/v1/update/status`, `POST /api/v1/update/check`, `POST /api/v1/update/download`, `POST /api/v1/update/apply` y `POST /api/v1/update/cancel`. El aviso lo ve cualquier usuario del panel; descargar y aplicar requiere ser propietario del sistema (superadministrador) y está deshabilitado en modo demo.

## Deploying to Render

The repository includes a [`render.yaml`](render.yaml) Blueprint that creates three resources in the same region:

| Resource | Type | Purpose |
|----------|------|---------|
| `auth0rize-db` | Render Postgres 16 | Database `auth0rize_sso` |
| `auth0rize-api` | Docker web service | ASP.NET Core API at `https://auth0rize-api.onrender.com` |
| `auth0rize-dashboard` | Static site | Angular dashboard at `https://auth0rize-dashboard.onrender.com` |
| `auth0rize-app` | Static site | Portal de login SSO (Angular) at `https://auth0rize-app.onrender.com` |

### 1. Push the repository

The Blueprint is read from the repository root, so commit and push `render.yaml` to the branch you deploy (normally `main`):

```bash
git add .gitattributes render.yaml backend frontend README.md
git commit -m "Add Render deployment configuration"
git push origin main
```

### 2. Create the Blueprint

1. In the [Render Dashboard](https://dashboard.render.com/), click **New > Blueprint**.
2. Connect the GitHub repository `leonardoburgosd/auth0rize.api` and select the `main` branch.
3. Render reads `render.yaml` and shows the database, API, and static site it will create. Review the plan/region and click **Apply**.
4. Wait for the first deploy to finish.

The API image includes `psql`, the SQL scripts, and the startup scripts. On every container start the entrypoint waits for Postgres, applies `db.sql` (only if the schema is missing), `sql/stored_procedures.sql`, and every migration in `sql/migrations/`. With `Demo__ResetOnStart=true` it first drops the schemas, so each start or deploy begins with a clean database.

You can follow this in the API service's **Logs**. The scripts are safe to re-run, so if a migration fails you can open the API service's **Shell** tab and run `/bin/sh /app/scripts/init-db.sh` again instead of recreating the database.

### 3. Review environment variables and URLs

Open each service in Render and verify its generated URL. If Render had to change a service name because the subdomain was already taken, update these values:

- `frontend/src/app/environments/environment.production.ts` → `apiUrl`
- `render.yaml` → `Frontend__BaseUrl` and `Cors__AllowedOrigins__0`
- `render.yaml` → `Sso__PortalBaseUrl` and `Cors__AllowedOrigins__1` (portal)
- `portal/src/environments/environment.render.ts` → `apiBaseUrl` y `redirectUri`
- Sync the Blueprint again after editing `render.yaml`.

`Jwt__SigningKey` and `Encryption__Key` are generated by Render and preserved across deploys. Do not rotate them casually:

- Changing `Jwt__SigningKey` invalidates all sessions and tokens.
- Changing `Encryption__Key` makes previously encrypted data (for example SMTP credentials) unreadable.

To enable email delivery, add these variables to the API service (Render Dashboard → **Environment**):

| Variable | Example |
|----------|---------|
| `Email__Host` | `smtp.gmail.com` |
| `Email__Port` | `587` |
| `Email__Username` | `your-account@gmail.com` |
| `Email__Password` | app-specific password |
| `Email__FromAddress` | `noreply@your-domain.com` |

Without SMTP, the system still works, but email confirmation and password-reset emails are not delivered.

### 4. Verify the API

```bash
curl https://auth0rize-api.onrender.com/health
curl https://auth0rize-api.onrender.com/api/v1/setup/status
```

Swagger is available at `https://auth0rize-api.onrender.com/swagger`.

Wait until the API logs show `Database initialization finished.` (and `Demo mode enabled` when the demo is active) before using the system. If the schema was not created automatically, use the manual commands below.

If the schema was not created automatically, open the database's **Connect** tab in Render, copy the **External Database URL**, and run from the repository root:

```bash
psql "postgresql://USER:PASSWORD@HOST:PORT/DATABASE?sslmode=require" -v ON_ERROR_STOP=1 -f backend/db.sql
psql "postgresql://USER:PASSWORD@HOST:PORT/DATABASE?sslmode=require" -v ON_ERROR_STOP=1 -f backend/sql/stored_procedures.sql
psql "postgresql://USER:PASSWORD@HOST:PORT/DATABASE?sslmode=require" -v ON_ERROR_STOP=1 -f backend/sql/migrations/001_user_application_scope.sql
```

### 5. Inicia sesión con las cuentas demo

El Blueprint activa `Demo__Enabled=true`, así que **no** hace falta ejecutar el asistente de configuración inicial. En cada arranque la API crea (o restaura) estas cuentas:

| Usuario | Contraseña | Tipo | Acceso |
|---------|------------|------|--------|
| `admin` | `Admin123!` | `SUPERADMIN` | Todo el panel y todas las aplicaciones |
| `admin.portal` | `Admin123!` | `ADMIN` | Panel + administración de `Portal Clientes` |
| `user.portal` | `User123!` | `USER` | Solo SSO de `Portal Clientes` (no entra al panel) |

Abre `https://auth0rize-dashboard.onrender.com` e inicia sesión con `admin` / `Admin123!`.

Como `Demo__ResetOnStart=true`, cada reinicio o despliegue borra los datos creados durante la demo y vuelve a dejar estas cuentas. Si quieres conservar datos entre reinicios, pon `Demo__ResetOnStart=false` en el servicio de la API.

Para un despliegue real, desactiva el modo demo (`Demo__Enabled=false`, sin `Demo__ResetOnStart`) y crea el primer superadministrador:

```bash
curl -X POST https://auth0rize-api.onrender.com/api/v1/setup/initialize \
  -H "Content-Type: application/json" \
  -d '{
    "ownerEmail": "admin@your-domain.com",
    "ownerUserName": "admin",
    "ownerPassword": "ChangeMe123!",
    "ownerConfirmPassword": "ChangeMe123!",
    "ownerFirstName": "System",
    "ownerLastName": "Owner",
    "requireOwnerMfa": true,
    "requireEmailConfirmation": false
  }'
```

Set `requireEmailConfirmation` to `true` only after SMTP is configured. If MFA is required, the response includes the MFA setup information; confirm it with `/api/v1/setup/confirm-mfa` before signing in.

### 6. Update OAuth applications

For every integrated application, update its **redirect URIs** in the dashboard to the production frontend URL instead of `localhost`, for example:

```text
https://auth0rize-dashboard.onrender.com/auth/callback
https://your-app.example.com/auth/callback
```

Also update `Frontend__BaseUrl` if the dashboard uses a custom domain, so password-reset and confirmation links point to the right place.

### Render notes

- **Modo demo:** `Demo__Enabled=true` recrea las cuentas demo en cada arranque y `Demo__ResetOnStart=true` vacía la base de datos antes de inicializarla. No uses esta combinación en producción: desactiva ambas variables.
- **Free plan:** web services spin down after inactivity, so the first request can take several seconds. Free Postgres has storage and retention limits; use a paid plan for production.
- **Secrets:** never commit `Jwt__SigningKey`, `Encryption__Key`, SMTP credentials, or the database URL. Use Render environment variables or secret files.
- **Migrations:** apply new files from `backend/sql/migrations/` after each deploy that includes schema changes. The `initialDeployHook` only covers the initial database.
- **Custom domains:** add the domain in Render, then update `Frontend__BaseUrl`, `Cors__AllowedOrigins__0`, and the OAuth redirect URIs.

## API Endpoints

### Setup

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/setup/status` | Check if system is initialized |
| POST | `/api/v1/setup/initialize` | Initialize the system (first admin) |
| POST | `/api/v1/setup/verify-link` | Verify the setup link |
| POST | `/api/v1/setup/confirm-mfa` | Confirm MFA during setup |

### Authentication

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/v1/auth/identify` | Identify user (step 1 of the two-step login) |
| POST | `/api/v1/auth/login` | User login |
| POST | `/api/v1/auth/login/mfa` | Complete login with TOTP code |
| POST | `/api/v1/auth/register` | User registration |
| POST | `/api/v1/auth/confirm-email` | Confirm email address |
| POST | `/api/v1/auth/resend-confirmation` | Resend confirmation email |
| POST | `/api/v1/auth/forgot-password` | Request password reset |
| POST | `/api/v1/auth/reset-password` | Reset password with token |
| POST | `/api/v1/auth/change-password` | Change password (authenticated) |
| POST | `/api/v1/auth/refresh-token` | Refresh access token |
| POST | `/api/v1/auth/revoke-token` | Revoke a token |
| POST | `/api/v1/auth/introspect` | Introspect a token |
| GET | `/api/v1/auth/sessions` | List the authenticated user's sessions |
| DELETE | `/api/v1/auth/sessions/{sessionId}` | Revoke one of the authenticated user's sessions |

### Sessions

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/session` | List active sessions |
| DELETE | `/api/v1/session/{sessionId}` | Revoke a session |

### MFA (Multi-Factor Authentication)

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/v1/mfa/setup` | Initialize MFA setup |
| POST | `/api/v1/mfa/confirm` | Confirm MFA setup with TOTP code |
| POST | `/api/v1/mfa/disable` | Disable MFA |
| POST | `/api/v1/mfa/verify` | Verify TOTP code |
| GET | `/api/v1/mfa/status/{userId}` | Get MFA status for a user |

### Users

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/user` | List users (paginated) |
| GET | `/api/v1/user/{id}` | Get user by ID |
| GET | `/api/v1/user/{id}/applications` | Get user application assignments |
| POST | `/api/v1/user` | Create user |
| PUT | `/api/v1/user/{id}` | Update user |
| PATCH | `/api/v1/user/{id}/enable` | Enable user |
| PATCH | `/api/v1/user/{id}/disable` | Disable user |
| DELETE | `/api/v1/user/{id}` | Delete user |
| POST | `/api/v1/user/roles` | Assign role to user |
| DELETE | `/api/v1/user/{id}/roles/{roleId}` | Remove role from user |
| POST | `/api/v1/user/domains` | Assign domain to user |
| DELETE | `/api/v1/user/{id}/domains/{domainId}` | Remove domain from user |
| POST | `/api/v1/user/companies` | Assign company to user |
| DELETE | `/api/v1/user/{id}/companies/{companyId}` | Remove company from user |
| POST | `/api/v1/user/applications` | Assign application to user |
| DELETE | `/api/v1/user/{id}/applications/{applicationId}` | Remove application from user |

### Domains

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/domain` | List domains (paginated) |
| GET | `/api/v1/domain/{id}` | Get domain by ID |
| POST | `/api/v1/domain` | Create domain |
| PUT | `/api/v1/domain/{id}` | Update domain |
| DELETE | `/api/v1/domain/{id}` | Delete domain |
| GET | `/api/v1/domain/{id}/users` | List users in domain |
| POST | `/api/v1/domain/{id}/users/{userId}` | Assign user to domain |
| DELETE | `/api/v1/domain/{id}/users/{userId}` | Remove user from domain |

### Companies

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/company?domainId={id}` | List companies by domain |
| GET | `/api/v1/company/{id}` | Get company by ID |
| POST | `/api/v1/company` | Create company |
| PUT | `/api/v1/company/{id}` | Update company |
| DELETE | `/api/v1/company/{id}` | Delete company |
| GET | `/api/v1/company/{id}/users` | List users in company |
| POST | `/api/v1/company/{id}/users` | Assign user to company |
| PUT | `/api/v1/company/{id}/users/{userId}` | Update company user |
| DELETE | `/api/v1/company/{id}/users/{userId}` | Remove user from company |

### Applications

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/application` | List applications (paginated) |
| GET | `/api/v1/application/{id}` | Get application by ID |
| POST | `/api/v1/application` | Create application |
| PUT | `/api/v1/application/{id}` | Update application |
| DELETE | `/api/v1/application/{id}` | Delete application |
| GET | `/api/v1/application/{id}/redirect-uris` | List redirect URIs |
| POST | `/api/v1/application/{id}/redirect-uris` | Add redirect URI |
| DELETE | `/api/v1/application/{id}/redirect-uris/{uriId}` | Remove redirect URI |
| GET | `/api/v1/application/{id}/scopes` | List scopes |
| POST | `/api/v1/application/{id}/scopes` | Add scope |
| DELETE | `/api/v1/application/{id}/scopes/{scopeId}` | Remove scope |
| GET | `/api/v1/application/{id}/domains` | List domains |
| POST | `/api/v1/application/{id}/domains` | Add domain |
| DELETE | `/api/v1/application/{id}/domains/{domainId}` | Remove domain |
| GET | `/api/v1/application/{id}/companies` | List companies |
| POST | `/api/v1/application/{id}/companies` | Add company |
| DELETE | `/api/v1/application/{id}/companies/{companyId}` | Remove company |

### Administrators

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/administrator` | List administrators |
| GET | `/api/v1/administrator/{userId}` | Get administrator by ID |
| POST | `/api/v1/administrator` | Create administrator |
| PUT | `/api/v1/administrator/{userId}` | Update administrator |
| DELETE | `/api/v1/administrator/{userId}` | Remove administrator |

### Transfer (Ownership)

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/administrators/transfers` | List pending transfers |
| GET | `/api/v1/administrators/transfers/{id}` | Get transfer by ID |
| POST | `/api/v1/administrators/transfers` | Create transfer request |
| POST | `/api/v1/administrators/transfers/{id}/accept` | Accept transfer |
| POST | `/api/v1/administrators/transfers/{id}/reject` | Reject transfer |
| POST | `/api/v1/administrators/transfers/{id}/cancel` | Cancel transfer |

### Roles

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/role` | List all roles |
| GET | `/api/v1/role/{id}` | Get role by ID |
| POST | `/api/v1/role` | Create role |
| PUT | `/api/v1/role/{id}` | Update role |
| DELETE | `/api/v1/role/{id}` | Delete role |
| GET | `/api/v1/role/{id}/permissions` | Get role permissions |
| PUT | `/api/v1/role/{id}/permissions` | Update role permissions |

### Permissions

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/permission` | List all permissions |
| GET | `/api/v1/permission/{id}` | Get permission by ID |

### SSO Pages & Templates

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/sso/pages/{id}` | Get SSO page |
| GET | `/api/v1/sso/pages/domain/{domainId}` | Get pages by domain |
| POST | `/api/v1/sso/pages` | Create SSO page |
| PUT | `/api/v1/sso/pages/{id}` | Update SSO page |
| DELETE | `/api/v1/sso/pages/{id}` | Delete SSO page |
| GET | `/api/v1/sso/templates?ssoPageId={id}` | Get templates by page |
| GET | `/api/v1/sso/templates/{id}` | Get template by ID |
| POST | `/api/v1/sso/templates` | Create template |
| PUT | `/api/v1/sso/templates/{id}` | Update template |
| DELETE | `/api/v1/sso/templates/{id}` | Delete template |

### OAuth 2.0 / OpenID Connect

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/.well-known/openid-configuration` | OIDC discovery document |
| GET | `/.well-known/jwks.json` | JSON Web Key Set |
| GET | `/oauth/authorize` | Authorization endpoint (redirects to login) |
| POST | `/oauth/token` | Token endpoint (authorization_code, refresh_token) |
| POST | `/oauth/introspect` | Token introspection |
| POST | `/oauth/revoke` | Token revocation |
| GET | `/oauth/userinfo` | UserInfo endpoint (requires Bearer token) |

### Audit

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/audit/authentication` | Authentication events (paginated, filterable) |
| GET | `/api/v1/audit/authentication/dashboard` | Recent activity for the dashboard |
| GET | `/api/v1/audit/administrative` | Administrative events (paginated, filterable) |

### Health

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/health` | Health check |
| GET | `/api/v1/health/ready` | Readiness check |
| GET | `/api/v1/health/live` | Liveness check |

## Key Business Rules

1. **First User = SystemOwner** - The first user to register becomes the `SystemOwner` (SUPERADMIN) role.
2. **SystemOwner must confirm email and setup MFA** - Email confirmation and MFA setup are mandatory before the SystemOwner can access the system.
3. **SystemOwner cannot be deleted without transfer** - Ownership must be formally transferred to another administrator before the current SystemOwner can be removed.
4. **Application-scoped access** - `security.UserApplication` is the source of truth for access. A `USER` can only authenticate through the SSO of the business applications assigned to them; users without assigned applications have no access. Superadministrators bypass this check.
5. **Separate panel vs application access** - Only `ADMIN` and `SUPERADMIN` users can authenticate in the Auth0rize Dashboard (`client_id = auth0rize-dashboard`). Standard users must sign in from an assigned business application.
6. **Application administrators** - An assignment with `UserApplication.RoleId = APPLICATION_ADMIN` makes that user an administrator of the application. Application admins only see and manage `USER` accounts that share at least one application they administer. Only a superadministrator can grant or revoke the application-admin role.
7. **Refresh token rotation** - Refresh tokens are rotated on each use. Token reuse is detected and all related tokens are revoked.

## Security Features

- **BCrypt** password hashing (no plain-text passwords)
- **MFA/TOTP** multi-factor authentication with QR code provisioning
- **PKCE** (Proof Key for Code Exchange) for OAuth 2.0 authorization code flow
- **JWT signing** with HMAC-SHA256
- **Refresh token rotation** with reuse detection
- **AES-256** encryption for sensitive data at rest
- **Rate limiting** to prevent brute-force attacks
- **CORS** configuration for allowed origins
- **Security headers** via middleware
- **Parameterized SQL queries** (Dapper) to prevent SQL injection
- **No secrets in logs** - sensitive data is never written to log output
- **Audit trail** for authentication and administrative events

## License

MIT
