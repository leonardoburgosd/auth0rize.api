import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import { AuthService } from './auth.service';
import { environment } from '../../environments/environment';

export type LoginNotificationSource = 'PLATFORM' | 'APPLICATION' | 'UNKNOWN';

export interface LoginNotification {
  id: number;
  eventType: string;
  userId: number | null;
  userName: string;
  userEmail: string;
  userFullName: string;
  userTypeCode: string;
  applicationName: string;
  applicationClientId: string;
  domainName: string;
  companyName: string;
  ipAddress: string;
  registrationDate: string;
  source: LoginNotificationSource;
}

interface LoginNotificationList {
  items: LoginNotification[];
  unreadCount: number;
  totalCount: number;
}

export interface LoginNotificationPage {
  items: LoginNotification[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

/**
 * Notificaciones de inicio de sesión: carga los últimos ingresos, se suscribe al
 * stream SSE del API y cae a sondeo periódico si el stream no está disponible.
 */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly http = inject(HttpClient);
  private readonly authService = inject(AuthService);
  private readonly apiUrl = `${environment.apiUrl}/Notification`;
  private readonly MAX_ITEMS = 15;
  private readonly POLL_MS = 20000;
  private readonly RECONNECT_MS = 15000;

  readonly items = signal<LoginNotification[]>([]);
  readonly unreadCount = signal(0);
  /** Umbral de lectura persistido; los ingresos posteriores a este instante se consideran no vistos. */
  readonly lastSeen = signal<string | null>(null);

  /** Texto del globo rojo: vacío sin notificaciones nuevas, tope de 99 y "+99" por encima. */
  readonly badgeLabel = computed(() => {
    const count = this.unreadCount();
    if (count <= 0) return '';
    return count > 99 ? '+99' : count.toString();
  });

  private eventSource: EventSource | null = null;
  private pollTimer: ReturnType<typeof setInterval> | null = null;
  private reconnectTimer: ReturnType<typeof setTimeout> | null = null;
  private started = false;
  private initialLoadDone = false;

  start(): void {
    // El API acota los ingresos al alcance del usuario (todo o sus dominios).
    if (this.started || !this.authService.getToken() || !this.authService.isPanelUser()) return;
    this.started = true;
    this.ensureLastSeen();
    this.load();
    this.connect();
  }

  stop(): void {
    this.started = false;
    this.closeStream();
    this.stopPolling();
    if (this.reconnectTimer) {
      clearTimeout(this.reconnectTimer);
      this.reconnectTimer = null;
    }
  }

  /** Recarga la lista y el conteo sin leer (usado también por el sondeo de respaldo). */
  load(): void {
    if (!this.authService.getToken() || !this.authService.isPanelUser()) return;

    let params = new HttpParams().set('limit', this.MAX_ITEMS.toString());
    const since = this.getLastSeen();
    if (since) params = params.set('since', since);

    this.http
      .get<ApiResponse<LoginNotificationList>>(`${this.apiUrl}/logins`, { params })
      .subscribe({
        next: (res) => {
          if (!res?.data) return;
          this.items.set((res.data.items ?? []).slice(0, this.MAX_ITEMS));
          this.unreadCount.set(res.data.unreadCount ?? 0);
          // Tras un redespliegue/resembrado los eventos nuevos tienen fechas recientes y el
          // "último visto" guardado queda obsoleto, marcando todo como no leído. Si el usuario
          // ya había visto notificaciones antes (hay "último visto" guardado) y ahora resultan
          // todas no leídas, se marcan como leídas automáticamente para no spamear el badge.
          if (!this.initialLoadDone) {
            this.initialLoadDone = true;
            const stored = this.getLastSeen();
            const unread = res.data.unreadCount ?? 0;
            const total = res.data.totalCount ?? 0;
            if (stored && unread > 0 && total > 0 && unread === total) {
              this.markAllRead();
            }
          }
        },
        error: () => {}
      });
  }

  /** Historial completo paginado para la página de Notificaciones. */
  getAll(page = 1, pageSize = 20): Observable<ApiResponse<LoginNotificationPage>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    return this.http.get<ApiResponse<LoginNotificationPage>>(`${this.apiUrl}/logins/all`, { params });
  }

  /** Marca como leídas todas las notificaciones: el globo desaparece hasta el próximo ingreso. */
  markAllRead(): void {
    const newest = this.items()[0]?.registrationDate;
    const seen = newest ? new Date(newest).toISOString() : new Date().toISOString();
    this.setLastSeen(seen);
    this.unreadCount.set(0);
  }

  /** Indica si el ingreso es posterior al último visto. */
  isUnread(notification: LoginNotification): boolean {
    const seen = this.lastSeen();
    if (!seen) return false;
    const seenMs = Date.parse(seen);
    const itemMs = Date.parse(notification.registrationDate);
    if (!Number.isFinite(seenMs) || !Number.isFinite(itemMs)) return false;
    return itemMs > seenMs;
  }

  private connect(): void {
    const token = this.authService.getToken();
    if (!token) return;

    this.closeStream();

    // EventSource no admite cabeceras: el token viaja en la query del stream.
    const source = new EventSource(
      `${this.apiUrl}/logins/stream?access_token=${encodeURIComponent(token)}`
    );
    this.eventSource = source;

    source.addEventListener('login', (event: MessageEvent) => {
      try {
        this.push(JSON.parse(event.data) as LoginNotification);
      } catch {
        // Evento malformado: se ignora.
      }
    });

    source.onerror = () => {
      // Stream caído (proxy/red): se sondea el API mientras se reintenta la conexión.
      this.closeStream();
      this.startPolling();
      this.scheduleReconnect();
    };
  }

  private scheduleReconnect(): void {
    if (this.reconnectTimer) return;
    this.reconnectTimer = setTimeout(() => {
      this.reconnectTimer = null;
      if (this.started) this.connect();
    }, this.RECONNECT_MS);
  }

  private closeStream(): void {
    this.eventSource?.close();
    this.eventSource = null;
  }

  private startPolling(): void {
    if (this.pollTimer) return;
    this.pollTimer = setInterval(() => this.load(), this.POLL_MS);
  }

  private stopPolling(): void {
    if (!this.pollTimer) return;
    clearInterval(this.pollTimer);
    this.pollTimer = null;
  }

  private push(notification: LoginNotification): void {
    const current = this.items();
    if (current.some((item) => item.id === notification.id)) return;

    this.items.set([notification, ...current].slice(0, this.MAX_ITEMS));
    this.unreadCount.update((count) => count + 1);
  }

  private lastSeenKey(): string {
    const userId = this.authService.currentUser()?.userId ?? 'anon';
    return `login_notifications_seen_${userId}`;
  }

  private getLastSeen(): string | null {
    try {
      return localStorage.getItem(this.lastSeenKey());
    } catch {
      return null;
    }
  }

  private setLastSeen(value: string): void {
    this.lastSeen.set(value);
    try {
      localStorage.setItem(this.lastSeenKey(), value);
    } catch {
      // Almacenamiento no disponible: el conteo solo vive en memoria.
    }
  }

  private ensureLastSeen(): void {
    const stored = this.getLastSeen();
    if (stored) {
      this.lastSeen.set(stored);
      return;
    }
    this.setLastSeen(new Date().toISOString());
  }
}
