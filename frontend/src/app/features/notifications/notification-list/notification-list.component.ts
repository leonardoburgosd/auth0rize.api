import { Component, OnInit, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faArrowLeft,
  faArrowsRotate,
  faBell,
  faChevronLeft,
  faChevronRight,
  faDesktop,
  faEye,
  faMobileScreenButton,
  faRightToBracket,
  faRightFromBracket,
  faTriangleExclamation,
} from '@fortawesome/free-solid-svg-icons';
import {
  LoginNotification,
  NotificationService,
} from '../../../core/services/notification.service';

@Component({
  selector: 'app-notification-list',
  standalone: true,
  imports: [CommonModule, RouterLink, FontAwesomeModule],
  templateUrl: './notification-list.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './notification-list.component.scss',
})
export class NotificationListComponent implements OnInit {
  private notificationService = inject(NotificationService);
  private router = inject(Router);

  readonly faArrowLeft = faArrowLeft;
  readonly faArrowsRotate = faArrowsRotate;
  readonly faBell = faBell;
  readonly faChevronLeft = faChevronLeft;
  readonly faChevronRight = faChevronRight;
  readonly faDesktop = faDesktop;
  readonly faMobileScreenButton = faMobileScreenButton;
  readonly faRightToBracket = faRightToBracket;
  readonly faRightFromBracket = faRightFromBracket;
  readonly faTriangleExclamation = faTriangleExclamation;
  readonly faEye = faEye;

  readonly pageSizeOptions = [10, 20, 50];

  items = signal<LoginNotification[]>([]);
  unseenIds = signal<Set<number>>(new Set());
  loading = signal(false);
  page = signal(1);
  pageSize = signal(20);
  totalItems = signal(0);
  totalPages = signal(0);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.notificationService.getAll(this.page(), this.pageSize()).subscribe({
      next: (res) => {
        this.items.set(res.data?.items ?? []);
        this.totalItems.set(res.data?.totalItems ?? 0);
        this.totalPages.set(res.data?.totalPages ?? 0);
        this.loading.set(false);
        // Los ingresos que aún no se habían visto se resaltan antes de marcarlos como vistos.
        const unseen = new Set(
          (res.data?.items ?? [])
            .filter((n) => this.notificationService.isUnread(n))
            .map((n) => n.id),
        );
        this.unseenIds.set(unseen);
        // Al entrar en el historial los ingresos quedan vistos y el globo de la campanita se oculta.
        this.notificationService.markAllRead();
      },
      error: () => {
        this.items.set([]);
        this.totalItems.set(0);
        this.totalPages.set(0);
        this.loading.set(false);
      },
    });
  }

  refresh(): void {
    this.notificationService.load();
    this.load();
  }

  goToPage(page: number): void {
    if (page < 1 || page === this.page() || (this.totalPages() > 0 && page > this.totalPages()))
      return;
    this.page.set(page);
    this.load();
  }

  onPageSizeChange(value: string): void {
    const size = Number(value);
    if (!Number.isFinite(size) || size <= 0) return;
    this.pageSize.set(size);
    this.page.set(1);
    this.load();
  }

  openEvent(notification: LoginNotification): void {
    this.router.navigate(['/activity'], { queryParams: { event: notification.id } });
  }

  title(notification: LoginNotification): string {
    return (
      notification.userFullName || notification.userName || notification.userEmail || 'Usuario'
    );
  }

  subtitle(notification: LoginNotification): string {
    const action =
      notification.eventType === 'LOGOUT'
        ? 'Cerró sesión'
        : notification.eventType === 'LOGIN_FAILED'
          ? 'Intento fallido de inicio de sesión'
          : 'Inició sesión';
    return `${action} · ${this.userTypeLabel(notification.userTypeCode)} · ${this.sourceLabel(notification)}`;
  }

  origin(notification: LoginNotification): string {
    if (notification.source === 'PLATFORM') return 'Auth0rize Dashboard';
    return notification.applicationName || 'Aplicación no identificada';
  }

  sourceLabel(notification: LoginNotification): string {
    if (notification.source === 'PLATFORM') return 'Plataforma';
    if (notification.source === 'APPLICATION') return 'Aplicación';
    return 'Origen desconocido';
  }

  sourceClasses(notification: LoginNotification): string {
    if (notification.source === 'PLATFORM') return 'border-teal-200 bg-teal-50 text-teal-700';
    if (notification.source === 'APPLICATION')
      return 'border-indigo-200 bg-indigo-50 text-indigo-700';
    return 'border-gray-200 bg-gray-100 text-gray-600';
  }

  userTypeLabel(code: string): string {
    const type = (code || '').toUpperCase();
    if (type === 'SUPERADMIN') return 'Superadministrador';
    if (type === 'ADMIN') return 'Administrador';
    return 'Usuario';
  }

  formatDate(iso: string): string {
    if (!iso) return '—';
    const date = new Date(iso);
    return (
      date.toLocaleDateString('es-ES', { day: '2-digit', month: 'short', year: 'numeric' }) +
      ' ' +
      date.toLocaleTimeString('es-ES', { hour: '2-digit', minute: '2-digit' })
    );
  }
}
