import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment';
import { ApiResponse } from '../models/auth.models';

export type StorageProvider = 'local' | 's3' | 'azure' | 'nextcloud';

export interface StorageConfig {
  provider: StorageProvider;
  localPath: string;
  s3Bucket: string;
  s3Region: string;
  s3AccessKey: string;
  s3Endpoint: string;
  s3UsePathStyle: boolean;
  s3SecretSet: boolean;
  azureAccount: string;
  azureContainer: string;
  azureEndpoint: string;
  azureKeySet: boolean;
  nextcloudBaseUrl: string;
  nextcloudUsername: string;
  nextcloudFolder: string;
  nextcloudPasswordSet: boolean;
  isEnabled: boolean;
  configured: boolean;
  source: string;
}

export interface StorageConfigPayload {
  provider: StorageProvider;
  localPath: string;
  s3Bucket: string;
  s3Region: string;
  s3AccessKey: string;
  s3SecretKey?: string | null;
  s3Endpoint: string;
  s3UsePathStyle: boolean;
  azureAccount: string;
  azureContainer: string;
  azureKey?: string | null;
  azureEndpoint: string;
  nextcloudBaseUrl: string;
  nextcloudUsername: string;
  nextcloudPassword?: string | null;
  nextcloudFolder: string;
  isEnabled: boolean;
}

@Injectable({ providedIn: 'root' })
export class StorageConfigService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = environment.apiUrl;

  get(): Observable<ApiResponse<StorageConfig>> {
    return this.http.get<ApiResponse<StorageConfig>>(`${this.apiUrl}/storageconfig`);
  }

  save(payload: StorageConfigPayload): Observable<ApiResponse<StorageConfig>> {
    return this.http.put<ApiResponse<StorageConfig>>(`${this.apiUrl}/storageconfig`, payload);
  }

  remove(): Observable<ApiResponse<unknown>> {
    return this.http.delete<ApiResponse<unknown>>(`${this.apiUrl}/storageconfig`);
  }
}
