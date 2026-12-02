export const environment = {
  production: true,
  // In production the dashboard is served by nginx, which proxies /api/* to the
  // API container, so the browser talks to the same origin and no CORS
  // configuration is needed. See frontend/nginx.conf and docker-compose.yml.
  apiUrl: '/api/v1'
};
