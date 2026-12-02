import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment';
import { ApiResponse } from '../models/auth.models';

export type AuthEventSource = 'PLATFORM' | 'APPLICATION' | 'UNKNOWN';

export interface AuthEvent {
  id: number;
  userId: number | null;
  applicationId: number | null;
  domainId: number | null;
  companyId: number | null;
  eventType: string;
  success: boolean;
  ipAddress: string;
  userAgent: string;
  failureReason: string | null;
  registrationDate: string;
  userEmail: string;
  userName: string;
  userFullName: string;
  applicationName: string;
  applicationClientId: string;
  domainName: string;
  companyName: string;
  source: AuthEventSource;
}

export interface AuthEventPage {
  items: AuthEvent[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

export interface ChartPoint {
  date: string;
  count: number;
}

export interface DashboardActivityStats {
  sessionsByDay: ChartPoint[];
  sessionsByMonth: ChartPoint[];
  usersByMonth: ChartPoint[];
}

export interface AuthEventFilters {
  page?: number;
  pageSize?: number;
  source?: string | null;
  eventType?: string | null;
  success?: boolean | null;
  search?: string | null;
  onlySessions?: boolean;
  startDate?: string | null;
  endDate?: string | null;
  applicationId?: number | null;
  domainId?: number | null;
  userId?: number | null;
}

@Injectable({ providedIn: 'root' })
export class AuditService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/Audit`;

  getAuthEvents(filters: AuthEventFilters = {}): Observable<ApiResponse<AuthEventPage>> {
    let params = new HttpParams()
      .set('page', (filters.page ?? 1).toString())
      .set('pageSize', (filters.pageSize ?? 20).toString());

    if (filters.onlySessions) params = params.set('onlySessions', 'true');
    if (filters.source) params = params.set('source', filters.source);
    if (filters.eventType) params = params.set('eventType', filters.eventType);
    if (filters.success != null) params = params.set('success', filters.success.toString());
    if (filters.search) params = params.set('search', filters.search);
    if (filters.startDate) params = params.set('startDate', filters.startDate);
    if (filters.endDate) params = params.set('endDate', filters.endDate);
    if (filters.applicationId != null) params = params.set('applicationId', filters.applicationId.toString());
    if (filters.domainId != null) params = params.set('domainId', filters.domainId.toString());
    if (filters.userId != null) params = params.set('userId', filters.userId.toString());

    return this.http.get<ApiResponse<AuthEventPage>>(`${this.apiUrl}/authentication`, { params });
  }

  getAuthEvent(id: number): Observable<ApiResponse<AuthEvent>> {
    return this.http.get<ApiResponse<AuthEvent>>(`${this.apiUrl}/authentication/${id}`);
  }

  getDashboardStats(): Observable<ApiResponse<DashboardActivityStats>> {
    return this.http.get<ApiResponse<DashboardActivityStats>>(`${this.apiUrl}/authentication/dashboard`);
  }
}
