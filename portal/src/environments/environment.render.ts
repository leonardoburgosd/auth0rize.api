export const environment = {
  production: true,
  // Sitio estático en Render: no hay proxy, así que el navegador llama a la API
  // directamente. El origen de este sitio debe estar en Cors:AllowedOrigins.
  apiBaseUrl: 'https://auth0rize-api.onrender.com',
  clientId: 'portal-clientes',
  scope: 'openid profile email',
  // Debe coincidir exactamente con un Redirect URI registrado en la aplicación.
  redirectUri: 'https://auth0rize-app.onrender.com'
};
