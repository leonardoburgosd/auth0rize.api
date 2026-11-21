import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment';
import { ApiResponse } from '../models/auth.models';

export interface AiConfig {
  provider: string;
  baseUrl: string;
  model: string;
  isEnabled: boolean;
  apiKeySet: boolean;
  configured: boolean;
  source: string;
}

export interface AiConfigPayload {
  provider: string;
  baseUrl: string;
  apiKey?: string | null;
  model: string;
  isEnabled: boolean;
}

export interface AiTestResponse {
  success: boolean;
  message: string;
  reply?: string | null;
}

export interface AiModelInfo {
  id: string;
  name: string;
  free: boolean;
  contextLength?: number | null;
}

export interface AiModelsResponse {
  provider: string;
  baseUrl: string;
  models: AiModelInfo[];
}

export interface AiModelsPayload {
  provider: string;
  baseUrl: string;
  apiKey?: string | null;
}

@Injectable({ providedIn: 'root' })
export class AiConfigService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = environment.apiUrl;

  get(): Observable<ApiResponse<AiConfig>> {
    return this.http.get<ApiResponse<AiConfig>>(`${this.apiUrl}/aiconfig`);
  }

  save(payload: AiConfigPayload): Observable<ApiResponse<AiConfig>> {
    return this.http.put<ApiResponse<AiConfig>>(`${this.apiUrl}/aiconfig`, payload);
  }

  test(prompt: string): Observable<ApiResponse<AiTestResponse>> {
    return this.http.post<ApiResponse<AiTestResponse>>(`${this.apiUrl}/aiconfig/test`, { prompt });
  }

  listModels(payload: AiModelsPayload): Observable<ApiResponse<AiModelsResponse>> {
    return this.http.post<ApiResponse<AiModelsResponse>>(`${this.apiUrl}/aiconfig/models`, payload);
  }

  remove(): Observable<ApiResponse<unknown>> {
    return this.http.delete<ApiResponse<unknown>>(`${this.apiUrl}/aiconfig`);
  }
}
