import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment';
import { ApiResponse } from '../models/auth.models';

@Injectable({ providedIn: 'root' })
export class AdminTransferService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/Transfer`;

  getPending(): Observable<ApiResponse<any[]>> {
    return this.http.get<ApiResponse<any[]>>(this.apiUrl);
  }

  requestTransfer(fromUserId: number, toUserId: number): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(this.apiUrl, { fromUserId, toUserId });
  }

  getById(id: string): Observable<ApiResponse<any>> {
    return this.http.get<ApiResponse<any>>(`${this.apiUrl}/${id}`);
  }

  confirmOwner(transferId: string): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.apiUrl}/${transferId}/confirm-owner`, {});
  }

  accept(transferId: string): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.apiUrl}/${transferId}/accept`, {});
  }

  complete(transferId: string): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.apiUrl}/${transferId}/complete`, {});
  }

  reject(transferId: string): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.apiUrl}/${transferId}/reject`, {});
  }

  cancel(transferId: string): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(`${this.apiUrl}/${transferId}/cancel`, {});
  }
}
