export const environment = {
  production: false,
  // Vacío = mismo origen; el dev-server proxya /api, /oauth y /.well-known a la
  // API local (ver proxy.conf.json), así no hace falta configurar CORS.
  apiBaseUrl: '',
  clientId: 'portal-clientes',
  scope: 'openid profile email',
  // Vacío = se usa window.location.origin. Debe coincidir exactamente con un
  // Redirect URI registrado en la aplicación.
  redirectUri: ''
};
