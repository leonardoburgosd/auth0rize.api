import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment';
import { ApiResponse } from '../models/auth.models';

export interface SetupStatus {
  isInitialized: boolean;
  initializationDate?: string;
  systemOwnerId?: number;
  requireOwnerMfa: boolean;
  requireEmailConfirmation: boolean;
  hasActiveSuperadmin: boolean;
  hasPendingSuperadmin: boolean;
  smtpConfigured?: boolean;
  isDemo?: boolean;
}

export interface SetupInitializeData {
  ownerEmail: string;
  ownerUserName: string;
  ownerPassword: string;
  ownerConfirmPassword: string;
  ownerFirstName: string;
  ownerLastName: string;
}

export interface SetupInitializeResponse {
  message: string;
  confirmationLink?: string;
  requiresEmailConfirmation: boolean;
  mfaRequired: boolean;
  mfaSetupToken?: string;
  qrCodeUri?: string;
}

export interface SetupVerifyLinkResponse {
  message: string;
  mfaRequired: boolean;
  activated: boolean;
  mfaSetupToken?: string;
  qrCodeUri?: string;
}

@Injectable({ providedIn: 'root' })
export class SetupService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = environment.apiUrl;

  health(): Observable<{ status: string; timestamp: string }> {
    return this.http.get<{ status: string; timestamp: string }>(`${this.apiUrl}/health`);
  }

  getStatus(): Observable<ApiResponse<SetupStatus>> {
    return this.http.get<ApiResponse<SetupStatus>>(`${this.apiUrl}/setup/status`);
  }

  initialize(data: SetupInitializeData): Observable<ApiResponse<SetupInitializeResponse>> {
    return this.http.post<ApiResponse<SetupInitializeResponse>>(`${this.apiUrl}/setup/initialize`, data);
  }

  verifyLink(token: string): Observable<ApiResponse<SetupVerifyLinkResponse>> {
    return this.http.post<ApiResponse<SetupVerifyLinkResponse>>(`${this.apiUrl}/setup/verify-link`, { token });
  }

  confirmMfa(data: { mfaSetupToken: string; code: string }): Observable<ApiResponse<unknown>> {
    return this.http.post<ApiResponse<unknown>>(`${this.apiUrl}/setup/confirm-mfa`, data);
  }
}
