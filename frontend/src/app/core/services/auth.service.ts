import { Injectable, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap, catchError, throwError } from 'rxjs';

import { environment } from '../../environments/environment';
import { LoginRequest, LoginResponse, IdentifyResponse, ApiResponse, User } from '../models/auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly apiUrl = environment.apiUrl;
  private readonly TOKEN_KEY = 'auth_token';
  private readonly REFRESH_TOKEN_KEY = 'refresh_token';
  private readonly USER_KEY = 'auth_user';
  private readonly LAST_USER_KEY = 'auth_last_user';

  currentUser = signal<User | null>(this.loadUser());
  isAuthenticated = computed(() => !!this.currentUser());

  constructor(private http: HttpClient, private router: Router) {}

  identify(emailOrUserName: string): Observable<ApiResponse<IdentifyResponse>> {
    return this.http.post<ApiResponse<IdentifyResponse>>(`${this.apiUrl}/auth/identify`, {
      emailOrUserName
    });
  }

  forgotPassword(email: string): Observable<ApiResponse<unknown>> {
    return this.http.post<ApiResponse<unknown>>(`${this.apiUrl}/auth/forgot-password`, {
      email,
      clientId: 'auth0rize-dashboard'
    });
  }

  changePassword(data: { currentPassword: string; newPassword: string; confirmPassword: string }): Observable<ApiResponse<unknown>> {
    return this.http.post<ApiResponse<unknown>>(`${this.apiUrl}/auth/change-password`, data);
  }

  updateCurrentUser(partial: Partial<User>): void {
    const current = this.currentUser();
    if (!current) return;
    const next: User = { ...current, ...partial };
    localStorage.setItem(this.USER_KEY, JSON.stringify(next));
    this.currentUser.set(next);
  }

  login(request: LoginRequest): Observable<ApiResponse<LoginResponse>> {
    return this.http.post<ApiResponse<LoginResponse>>(`${this.apiUrl}/auth/login`, request).pipe(
      tap(response => {
        if (response.success && response.data?.accessToken) {
          this.setSession(response.data);
        }
      })
    );
  }

  loginMfa(data: { challengeId: string; code: string; clientId: string }): Observable<ApiResponse<LoginResponse>> {
    return this.http.post<ApiResponse<LoginResponse>>(`${this.apiUrl}/auth/login/mfa`, data).pipe(
      tap(response => {
        if (response.success && response.data?.accessToken) {
          this.setSession(response.data);
        }
      })
    );
  }

  logout(): void {
    this.http.post(`${this.apiUrl}/auth/logout`, {}).subscribe({
      next: () => this.clearSession(),
      error: () => this.clearSession()
    });
  }

  refreshToken(): Observable<ApiResponse<LoginResponse>> {
    const refreshToken = this.getRefreshToken();
    if (!refreshToken) {
      this.clearSession();
      return throwError(() => new Error('No refresh token'));
    }
    return this.http.post<ApiResponse<LoginResponse>>(`${this.apiUrl}/auth/refresh-token`, {
      grantType: 'refresh_token',
      refreshToken: refreshToken,
      clientId: 'auth0rize-dashboard'
    }).pipe(
      tap(response => {
        if (response.success && response.data) {
          this.setSession(response.data);
        }
      }),
      catchError(err => {
        this.clearSession();
        return throwError(() => err);
      })
    );
  }

  private getCurrentSessionId(): string | null {
    const token = this.getToken();
    if (!token) return null;
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      const sessions = JSON.parse(sessionStorage.getItem('active_sessions') || '[]');
      return sessions[0]?.id || null;
    } catch {
      return null;
    }
  }

  /**
   * Parámetros OAuth presentes en la URL actual (si los hay).
   * Se conservan al navegar para no perder el contexto de la
   * aplicación origen durante el flujo de login SSO.
   */
  private readCurrentOAuthParams(): Record<string, string> {
    const out: Record<string, string> = {};
    try {
      const sp = new URLSearchParams(window.location.search);
      for (const key of ['client_id', 'redirect_uri', 'scope', 'state', 'code_challenge', 'code_challenge_method']) {
        const value = sp.get(key);
        if (value) out[key] = value;
      }
    } catch {
      // Ignorar: sin params se navega al login genérico.
    }
    return out;
  }

  private clearSession(): void {
    this.clearSessionData();
    this.router.navigate(['/login'], { queryParams: this.readCurrentOAuthParams() });
  }

  private clearSessionData(): void {
    localStorage.removeItem(this.TOKEN_KEY);
    localStorage.removeItem(this.REFRESH_TOKEN_KEY);
    localStorage.removeItem(this.USER_KEY);
    this.currentUser.set(null);
  }

  /**
   * Limpia la sesión expirada conservando el último usuario identificado para reautenticar.
   * Devuelve el usuario a mostrar en el login, o null si no hay contexto previo.
   */
  expireSession(): string | null {
    const lastUser = this.currentUser()?.email || this.currentUser()?.userName || this.getLastKnownUser();
    this.clearSessionData();
    if (lastUser) {
      try { localStorage.setItem(this.LAST_USER_KEY, lastUser); } catch {}
    }
    return lastUser;
  }

  /**
   * Sesión expirada o rechazada por el servidor: conserva el usuario para pedir solo la contraseña
   * (y el segundo factor si aplica) en lugar de obligar a identificar la cuenta de nuevo.
   */
  handleSessionExpired(): void {
    if (!this.getToken() && !this.currentUser()) return;
    const lastUser = this.expireSession();
    this.router.navigate(['/login'], {
      queryParams: { reason: 'session-expired', user: lastUser || null, ...this.readCurrentOAuthParams() }
    });
  }

  getLastKnownUser(): string | null {
    try { return localStorage.getItem(this.LAST_USER_KEY); } catch { return null; }
  }

  clearLastKnownUser(): void {
    try { localStorage.removeItem(this.LAST_USER_KEY); } catch {}
  }

  getToken(): string | null {
    return localStorage.getItem(this.TOKEN_KEY);
  }

  getRefreshToken(): string | null {
    return localStorage.getItem(this.REFRESH_TOKEN_KEY);
  }

  isLoggedIn(): boolean {
    const payload = this.getTokenPayload();
    if (!payload) return false;
    return payload.exp * 1000 > Date.now();
  }

  /** Indica si la sesión actual puede entrar al panel administrativo. */
  isPanelUser(): boolean {
    const payload = this.getTokenPayload();
    if (!payload) return false;
    if (payload.panel_access === 'true' || payload.panel_access === true) return true;
    const type = String(payload.user_type || '').toUpperCase();
    return type === 'ADMIN' || type === 'SUPERADMIN' || payload.is_system_owner === 'true';
  }

  isSuperAdmin(): boolean {
    const payload = this.getTokenPayload();
    if (!payload) return false;
    const type = String(payload.user_type || '').toUpperCase();
    return type === 'SUPERADMIN' || payload.is_system_owner === 'true';
  }

  /** Descarta la sesión sin navegar (útil al terminar un flujo SSO de otra aplicación). */
  discardSession(): void {
    localStorage.removeItem(this.TOKEN_KEY);
    localStorage.removeItem(this.REFRESH_TOKEN_KEY);
    localStorage.removeItem(this.USER_KEY);
    this.currentUser.set(null);
  }

  private getTokenPayload(): any | null {
    const token = this.getToken();
    if (!token) return null;
    try {
      return JSON.parse(atob(token.split('.')[1]));
    } catch {
      return null;
    }
  }

  private setSession(data: LoginResponse): void {
    localStorage.setItem(this.TOKEN_KEY, data.accessToken);
    localStorage.setItem(this.REFRESH_TOKEN_KEY, data.refreshToken);
    const user: User = {
      userId: data.userId,
      email: data.email,
      userName: data.userName,
      firstName: data.firstName,
      lastName: data.lastName
    };
    localStorage.setItem(this.USER_KEY, JSON.stringify(user));
    this.currentUser.set(user);
    try { localStorage.setItem(this.LAST_USER_KEY, data.email || data.userName); } catch {}
  }

  private loadUser(): User | null {
    try {
      const raw = localStorage.getItem(this.USER_KEY);
      if (!raw) return null;
      if (!this.isLoggedIn()) return null;
      return JSON.parse(raw);
    } catch {
      return null;
    }
  }
}
