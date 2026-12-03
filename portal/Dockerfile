# Builds the Angular portal with the pnpm lockfile and serves it with nginx.
# nginx also proxies /api, /oauth and /.well-known to the API container, so the
# browser uses a single origin (see nginx.conf and environment.production.ts).

FROM node:22-alpine AS build
WORKDIR /app

# pnpm comes from corepack, pinned by "packageManager" in package.json.
RUN corepack enable

COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile

COPY . .
RUN pnpm run build

FROM nginx:1.27-alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/auth0rize.portal/browser /usr/share/nginx/html

EXPOSE 80
