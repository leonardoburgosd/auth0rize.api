import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { ApiResponse } from '../models/auth.models';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';

export interface SystemUpdateCommit {
  sha: string;
  shortSha: string;
  message: string;
  authorName: string;
  committedAt: string | null;
}

export interface SystemUpdateFile {
  fileName: string;
  changeType: string;
  additions: number;
  deletions: number;
}

export type SystemUpdateStage =
  | 'Idle'
  | 'UpToDate'
  | 'Available'
  | 'Downloading'
  | 'Ready'
  | 'Applying'
  | 'Applied'
  | 'Failed';

export interface SystemUpdateStatus {
  enabled: boolean;
  repository: string;
  branch: string;
  currentVersion: string | null;
  latestVersion: string | null;
  updateAvailable: boolean;
  stage: SystemUpdateStage;
  latestCommit: SystemUpdateCommit | null;
  pendingCommits: number;
  pendingFiles: number;
  files: SystemUpdateFile[];
  commits: SystemUpdateCommit[];
  migrationsPending: boolean;
  migrations: string[];
  stagedSizeBytes: number | null;
  stagedFileCount: number;
  stagedPath: string | null;
  deploymentMode: string;
  instructions: string | null;
  error: string | null;
  checkedAt: string | null;
  appliedAt: string | null;
  canDownload: boolean;
  canApply: boolean;
}

export interface SystemUpdateApplyResult {
  started: boolean;
  stage: string;
  message: string;
  instructions: string | null;
}

/**
 * Aviso de nuevas versiones: consulta el estado al API, recuerda qué versión se
 * omitió y ejecuta la descarga y la actualización desde el panel.
 */
@Injectable({ providedIn: 'root' })
export class SystemUpdateService {
  private readonly http = inject(HttpClient);
  private readonly authService = inject(AuthService);
  private readonly apiUrl = `${environment.apiUrl}/Update`;
  private readonly POLL_MS = 5 * 60 * 1000;

  readonly status = signal<SystemUpdateStatus | null>(null);
  readonly busy = signal<'check' | 'download' | 'apply' | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly instructions = signal<string | null>(null);
  readonly dismissed = signal<string | null>(null);

  /** Hay una versión publicada más reciente que la instalada. */
  readonly hasUpdate = computed(() => {
    const status = this.status();
    return !!status && status.enabled && status.updateAvailable;
  });

  /** El aviso se oculta al omitir esa versión concreta. */
  readonly visible = computed(() => {
    const status = this.status();
    if (!status || !status.enabled || !status.updateAvailable) return false;
    return status.latestVersion !== this.dismissed();
  });

  private timer: ReturnType<typeof setInterval> | null = null;
  private started = false;

  start(): void {
    if (this.started || !this.authService.getToken() || !this.authService.isPanelUser()) return;

    this.started = true;
    this.dismissed.set(this.readDismissed());
    this.refresh(false);
    this.timer = setInterval(() => this.refresh(false), this.POLL_MS);
  }

  stop(): void {
    this.started = false;
    if (this.timer) {
      clearInterval(this.timer);
      this.timer = null;
    }
  }

  /** Recarga el estado; con `force` el API consulta GitHub en ese momento. */
  refresh(force: boolean): void {
    if (!this.authService.getToken() || !this.authService.isPanelUser()) return;

    let params = new HttpParams();
    if (force) params = params.set('refresh', 'true');

    this.http.get<ApiResponse<SystemUpdateStatus>>(`${this.apiUrl}/status`, { params }).subscribe({
      next: (res) => {
        if (res?.data) this.status.set(res.data);
      },
      error: () => {
        // Sin conexión con el API o sin permisos: el aviso simplemente no aparece.
      }
    });
  }

  /** Consulta GitHub de inmediato. */
  check(): void {
    if (this.busy()) return;

    this.busy.set('check');
    this.error.set(null);
    this.http.post<ApiResponse<SystemUpdateStatus>>(`${this.apiUrl}/check`, {}).subscribe({
      next: (res) => {
        if (res?.data) this.status.set(res.data);
        this.busy.set(null);
      },
      error: (err) => this.fail(err),
      complete: () => this.busy.set(null)
    });
  }

  /** Descarga el paquete completo de la nueva versión. */
  download(): void {
    if (this.busy()) return;

    this.busy.set('download');
    this.error.set(null);
    this.notice.set(null);
    this.instructions.set(null);

    this.http.post<ApiResponse<SystemUpdateStatus>>(`${this.apiUrl}/download`, {}).subscribe({
      next: (res) => {
        if (res?.data) this.status.set(res.data);
        this.busy.set(null);
        this.notice.set(res?.message ?? 'Actualización descargada.');
      },
      error: (err) => this.fail(err),
      complete: () => this.busy.set(null)
    });
  }

  /** Inicia la actualización con el modo configurado en el servidor. */
  apply(): void {
    if (this.busy()) return;

    this.busy.set('apply');
    this.error.set(null);
    this.notice.set(null);

    this.http.post<ApiResponse<SystemUpdateApplyResult>>(`${this.apiUrl}/apply`, {}).subscribe({
      next: (res) => {
        const data = res?.data;
        this.notice.set(data?.message ?? res?.message ?? null);
        this.instructions.set(data?.instructions ?? null);
        this.busy.set(null);
        // El servicio puede reiniciarse: se refresca el estado tras un momento.
        setTimeout(() => this.refresh(true), 15000);
      },
      error: (err) => this.fail(err),
      complete: () => this.busy.set(null)
    });
  }

  /** Descarta la descarga pendiente. */
  cancel(): void {
    if (this.busy()) return;

    this.busy.set('check');
    this.http.post<ApiResponse<SystemUpdateStatus>>(`${this.apiUrl}/cancel`, {}).subscribe({
      next: (res) => {
        if (res?.data) this.status.set(res.data);
        this.instructions.set(null);
        this.notice.set(null);
        this.busy.set(null);
      },
      error: (err) => this.fail(err),
      complete: () => this.busy.set(null)
    });
  }

  /** Oculta el aviso de esta versión hasta que se publique otra. */
  dismiss(): void {
    const latest = this.status()?.latestVersion ?? '';
    this.dismissed.set(latest);
    try {
      localStorage.setItem(this.dismissKey(), latest);
    } catch {
      // Almacenamiento no disponible: el aviso se oculta solo en esta sesión.
    }
  }

  private fail(err: unknown): void {
    const response = err as { error?: { message?: string } } | null;
    this.error.set(response?.error?.message ?? 'No se pudo completar la operación.');
    this.busy.set(null);
  }

  private dismissKey(): string {
    const userId = this.authService.currentUser()?.userId ?? 'anon';
    return `system_update_dismissed_${userId}`;
  }

  private readDismissed(): string | null {
    try {
      return localStorage.getItem(this.dismissKey());
    } catch {
      return null;
    }
  }
}
