import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';

import { environment } from '../../environments/environment';
import { ApiResponse } from '../models/auth.models';

export interface App {
  id: number;
  code: string;
  name: string;
  description: string;
  clientId: string;
  isConfidential: boolean;
  isActive: boolean;
  registrationDate: string;
}

@Injectable({ providedIn: 'root' })
export class ApplicationService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/Application`;

  getAll(): Observable<ApiResponse<App[]>> {
    return this.http.get<ApiResponse<App[] | { items: App[] }>>(this.apiUrl).pipe(
      map(res => ({
        ...res,
        data: Array.isArray(res.data) ? res.data : (res.data?.items ?? [])
      }))
    );
  }

  getPaged(page: number, pageSize: number, search?: string): Observable<ApiResponse<any>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    if (search) {
      params = params.set('search', search);
    }
    return this.http.get<ApiResponse<any>>(this.apiUrl, { params });
  }

  getById(id: number): Observable<ApiResponse<App>> {
    return this.http.get<ApiResponse<App>>(`${this.apiUrl}/${id}`);
  }

  create(data: Partial<App>): Observable<ApiResponse<App>> {
    return this.http.post<ApiResponse<App>>(this.apiUrl, data);
  }

  update(id: number, data: Partial<App>): Observable<ApiResponse<App>> {
    return this.http.put<ApiResponse<App>>(`${this.apiUrl}/${id}`, data);
  }

  delete(id: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/${id}`);
  }

  getRedirectUris(id: number): Observable<ApiResponse<any[]>> {
    return this.http.get<ApiResponse<any[]>>(`${this.apiUrl}/${id}/redirect-uris`);
  }

  addRedirectUri(id: number, data: any): Observable<ApiResponse<void>> {
    return this.http.post<ApiResponse<void>>(`${this.apiUrl}/${id}/redirect-uris`, data);
  }

  removeRedirectUri(id: number, uriId: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/${id}/redirect-uris/${uriId}`);
  }

  getScopes(id: number): Observable<ApiResponse<any[]>> {
    return this.http.get<ApiResponse<any[]>>(`${this.apiUrl}/${id}/scopes`);
  }
}
