export const environment = {
  production: true,
  // Vacío = mismo origen: nginx proxya /api, /oauth y /.well-known a la API
  // (ver portal/nginx.conf), así no hace falta configurar CORS.
  apiBaseUrl: '',
  clientId: 'portal-clientes',
  scope: 'openid profile email',
  // Vacío = se usa window.location.origin. Debe coincidir exactamente con un
  // Redirect URI registrado en la aplicación.
  redirectUri: ''
};
