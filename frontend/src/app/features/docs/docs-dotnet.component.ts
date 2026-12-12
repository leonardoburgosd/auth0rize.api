import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
  selector: 'app-docs-dotnet',
  standalone: true,
  imports: [],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Integración SSO en .NET</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        Dos escenarios: <strong>(A)</strong> aplicación web con login delegado (cookies +
        OpenIdConnect) y <strong>(B)</strong> API que valida los tokens de acceso (JWT Bearer).
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        A. Aplicación web (MVC / Razor Pages / Blazor)
      </h2>
      <p class="mt-3 text-sm leading-6 text-slate-600">
        Registra la aplicación en el SSO como <strong>confidencial</strong> y usa como Redirect URI
        <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
          >https://tuapp.com/signin-oidc</code
        >.
      </p>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

builder.Services
  .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
  .AddCookie()
  .AddOpenIdConnect("oidc", options =&gt;
  {{ '{' }}
    options.Authority = "https://sso.miempresa.com";  // issuer / discovery
    options.ClientId = "mi-app";
    options.ClientSecret = "TU-SECRET";
    options.ResponseType = "code";
    options.UsePkce = true;
    options.SaveTokens = true;
    options.Scope.Add("openid");
    options.Scope.Add("profile");
    options.Scope.Add("email");
    options.CallbackPath = "/signin-oidc";
  {{ '}' }});

// [Authorize] redirige al SSO; al volver queda la cookie de sesión
app.UseAuthentication();
app.UseAuthorization();</pre>
      <p class="text-sm leading-6 text-slate-600">
        Los claims del usuario (email, nombre) llegan desde el <code>id_token</code>/userinfo. El
        middleware renueva el token con <code>SaveTokens</code> + <code>TokenRenewal</code>; para
        logout revoca el refresh token y llama <code>SignOutAsync</code> de la cookie y del esquema
        "oidc".
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        B. API que valida los tokens
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
  .AddJwtBearer(options =&gt;
  {{ '{' }}
    options.TokenValidationParameters = new TokenValidationParameters
    {{ '{' }}
      ValidateIssuer = true,
      ValidIssuer = "Auth0rize",              // Jwt:Issuer del SSO
      ValidateAudience = true,
      ValidAudience = "Auth0rize.Api",        // Jwt:Audience del SSO
      ValidateIssuerSigningKey = true,
      IssuerSigningKey = new SymmetricSecurityKey(
        Encoding.UTF8.GetBytes("TU-Jwt-SigningKey")),  // Jwt:SigningKey del SSO
      ClockSkew = TimeSpan.FromMinutes(1)
    {{ '}' }};
  {{ '}' }});

builder.Services.AddAuthorization();
// [Authorize] en los controllers: rechaza 401 sin token válido</pre>

      <div class="mt-4 rounded-lg border border-sky-200 bg-sky-50 p-4 text-sm text-sky-800">
        <p class="font-semibold">¿Y sin compartir la clave de firma?</p>
        <p class="mt-1">
          Los tokens se firman con HS256 (clave compartida). Si prefieres no repartir la clave por
          tu infraestructura, valida cada request contra
          <code>POST /oauth/introspect</code> (indica si el token está activo, su dueño y
          expiración).
        </p>
      </div>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Datos que necesitas
      </h2>
      <ul class="mt-3 list-disc space-y-1 pl-5 text-sm text-slate-600">
        <li>URL base del SSO (Authority) &mdash; <code>https://sso.miempresa.com</code></li>
        <li>Client ID y Client Secret (app confidencial)</li>
        <li>Redirect URI registrada: <code>/signin-oidc</code></li>
        <li>
          Para APIs: <code>Auth0rize</code> (issuer), <code>Auth0rize.Api</code> (audience) y
          <code>Jwt:SigningKey</code> según el <code>appsettings.json</code> del SSO
        </li>
      </ul>
    </div>
  `,
})
export class DocsDotnetComponent {}
