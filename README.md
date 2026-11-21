# Auth0rize.Sso - Identity Provider / SSO API

## Overview

Auth0rize.Sso is a centralized Single Sign-On (SSO) and identity provider system built with .NET 8. It provides authentication, authorization, user management, and OAuth 2.0 / OpenID Connect capabilities. The API is designed to be deployed independently and integrated with any frontend application (Angular, React, Ionic, etc.).

## Architecture

The solution follows Clean Architecture with clear separation of concerns:

```
src/
  Auth0rize.Sso.Api/            # Presentation layer
    Controllers/            # API endpoints
    Middleware/              # Request pipeline components
    Filters/                # Action/result filters
    Configuration/          # Service registration, JWT, CORS setup
  Auth0rize.Sso.Application/     # Business logic layer
    Commands/               # Write operations (CQRS)
    Queries/                # Read operations (CQRS)
    DTOs/                   # Request/Response models
    Validators/             # FluentValidation validators
    Services/               # Application service implementations
    Interfaces/             # Service contracts
    Mapping/                # Object mapping profiles
  Auth0rize.Sso.Domain/          # Domain layer
    Entities/               # Domain entities
    Enums/                  # Enumeration types
    ValueObjects/           # Value objects (PaginationParams, etc.)
    Exceptions/             # Domain exceptions
    Rules/                  # Business rules
  Auth0rize.Sso.Infrastructure/  # Infrastructure layer
    Data/                   # Dapper repositories, SQL queries
    Auth/                   # JWT token generation, authentication
    MFA/                    # TOTP multi-factor authentication
    Cryptography/           # AES-256 encryption, BCrypt
    Email/                  # Email sending (MailKit)
    OIDC/                   # OpenID Connect implementation
    Audit/                  # Audit event logging
    Security/               # Security utilities
```

## Tech Stack

| Category | Technology |
|----------|------------|
| Runtime | .NET 8 |
| Framework | ASP.NET Core Web API |
| Language | C# |
| Database | PostgreSQL 14+ |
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

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [PostgreSQL 14+](https://www.postgresql.org/download/)
- SMTP server for email delivery (e.g., Gmail, SendGrid, Mailgun)

## Database Setup

1. Create the PostgreSQL database:

```sql
CREATE DATABASE cens_sso;
```

2. Run the schema and seed script:

```bash
psql -U postgres -d cens_sso -f db.sql
```

3. Run stored procedures (if applicable):

```bash
psql -U postgres -d cens_sso -f sql/stored_procedures.sql
```

## Configuration

All configuration lives in `src/Auth0rize.Sso.Api/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=cens_sso;Username=postgres;Password=postgres"
  },
  "Jwt": {
    "Issuer": "Auth0rize.Sso",
    "Audience": "Auth0rize.Sso.Api",
    "SigningKey": "YOUR_SECRET_KEY_HERE_MINIMUM_32_CHARACTERS_LONG!!",
    "ExpirationMinutes": 60,
    "RefreshExpirationDays": 30
  },
  "Encryption": {
    "Key": "YOUR_ENCRYPTION_KEY_HERE_32_CHARS!"
  },
  "Email": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "Username": "",
    "Password": "",
    "FromAddress": "noreply@cens.com"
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
| `Email__Host` | SMTP host |
| `Email__Port` | SMTP port |
| `Email__Username` | SMTP username |
| `Email__Password` | SMTP password |
| `Email__FromAddress` | Sender email address |

## Running

```bash
dotnet restore
dotnet build
dotnet run --project src/Auth0rize.Sso.Api
```

The API will start at `https://localhost:5001` (or `http://localhost:5000`).

Swagger UI is available at `/swagger`.

## API Endpoints

### Setup

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/setup/status` | Check if system is initialized |
| POST | `/api/v1/setup/initialize` | Initialize the system (first admin) |

### Authentication

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/v1/auth/login` | User login |
| POST | `/api/v1/auth/register` | User registration |
| POST | `/api/v1/auth/confirm-email` | Confirm email address |
| POST | `/api/v1/auth/resend-confirmation` | Resend confirmation email |
| POST | `/api/v1/auth/forgot-password` | Request password reset |
| POST | `/api/v1/auth/reset-password` | Reset password with token |
| POST | `/api/v1/auth/change-password` | Change password (authenticated) |
| POST | `/api/v1/auth/refresh-token` | Refresh access token |
| POST | `/api/v1/auth/revoke-token` | Revoke a token |
| POST | `/api/v1/auth/introspect` | Introspect a token |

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
4. **Admin is domain-scoped** - Administrators operate within their assigned domains. Authorization is enforced at the backend level.
5. **Separate admin vs application access** - The system distinguishes between admin panel access and application-level SSO access.
6. **Refresh token rotation** - Refresh tokens are rotated on each use. Token reuse is detected and all related tokens are revoked.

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
