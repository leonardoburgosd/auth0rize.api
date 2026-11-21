import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';

import { environment } from '../../environments/environment';
import { ApiResponse } from '../models/auth.models';

export interface Domain {
  id: number;
  code: string;
  name: string;
  description: string;
  emailDomain: string;
  logoUrl?: string | null;
  isActive: boolean;
  registrationDate: string;
}

@Injectable({ providedIn: 'root' })
export class DomainService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/Domain`;

  getAll(): Observable<ApiResponse<Domain[]>> {
    return this.http.get<ApiResponse<Domain[] | { items: Domain[] }>>(this.apiUrl).pipe(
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

  getById(id: number): Observable<ApiResponse<Domain>> {
    return this.http.get<ApiResponse<Domain>>(`${this.apiUrl}/${id}`);
  }

  create(data: Partial<Domain>): Observable<ApiResponse<Domain>> {
    return this.http.post<ApiResponse<Domain>>(this.apiUrl, data);
  }

  update(id: number, data: Partial<Domain>): Observable<ApiResponse<Domain>> {
    return this.http.put<ApiResponse<Domain>>(`${this.apiUrl}/${id}`, data);
  }

  delete(id: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/${id}`);
  }
}
