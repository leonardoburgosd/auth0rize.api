export interface ApiResponse<T> {
  success: boolean;
  message?: string | null;
  data: T | null;
}

export interface UserProfile {
  sub: number;
  email: string;
  userName: string | null;
  firstName: string | null;
  lastName: string | null;
  emailVerified: boolean;
}

export interface PortalSession {
  accessToken: string;
  refreshToken: string;
  /** Momento (epoch ms) en el que caduca el access token. */
  expiresAt: number;
  user: UserProfile;
}

/** Parámetros OAuth con los que una aplicación abre el portal (o el propio portal). */
export interface SsoRequest {
  clientId: string;
  redirectUri: string;
  scope: string;
  state: string;
  codeChallenge: string;
  codeChallengeMethod: string;
}

export interface PortalPending {
  verifier: string;
  state: string;
  createdAt: number;
}

export interface LoginResult {
  userId: number;
  email: string;
  userName: string;
  firstName: string;
  lastName: string;
  isConfirmed: boolean;
  isMfaActive: boolean;
  mfaChallengeId?: string | null;
  requiresMfa: boolean;
  accessToken?: string | null;
  refreshToken?: string | null;
  expiresIn?: number | null;
  tokenType?: string | null;
}

export interface AuthorizeCode {
  code: string;
  state?: string | null;
  redirect_uri: string;
}

export interface MfaChallenge {
  challengeId: string;
  clientId: string;
  createdAt: number;
}

export interface MfaSetupResult {
  userMfaId: number;
  secret: string;
  qrCodeUri: string;
  backupCodes: string[];
}

export interface TokenPayload {
  access_token?: string;
  refresh_token?: string;
  expires_in?: number;
  error?: string;
  error_description?: string;
}

export interface UserInfoPayload {
  sub?: number;
  email?: string;
  preferred_username?: string | null;
  given_name?: string | null;
  family_name?: string | null;
  email_verified?: boolean;
}
