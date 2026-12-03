# Auth0rize Dashboard (Angular 21) served by nginx.
#
# Built with the "development" configuration on purpose: it uses
# src/app/environments/environment.ts, so the dashboard calls the API at
# http://localhost:5000/api/v1 (the port published by the api service in
# backend/docker-compose.yml). The production configuration still points to
# the Render deployment and is only used when publishing there.

FROM node:22-alpine AS build
WORKDIR /app

RUN corepack enable

COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
# The preinstall guard (package manager check) runs during install.
COPY scripts ./scripts
RUN pnpm install --frozen-lockfile

COPY . .
RUN pnpm exec ng build --configuration development

FROM nginx:alpine AS runtime

COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/auth0rize.dashboard/browser /usr/share/nginx/html

EXPOSE 80
