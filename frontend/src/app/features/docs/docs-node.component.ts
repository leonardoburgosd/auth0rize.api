import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
  selector: 'app-docs-node',
  standalone: true,
  imports: [],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Integración SSO en Node.js / Nest.js</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        Con <code>openid-client</code> (librería certificada OpenID) en Express o NestJS. Backend
        confidencial: usa Client Secret solo en el servidor.
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        1. Instalar
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
npm install openid-client</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        2. Descubrir y configurar
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
import {{ '{' }} Issuer, generators {{ '}' }} from 'openid-client';

const issuer = await Issuer.discover(
  'https://sso.miempresa.com/.well-known/openid-configuration'
);

const client = new issuer.Client({{ '{' }}
  client_id: 'mi-app',
  client_secret: 'TU-SECRET',          // omitir si es app pública
  redirect_uris: ['https://miapp.com/callback'],
  response_types: ['code'],
{{ '}' }});</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        3. Login (con PKCE)
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
const code_verifier = generators.codeVerifier();
const code_challenge = generators.codeChallenge(code_verifier);
const state = generators.state();

const url = client.authorizationUrl({{ '{' }}
  scope: 'openid profile email',
  state,
  code_challenge,
  code_challenge_method: 'S256',
{{ '}' }});
res.redirect(url);</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        4. Callback: canjear código
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
const tokens = await client.callback(
  'https://miapp.com/callback',
  {{ '{' }} code, state {{ '}' }},
  {{ '{' }} code_verifier {{ '}' }}
);

// Datos del usuario
const userinfo = await client.userinfo(tokens.access_token);
console.log(userinfo.email, userinfo.firstName, userinfo.lastName);

// Renovar y revocar
const refreshed = await client.refresh(tokens.refresh_token);
await client.revoke(refreshed.refresh_token);</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        NestJS: controlador de login
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
// auth.controller.ts
import {{ '{' }} Controller, Get, Req, Res {{ '}' }} from '&#64;nestjs/common';
import {{ '{' }} Issuer, generators {{ '}' }} from 'openid-client';

&#64;Controller('auth')
export class AuthController {{ '{' }}
  &#64;Get('login')
  async login(&#64;Req() req, &#64;Res() res) {{ '{' }}
    const issuer = await Issuer.discover(
      'https://sso.miempresa.com/.well-known/openid-configuration'
    );
    const client = new issuer.Client({{ '{' }}
      client_id: 'mi-app',
      client_secret: process.env.SSO_CLIENT_SECRET,
      redirect_uris: ['https://miapp.com/auth/callback'],
      response_types: ['code'],
    {{ '}' }});

    const code_verifier = generators.codeVerifier();
    const state = generators.state();
    req.session.code_verifier = code_verifier;
    req.session.state = state;

    const url = client.authorizationUrl({{ '{' }}
      scope: 'openid profile email',
      state,
      code_challenge: generators.codeChallenge(code_verifier),
      code_challenge_method: 'S256',
    {{ '}' }});

    return res.redirect(url);
  {{ '}' }}
{{ '}' }}</pre>

      <div class="mt-6 rounded-lg border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">
        <p class="font-semibold">Nota de seguridad</p>
        <ul class="mt-2 list-disc space-y-1 pl-5">
          <li>Guarda los tokens en el servidor (sesión/cookies httpOnly), nunca en el cliente.</li>
          <li>
            <code>state</code> y <code>code_verifier</code> deben vivir en la sesión del servidor
            hasta el callback (valida que el <code>state</code> coincida).
          </li>
          <li>
            Al terminar: revoca el refresh token en <code>/oauth/revoke</code> y limpia la sesión.
          </li>
        </ul>
      </div>
    </div>
  `,
})
export class DocsNodeComponent {}
