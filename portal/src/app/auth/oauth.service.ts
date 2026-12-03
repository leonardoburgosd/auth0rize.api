import { environment } from '../../environments/environment';
import { PendingLogin, PortalSession, UserProfile } from './models';

const PENDING_KEY = 'auth0rize.portal.pending';
const SESSION_KEY = 'auth0rize.portal.session';
const PENDING_TTL_MS = 10 * 60 * 1000;

interface TokenPayload {
  access_token?: string;
  refresh_token?: string;
  expires_in?: number;
  error?: string;
  error_description?: string;
  message?: string;
}

interface UserInfoPayload {
  sub?: number;
  email?: string;
  preferred_username?: string | null;
  given_name?: string | null;
  family_name?: string | null;
  email_verified?: boolean;
}

/**
 * Cliente del flujo OAuth 2.0 Authorization Code + PKCE de Auth0rize.
 * No guarda secretos: `portal-clientes` es una aplicación pública, así que la
 * seguridad del intercambio depende del `code_verifier` generado en el navegador.
 */
export class OAuthService {
  private readonly redirectUri = environment.redirectUri || window.location.origin;

  /** Genera el par PKCE y envía al usuario al endpoint de autorización. */
  async beginLogin(): Promise<void> {
    const verifier = randomToken(64);
    const challenge = base64UrlEncode(
      new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(verifier)))
    );
    const state = randomToken(32);

    const pending: PendingLogin = { state, verifier, redirectUri: this.redirectUri, createdAt: Date.now() };
    sessionStorage.setItem(PENDING_KEY, JSON.stringify(pending));

    const url = new URL(this.endpoint('/oauth/authorize'), window.location.origin);
    url.searchParams.set('response_type', 'code');
    url.searchParams.set('client_id', environment.clientId);
    url.searchParams.set('redirect_uri', this.redirectUri);
    url.searchParams.set('scope', environment.scope);
    url.searchParams.set('state', state);
    url.searchParams.set('code_challenge', challenge);
    url.searchParams.set('code_challenge_method', 'S256');

    window.location.assign(url.toString());
  }

  /** Valida el `state` y canjea el código de autorización por tokens + perfil. */
  async completeLogin(code: string, state: string | null): Promise<PortalSession> {
    const pending = this.readPending();
    if (!pending) {
      throw new Error('No hay una solicitud de inicio de sesión pendiente o ya expiró. Vuelve a intentarlo.');
    }
    if (!state || state !== pending.state) {
      sessionStorage.removeItem(PENDING_KEY);
      throw new Error('El parámetro state no coincide: el inicio de sesión se canceló por seguridad.');
    }
    sessionStorage.removeItem(PENDING_KEY);

    const response = await fetch(this.endpoint('/oauth/token'), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        grant_type: 'authorization_code',
        code,
        client_id: environment.clientId,
        redirect_uri: pending.redirectUri,
        code_verifier: pending.verifier
      })
    });

    const payload = (await response.json().catch(() => null)) as TokenPayload | null;
    if (!response.ok || !payload?.access_token) {
      throw new Error(
        payload?.error_description ||
          payload?.message ||
          payload?.error ||
          'No se pudo canjear el código de autorización.'
      );
    }

    const user = await this.fetchProfile(payload.access_token);
    const session: PortalSession = {
      accessToken: payload.access_token,
      refreshToken: payload.refresh_token ?? '',
      expiresAt: Date.now() + (payload.expires_in ?? 3600) * 1000,
      user
    };

    sessionStorage.setItem(SESSION_KEY, JSON.stringify(session));
    return session;
  }

  /** Sesión guardada en la pestaña actual, o `null` si no hay o ya caducó. */
  readSession(): PortalSession | null {
    const raw = sessionStorage.getItem(SESSION_KEY);
    if (!raw) return null;

    try {
      const session = JSON.parse(raw) as PortalSession;
      if (!session.accessToken || session.expiresAt <= Date.now()) {
        sessionStorage.removeItem(SESSION_KEY);
        return null;
      }
      return session;
    } catch {
      sessionStorage.removeItem(SESSION_KEY);
      return null;
    }
  }

  clearSession(): void {
    sessionStorage.removeItem(SESSION_KEY);
    sessionStorage.removeItem(PENDING_KEY);
  }

  /** Revoca el refresh token (o el access token) en el servidor. */
  async revoke(session: PortalSession): Promise<void> {
    const token = session.refreshToken || session.accessToken;
    if (!token) return;

    try {
      await fetch(this.endpoint('/oauth/revoke'), {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          token,
          token_type_hint: session.refreshToken ? 'refresh_token' : 'access_token',
          client_id: environment.clientId
        })
      });
    } catch {
      // La sesión local ya se cerró; si el servidor no responde no bloqueamos al usuario.
    }
  }

  private async fetchProfile(accessToken: string): Promise<UserProfile> {
    const response = await fetch(this.endpoint('/oauth/userinfo'), {
      headers: { Authorization: `Bearer ${accessToken}` }
    });

    if (!response.ok) {
      throw new Error('No se pudo leer el perfil del usuario; vuelve a iniciar sesión.');
    }

    const payload = (await response.json()) as UserInfoPayload;
    return {
      sub: payload.sub ?? 0,
      email: payload.email ?? '',
      userName: payload.preferred_username ?? null,
      firstName: payload.given_name ?? null,
      lastName: payload.family_name ?? null,
      emailVerified: payload.email_verified ?? false
    };
  }

  private readPending(): PendingLogin | null {
    const raw = sessionStorage.getItem(PENDING_KEY);
    if (!raw) return null;

    try {
      const pending = JSON.parse(raw) as PendingLogin;
      if (!pending.state || !pending.verifier || Date.now() - pending.createdAt > PENDING_TTL_MS) {
        sessionStorage.removeItem(PENDING_KEY);
        return null;
      }
      return pending;
    } catch {
      sessionStorage.removeItem(PENDING_KEY);
      return null;
    }
  }

  private endpoint(path: string): string {
    return `${environment.apiBaseUrl}${path}`;
  }
}

function randomToken(bytes: number): string {
  return base64UrlEncode(crypto.getRandomValues(new Uint8Array(bytes)));
}

function base64UrlEncode(bytes: Uint8Array): string {
  let binary = '';
  for (const byte of bytes) {
    binary += String.fromCharCode(byte);
  }
  return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}
