export interface LoginRequest {
  emailOrUserName: string;
  password: string;
  clientId: string;
}

export interface IdentifyResponse {
  exists: boolean;
}

export interface LoginResponse {
  userId: number;
  email: string;
  userName: string;
  firstName: string;
  lastName: string;
  isConfirmed: boolean;
  isMfaActive: boolean;
  mfaChallengeId: string | null;
  requiresMfa: boolean;
  accessToken: string;
  refreshToken: string;
  expiresIn: number;
  tokenType: string;
}

export interface ApiResponse<T> {
  success: boolean;
  message: string | null;
  data: T;
  errors: Record<string, string[]> | null;
}

export interface User {
  userId: number;
  email: string;
  userName: string;
  firstName: string;
  lastName: string;
}
