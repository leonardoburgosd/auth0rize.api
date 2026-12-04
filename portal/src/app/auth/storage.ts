import { MfaChallenge, PortalPending, PortalSession, SsoRequest } from './models';

const SSO_KEY = 'auth0rize.portal.sso';
const PENDING_KEY = 'auth0rize.portal.pending';
const SESSION_KEY = 'auth0rize.portal.session';
const MFA_KEY = 'auth0rize.portal.mfa';
const FLASH_KEY = 'auth0rize.portal.flash';

function readJson<T>(key: string): T | null {
  const raw = sessionStorage.getItem(key);
  if (!raw) return null;

  try {
    return JSON.parse(raw) as T;
  } catch {
    sessionStorage.removeItem(key);
    return null;
  }
}

function writeJson(key: string, value: unknown): void {
  sessionStorage.setItem(key, JSON.stringify(value));
}

/* Solicitud OAuth de la aplicación que abrió el portal ------------------- */

export function readSsoRequest(): SsoRequest | null {
  const request = readJson<SsoRequest>(SSO_KEY);
  return request?.clientId && request.redirectUri ? request : null;
}

export function saveSsoRequest(request: SsoRequest): void {
  writeJson(SSO_KEY, request);
}

/* Solicitud del propio portal (Authorization Code + PKCE) ---------------- */

export function readPending(): PortalPending | null {
  return readJson<PortalPending>(PENDING_KEY);
}

export function savePending(pending: PortalPending): void {
  writeJson(PENDING_KEY, pending);
}

export function clearPending(): void {
  sessionStorage.removeItem(PENDING_KEY);
}

/* Sesión del portal ------------------------------------------------------ */

export function readSession(): PortalSession | null {
  const session = readJson<PortalSession>(SESSION_KEY);
  if (!session?.accessToken) return null;

  if (session.expiresAt && session.expiresAt <= Date.now()) {
    sessionStorage.removeItem(SESSION_KEY);
    return null;
  }

  return session;
}

export function saveSession(session: PortalSession): void {
  writeJson(SESSION_KEY, session);
}

export function clearSession(): void {
  sessionStorage.removeItem(SESSION_KEY);
  sessionStorage.removeItem(PENDING_KEY);
}

/* Reto del segundo factor ------------------------------------------------ */

export function readMfaChallenge(): MfaChallenge | null {
  const challenge = readJson<MfaChallenge>(MFA_KEY);
  return challenge?.challengeId ? challenge : null;
}

export function saveMfaChallenge(challenge: MfaChallenge): void {
  writeJson(MFA_KEY, challenge);
}

export function clearMfaChallenge(): void {
  sessionStorage.removeItem(MFA_KEY);
}

/* Mensaje de una sola lectura (por ejemplo, un error del callback) ------- */

export function setFlash(message: string): void {
  sessionStorage.setItem(FLASH_KEY, message);
}

export function consumeFlash(): string {
  const message = sessionStorage.getItem(FLASH_KEY) ?? '';
  sessionStorage.removeItem(FLASH_KEY);
  return message;
}
