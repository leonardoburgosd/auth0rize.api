import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment';
import { ApiResponse } from '../models/auth.models';

export interface SsoPage {
  id: number;
  domainId: number;
  code: string;
  name: string;
  pageType: string;
  domainName?: string;
  domainLogoUrl?: string | null;
  isActive: boolean;
  registrationDate: string;
}

export interface SsoTemplate {
  id: number;
  ssoPageId: number;
  parentTemplateId: number | null;
  name: string;
  version: number;
  htmlTemplate: string;
  cssTemplate: string;
  isDefault: boolean;
  isActive: boolean;
  registrationDate: string;
}

export interface CreateSsoPageRequest {
  domainId: number;
  code: string;
  name: string;
  pageType: string;
  isActive?: boolean;
}

export interface CreateSsoTemplateRequest {
  ssoPageId: number;
  parentTemplateId?: number | null;
  name: string;
  htmlTemplate: string;
  cssTemplate?: string;
  isDefault?: boolean;
  isActive?: boolean;
}

export interface UpdateSsoTemplateRequest {
  name: string;
  htmlTemplate: string;
  cssTemplate?: string;
  isDefault?: boolean;
  isActive?: boolean;
}

@Injectable({ providedIn: 'root' })
export class SsoService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/Sso`;

  getPagesByDomain(domainId: number): Observable<ApiResponse<SsoPage[]>> {
    return this.http.get<ApiResponse<SsoPage[]>>(`${this.apiUrl}/pages/domain/${domainId}`);
  }

  getPortalUrl(): Observable<ApiResponse<{ portalBaseUrl: string }>> {
    return this.http.get<ApiResponse<{ portalBaseUrl: string }>>(`${this.apiUrl}/portal-url`);
  }

  getPage(id: number): Observable<ApiResponse<SsoPage>> {
    return this.http.get<ApiResponse<SsoPage>>(`${this.apiUrl}/pages/${id}`);
  }

  createPage(data: CreateSsoPageRequest): Observable<ApiResponse<SsoPage>> {
    return this.http.post<ApiResponse<SsoPage>>(`${this.apiUrl}/pages`, data);
  }

  deletePage(id: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/pages/${id}`);
  }

  getTemplatesByPage(ssoPageId: number): Observable<ApiResponse<SsoTemplate[]>> {
    const params = new HttpParams().set('ssoPageId', ssoPageId.toString());
    return this.http.get<ApiResponse<SsoTemplate[]>>(`${this.apiUrl}/templates`, { params });
  }

  getTemplate(id: number): Observable<ApiResponse<SsoTemplate>> {
    return this.http.get<ApiResponse<SsoTemplate>>(`${this.apiUrl}/templates/${id}`);
  }

  createTemplate(data: CreateSsoTemplateRequest): Observable<ApiResponse<SsoTemplate>> {
    return this.http.post<ApiResponse<SsoTemplate>>(`${this.apiUrl}/templates`, data);
  }

  updateTemplate(id: number, data: UpdateSsoTemplateRequest): Observable<ApiResponse<SsoTemplate>> {
    return this.http.put<ApiResponse<SsoTemplate>>(`${this.apiUrl}/templates/${id}`, data);
  }

  deleteTemplate(id: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/templates/${id}`);
  }
}
