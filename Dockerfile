# Single image with the API and the dashboard: the Angular app is built with
# pnpm, then copied into the API's wwwroot, so one container serves both.
#
#   docker build -t auth0rize .
#   docker compose up -d --build      # http://localhost:5000

# ---------------------------------------------------------------------------
# 1. Dashboard (Angular + pnpm lockfile)
# ---------------------------------------------------------------------------
FROM node:22-alpine AS dashboard
WORKDIR /src/frontend

# pnpm comes from corepack, pinned by "packageManager" in package.json.
RUN corepack enable

# The preinstall guard (scripts/check-package-manager.mjs) runs on install.
COPY frontend/package.json frontend/pnpm-lock.yaml frontend/pnpm-workspace.yaml ./
COPY frontend/scripts ./scripts
RUN pnpm install --frozen-lockfile

COPY frontend ./
RUN pnpm run build

# ---------------------------------------------------------------------------
# 2. API (.NET 8)
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS api
WORKDIR /src
COPY backend ./backend
RUN dotnet restore backend/Auth0rize.sln
RUN dotnet publish backend/auth0rize.api/auth0rize.api.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---------------------------------------------------------------------------
# 3. Runtime: API + dashboard in the same process/port
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=api /app/publish ./
COPY --from=dashboard /src/frontend/dist/auth0rize.dashboard/browser ./wwwroot

ENV ASPNETCORE_ENVIRONMENT=Development
ENV ASPNETCORE_URLS=http://+:5000

EXPOSE 5000
ENTRYPOINT ["dotnet", "auth0rize.api.dll"]
