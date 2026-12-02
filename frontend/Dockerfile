# Builds the Angular dashboard with the pnpm lockfile and serves it with nginx.
# nginx also proxies /api/* to the API container, so the browser uses a single
# origin (see nginx.conf and environment.production.ts).

FROM node:22-alpine AS build
WORKDIR /app

# pnpm comes from corepack, pinned by "packageManager" in package.json.
RUN corepack enable

# The preinstall guard (scripts/check-package-manager.mjs) runs on install.
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
COPY scripts ./scripts
RUN pnpm install --frozen-lockfile

COPY . .
RUN pnpm run build

FROM nginx:1.27-alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/auth0rize.dashboard/browser /usr/share/nginx/html

EXPOSE 80
