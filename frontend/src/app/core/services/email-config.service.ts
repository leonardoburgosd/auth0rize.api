import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment';
import { ApiResponse } from '../models/auth.models';

export interface EmailConfig {
  provider: string;
  host: string;
  port: number;
  useSsl: boolean;
  username: string;
  fromAddress: string;
  fromName: string;
  passwordSet: boolean;
  apiKeySet: boolean;
  configured: boolean;
  source: string;
}

export interface EmailConfigPayload {
  provider: string;
  host: string;
  port: number;
  useSsl: boolean;
  username: string;
  password?: string | null;
  apiKey?: string | null;
  fromAddress: string;
  fromName: string;
}

export interface EmailTestResponse {
  success: boolean;
  message: string;
}

@Injectable({ providedIn: 'root' })
export class EmailConfigService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = environment.apiUrl;

  get(): Observable<ApiResponse<EmailConfig>> {
    return this.http.get<ApiResponse<EmailConfig>>(`${this.apiUrl}/emailconfig`);
  }

  save(payload: EmailConfigPayload): Observable<ApiResponse<EmailConfig>> {
    return this.http.put<ApiResponse<EmailConfig>>(`${this.apiUrl}/emailconfig`, payload);
  }

  test(to: string): Observable<ApiResponse<EmailTestResponse>> {
    return this.http.post<ApiResponse<EmailTestResponse>>(`${this.apiUrl}/emailconfig/test`, { to });
  }

  remove(): Observable<ApiResponse<unknown>> {
    return this.http.delete<ApiResponse<unknown>>(`${this.apiUrl}/emailconfig`);
  }
}
