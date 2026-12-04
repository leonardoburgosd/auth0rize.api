import { environment } from '../../environments/environment';
import { api } from './api';
import { AuthorizeCode, PortalSession, SsoRequest } from './models';
import { createChallenge, randomToken } from './pkce';
import { clearPending, readPending, savePending } from './storage';

const PENDING_TTL_MS = 10 * 60 * 1000;

export type AuthPageType = 'LOGIN' | 'FORGOT_PASSWORD' | 'RESET_PASSWORD' | 'MFA' | 'ACCOUNT_CONFIRMATION';
export type AuthPageVariant = 'default' | 'mfa-setup';

export interface PageRoute {
  page: AuthPageType;
  variant: AuthPageVariant;
}

/**
 * Parámetros con los que la aplicación integrada abrió el portal. Es la
 * "configuración que llega por la URL": identifica la aplicación, el diseño que
 * hay que cargar y dónde devolver el authorization code.
 */
export function readSsoRequestFromUrl(): SsoRequest | null {
  const params = new URLSearchParams(window.location.search);
  const clientId = params.get('client_id');
  const redirectUri = params.get('redirect_uri');
  if (!clientId || !redirectUri) return null;

  return {
    clientId,
    redirectUri,
    scope: params.get('scope') ?? environment.scope,
    state: params.get('state') ?? '',
    codeChallenge: params.get('code_challenge') ?? '',
    codeChallengeMethod: params.get('code_challenge_method') ?? ''
  };
}

/** Dominio pedido explícitamente en la URL (nombre, código o id). */
export function readDomainParam(): string | null {
  return new URLSearchParams(window.location.search).get('domain');
}

/** Solicitud del propio portal: cliente configurado + PKCE + retorno al origen. */
export async function createPortalRequest(): Promise<SsoRequest> {
  const verifier = randomToken(64);
  const state = randomToken(32);
  savePending({ verifier, state, createdAt: Date.now() });

  return {
    clientId: environment.clientId,
    redirectUri: environment.redirectUri || window.location.origin,
    scope: environment.scope,
    state,
    codeChallenge: await createChallenge(verifier),
    codeChallengeMethod: 'S256'
  };
}

/** Canjea el code devuelto al portal y arma la sesión local. */
export async function completePortalLogin(code: string, state: string | null): Promise<PortalSession> {
  const pending = readPending();
  if (!pending) {
    throw new Error('No hay una solicitud de inicio de sesión pendiente o ya expiró. Vuelve a intentarlo.');
  }
  if (Date.now() - pending.createdAt > PENDING_TTL_MS) {
    clearPending();
    throw new Error('La solicitud de inicio de sesión expiró. Vuelve a intentarlo.');
  }
  if (!state || state !== pending.state) {
    clearPending();
    throw new Error('El parámetro state no coincide: el inicio de sesión se canceló por seguridad.');
  }
  clearPending();

  const redirectUri = environment.redirectUri || window.location.origin;
  const payload = await api.exchangeCode(code, pending.verifier, environment.clientId, redirectUri);
  const profile = await api.userInfo(payload.access_token!);

  return {
    accessToken: payload.access_token!,
    refreshToken: payload.refresh_token ?? '',
    expiresAt: Date.now() + (payload.expires_in ?? 3600) * 1000,
    user: {
      sub: profile.sub ?? 0,
      email: profile.email ?? '',
      userName: profile.preferred_username ?? null,
      firstName: profile.given_name ?? null,
      lastName: profile.family_name ?? null,
      emailVerified: profile.email_verified ?? false
    }
  };
}

/** Devuelve el control a la aplicación con el code (y el state original). */
export function redirectWithCode(request: SsoRequest, result: AuthorizeCode): void {
  const target = new URL(result.redirect_uri || request.redirectUri);
  target.searchParams.set('code', result.code);
  if (result.state) target.searchParams.set('state', result.state);
  window.location.assign(target.toString());
}

/** Ruta actual → página del portal. */
export function routeFromPath(pathname: string, search: string): PageRoute | null {
  const path = pathname.replace(/\/+$/, '').toLowerCase() || '/';
  const params = new URLSearchParams(search);

  switch (path) {
    case '/login':
      return { page: 'LOGIN', variant: 'default' };
    case '/forgot-password':
      return { page: 'FORGOT_PASSWORD', variant: 'default' };
    case '/reset-password':
      return { page: 'RESET_PASSWORD', variant: 'default' };
    case '/mfa':
    case '/mfa/verify':
      return { page: 'MFA', variant: 'default' };
    case '/mfa/setup':
      return { page: 'MFA', variant: 'mfa-setup' };
    case '/confirm-account':
      return { page: 'ACCOUNT_CONFIRMATION', variant: 'default' };
    case '/':
      return params.has('code') || params.has('error')
        ? null
        : { page: 'LOGIN', variant: 'default' };
    default:
      return { page: 'LOGIN', variant: 'default' };
  }
}

export function messageOf(error: unknown): string {
  if (error instanceof Error) return error.message;
  if (typeof error === 'string') return error;
  return 'Ocurrió un error inesperado.';
}
