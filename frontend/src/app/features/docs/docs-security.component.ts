import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
  selector: 'app-docs-security',
  standalone: true,
  imports: [],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Seguridad</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        Checklist recomendado para integrar y operar el SSO de forma segura en producción.
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Transporte y red
      </h2>
      <ul class="mt-3 list-disc space-y-1.5 pl-5 text-sm leading-6 text-slate-600">
        <li>
          <strong>HTTPS obligatorio</strong> en el SSO y en todas las apps (TLS con Let's Encrypt o
          certificado propio). Sin HTTP en producción.
        </li>
        <li>
          Activa HSTS en el reverse proxy y reenvía <code>X-Forwarded-Proto</code>/<code>Host</code>
          para que el issuer se calcule bien.
        </li>
        <li>
          Restringe por firewall/VPN si el SSO es solo para red interna; expone solo lo necesario
          (80/443).
        </li>
        <li>
          Configura <code>Cors:AllowedOrigins</code> con los orígenes exactos de tus apps; nunca
          <code>*</code>.
        </li>
      </ul>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Flujo OAuth
      </h2>
      <ul class="mt-3 list-disc space-y-1.5 pl-5 text-sm leading-6 text-slate-600">
        <li>Solo <strong>Authorization Code + PKCE (S256)</strong>; nunca el flujo implícito.</li>
        <li>
          Valida siempre <code>state</code> (CSRF) y, si usas OIDC completo, <code>nonce</code>.
        </li>
        <li>Redirect URIs registradas <strong>exactas</strong>, con HTTPS y sin comodines.</li>
        <li>
          El Client Secret se ingresa al crear la aplicación: guárdalo en variables de entorno o
          bóveda de secretos, jamás en el repositorio ni en el navegador.
        </li>
        <li>Apps sin backend = públicas (solo PKCE, sin secret).</li>
      </ul>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Tokens
      </h2>
      <ul class="mt-3 list-disc space-y-1.5 pl-5 text-sm leading-6 text-slate-600">
        <li>
          Cada API debe validar <strong>issuer, audience, firma y expiración</strong> (o usar
          <code>/oauth/introspect</code>).
        </li>
        <li>Access tokens cortos (por defecto 60 min) + refresh token renovado.</li>
        <li>Revoca el refresh token en el logout (<code>/oauth/revoke</code>).</li>
        <li>
          En SPA: prefiere memoria/sessionStorage; lo ideal es un backend (BFF) con cookies
          <code>httpOnly</code> + <code>SameSite</code>.
        </li>
        <li>Evita imprimir tokens en logs.</li>
      </ul>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Operación (self-hosted)
      </h2>
      <ul class="mt-3 list-disc space-y-1.5 pl-5 text-sm leading-6 text-slate-600">
        <li>
          2FA obligatorio para superadministradores (configurable en el primer arranque con
          <code>RequireOwnerMfa</code>).
        </li>
        <li>
          Rotar los secretos de <code>appsettings.json</code> en producción:
          <code>Jwt:SigningKey</code>, <code>Encryption:Key</code>, credenciales SMTP.
        </li>
        <li>
          Backups periódicos de PostgreSQL (<code>pg_dump</code>) &mdash; ahí viven usuarios, tokens
          y auditoría.
        </li>
        <li>
          Rate limiting activo por defecto (100 req/min) y auditoría en <code>history.*</code> para
          revisar accesos.
        </li>
        <li>
          Actualiza el sistema base, la API y las dependencias; mantén Serilog con retención de
          logs.
        </li>
        <li>
          El panel de administración y <code>/setup</code> solo deben ser accesibles donde
          corresponda (red interna/VPN si aplica).
        </li>
      </ul>

      <div class="mt-6 rounded-lg border border-teal-200 bg-teal-50 p-4 text-sm text-teal-800">
        <p class="font-semibold">Resumen mínimo viable</p>
        <p class="mt-1">
          HTTPS + PKCE + state + redirect URIs exactas + secretos en el servidor + tokens validados
          en cada API + logout con revocación + backups.
        </p>
      </div>
    </div>
  `,
})
export class DocsSecurityComponent {}
