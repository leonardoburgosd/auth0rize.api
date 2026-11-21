import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';

import { Observable } from 'rxjs';

import { environment } from '../../environments/environment';
import { ApiResponse } from '../models/auth.models';

export interface UserApplication {
  applicationId: number;
  applicationName: string;
  clientId: string;
  accessLevel: string;
  isAdmin: boolean;
  isActive: boolean;
}

export interface User {
  id: number;
  userTypeId: number;
  email: string;
  userName: string;
  firstName: string;
  lastName: string;
  isActive: boolean;
  isConfirmed: boolean;
  isDoubleFactorActive: boolean;
  isSystemOwner: boolean;
  lastLoginDate: string | null;
  registrationDate: string;
  userTypeCode: string;
  userTypeName: string;
  applications?: UserApplication[];
}

@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/User`;

  getPaged(page: number, pageSize: number, search?: string, applicationId?: number): Observable<ApiResponse<any>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    if (search) {
      params = params.set('search', search);
    }
    if (applicationId) {
      params = params.set('applicationId', applicationId.toString());
    }
    return this.http.get<ApiResponse<any>>(this.apiUrl, { params });
  }

  getById(id: number): Observable<ApiResponse<User>> {
    return this.http.get<ApiResponse<User>>(`${this.apiUrl}/${id}`);
  }

  getApplications(userId: number): Observable<ApiResponse<UserApplication[]>> {
    return this.http.get<ApiResponse<UserApplication[]>>(`${this.apiUrl}/${userId}/applications`);
  }

  create(data: any): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(this.apiUrl, data);
  }

  update(id: number, data: any): Observable<ApiResponse<any>> {
    return this.http.put<ApiResponse<any>>(`${this.apiUrl}/${id}`, data);
  }

  delete(id: number): Observable<ApiResponse<any>> {
    return this.http.delete<ApiResponse<any>>(`${this.apiUrl}/${id}`);
  }

  enable(id: number): Observable<ApiResponse<any>> {
    return this.http.patch<ApiResponse<any>>(`${this.apiUrl}/${id}/enable`, {});
  }

  disable(id: number): Observable<ApiResponse<any>> {
    return this.http.patch<ApiResponse<any>>(`${this.apiUrl}/${id}/disable`, {});
  }

  assignDomain(data: any): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.apiUrl}/domains`, data);
  }

  removeDomain(userId: number, domainId: number): Observable<ApiResponse<any>> {
    return this.http.delete<ApiResponse<any>>(`${this.apiUrl}/${userId}/domains/${domainId}`);
  }

  assignCompany(data: any): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.apiUrl}/companies`, data);
  }

  removeCompany(userId: number, companyId: number): Observable<ApiResponse<any>> {
    return this.http.delete<ApiResponse<any>>(`${this.apiUrl}/${userId}/companies/${companyId}`);
  }

  assignApplication(data: any): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.apiUrl}/applications`, data);
  }

  removeApplication(userId: number, applicationId: number): Observable<ApiResponse<any>> {
    return this.http.delete<ApiResponse<any>>(`${this.apiUrl}/${userId}/applications/${applicationId}`);
  }
}
