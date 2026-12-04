import { environment } from '../../environments/environment';
import {
  ApiResponse,
  AuthorizeCode,
  LoginResult,
  MfaSetupResult,
  SsoRequest,
  TokenPayload,
  UserInfoPayload
} from './models';

export class ApiError extends Error {
  constructor(
    message: string,
    readonly status = 0
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

const BASE = environment.apiBaseUrl;

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${BASE}${path}`, init);
  } catch {
    throw new ApiError('No se pudo conectar con el servidor de autenticación.');
  }

  const body = (await response.json().catch(() => null)) as
    | (Partial<ApiResponse<T>> & { error?: string; error_description?: string; title?: string })
    | null;

  if (!response.ok || body?.success === false) {
    throw new ApiError(
      body?.message || body?.error_description || body?.error || body?.title || `La solicitud falló (${response.status}).`,
      response.status
    );
  }

  return (body?.data ?? (body as T)) as T;
}

function post<T>(path: string, payload: unknown, accessToken?: string): Promise<T> {
  const headers: Record<string, string> = { 'Content-Type': 'application/json' };
  if (accessToken) headers['Authorization'] = `Bearer ${accessToken}`;

  return request<T>(path, { method: 'POST', headers, body: JSON.stringify(payload) });
}

export const api = {
  async identify(emailOrUserName: string): Promise<boolean> {
    const result = await post<{ exists: boolean }>('/api/v1/Auth/identify', { emailOrUserName });
    return !!result?.exists;
  },

  login(emailOrUserName: string, password: string, clientId: string): Promise<LoginResult> {
    return post<LoginResult>('/api/v1/Auth/login', { emailOrUserName, password, clientId });
  },

  loginMfa(challengeId: string, code: string, clientId: string): Promise<LoginResult> {
    return post<LoginResult>('/api/v1/Auth/login/mfa', { challengeId, code, clientId });
  },

  forgotPassword(email: string, clientId: string): Promise<unknown> {
    return post('/api/v1/Auth/forgot-password', { email, clientId });
  },

  resetPassword(token: string, userId: number, newPassword: string, confirmPassword: string): Promise<unknown> {
    return post('/api/v1/Auth/reset-password', { token, userId, newPassword, confirmPassword });
  },

  confirmEmail(token: string, userId: number): Promise<unknown> {
    return post('/api/v1/Auth/confirm-email', { token, userId });
  },

  /** Emite el authorization code para la aplicación que abrió el portal. */
  authorizeCode(accessToken: string, sso: SsoRequest): Promise<AuthorizeCode> {
    return post<AuthorizeCode>(
      '/oauth/authorize',
      {
        response_type: 'code',
        client_id: sso.clientId,
        redirect_uri: sso.redirectUri,
        scope: sso.scope,
        state: sso.state,
        code_challenge: sso.codeChallenge,
        code_challenge_method: sso.codeChallengeMethod
      },
      accessToken
    );
  },

  mfaSetup(accessToken: string, userId: number): Promise<MfaSetupResult> {
    return post<MfaSetupResult>('/api/v1/Mfa/setup', { userId, mfaType: 'TOTP' }, accessToken);
  },

  mfaConfirm(accessToken: string, userId: number, userMfaId: number, code: string): Promise<unknown> {
    return post('/api/v1/Mfa/confirm', { userId, userMfaId, code }, accessToken);
  },

  /** Canjea el code del portal (cliente público, sin secret) por tokens. */
  async exchangeCode(code: string, verifier: string, clientId: string, redirectUri: string): Promise<TokenPayload> {
    const response = await fetch(`${BASE}/oauth/token`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        grant_type: 'authorization_code',
        code,
        client_id: clientId,
        redirect_uri: redirectUri,
        code_verifier: verifier
      })
    });

    const payload = (await response.json().catch(() => null)) as TokenPayload | null;
    if (!response.ok || !payload?.access_token) {
      throw new ApiError(
        payload?.error_description || payload?.error || 'No se pudo canjear el código de autorización.',
        response.status
      );
    }

    return payload;
  },

  async userInfo(accessToken: string): Promise<UserInfoPayload> {
    const response = await fetch(`${BASE}/oauth/userinfo`, {
      headers: { Authorization: `Bearer ${accessToken}` }
    });

    if (!response.ok) {
      throw new ApiError('No se pudo leer el perfil del usuario; vuelve a iniciar sesión.', response.status);
    }

    return (await response.json()) as UserInfoPayload;
  },

  /** Revocación best-effort: la sesión local se cierra aunque el servidor falle. */
  async revoke(accessToken: string, refreshToken: string, clientId: string): Promise<void> {
    const token = refreshToken || accessToken;
    if (!token) return;

    try {
      await fetch(`${BASE}/oauth/revoke`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          token,
          token_type_hint: refreshToken ? 'refresh_token' : 'access_token',
          client_id: clientId
        })
      });
    } catch {
      // Sin red: la sesión ya se limpió en el navegador.
    }
  }
};
