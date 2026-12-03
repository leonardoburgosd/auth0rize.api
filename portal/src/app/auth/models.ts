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

export interface PendingLogin {
  state: string;
  verifier: string;
  redirectUri: string;
  createdAt: number;
}
