import {
  Component,
  computed,
  inject,
  signal,
  OnInit,
  ChangeDetectionStrategy,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faClockRotateLeft,
  faMagnifyingGlass,
  faFilterCircleXmark,
  faChevronLeft,
  faChevronRight,
  faChevronDown,
  faXmark,
  faCircleCheck,
  faCircleXmark,
  faDesktop,
  faMobileScreenButton,
  faCircleQuestion,
  faArrowLeft,
  faEye,
  faArrowsRotate,
  faUser,
} from '@fortawesome/free-solid-svg-icons';
import { forkJoin, of } from 'rxjs';
import { catchError, take } from 'rxjs/operators';
import { AuditService, AuthEvent } from '../../../core/services/audit.service';
import { ApplicationService, App } from '../../../core/services/application.service';
import { DomainService, Domain } from '../../../core/services/domain.service';

interface StatCard {
  label: string;
  value: number;
  icon: any;
  classes: string;
}

@Component({
  selector: 'app-activity-list',
  standalone: true,
  imports: [CommonModule, RouterLink, FontAwesomeModule],
  templateUrl: './activity-list.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './activity-list.component.scss',
})
export class ActivityListComponent implements OnInit {
  private auditService = inject(AuditService);
  private applicationService = inject(ApplicationService);
  private domainService = inject(DomainService);
  private route = inject(ActivatedRoute);

  readonly faClockRotateLeft = faClockRotateLeft;
  readonly faMagnifyingGlass = faMagnifyingGlass;
  readonly faFilterCircleXmark = faFilterCircleXmark;
  readonly faChevronLeft = faChevronLeft;
  readonly faChevronRight = faChevronRight;
  readonly faChevronDown = faChevronDown;
  readonly faXmark = faXmark;
  readonly faCircleCheck = faCircleCheck;
  readonly faCircleXmark = faCircleXmark;
  readonly faDesktop = faDesktop;
  readonly faMobileScreenButton = faMobileScreenButton;
  readonly faCircleQuestion = faCircleQuestion;
  readonly faArrowLeft = faArrowLeft;
  readonly faEye = faEye;
  readonly faArrowsRotate = faArrowsRotate;
  readonly faUser = faUser;

  events = signal<AuthEvent[]>([]);
  loading = signal(false);
  selected = signal<AuthEvent | null>(null);

  applications = signal<App[]>([]);
  domains = signal<Domain[]>([]);

  sessionsOnly = signal(true);
  search = signal('');
  sourceFilter = signal('');
  eventTypeFilter = signal('');
  resultFilter = signal('');
  applicationFilter = signal('');
  domainFilter = signal('');
  startDate = signal('');
  endDate = signal('');

  currentPage = signal(1);
  pageSize = signal(15);
  totalItems = signal(0);
  totalPages = signal(0);

  stats = signal<{ total: number; platform: number; application: number; failed: number }>({
    total: 0,
    platform: 0,
    application: 0,
    failed: 0,
  });

  readonly sourceOptions = [
    { value: '', label: 'Todos los orígenes' },
    { value: 'PLATFORM', label: 'Plataforma de administración' },
    { value: 'APPLICATION', label: 'Aplicación integrada' },
    { value: 'UNKNOWN', label: 'Origen desconocido' },
  ];

  readonly eventTypeOptions = [
    { value: '', label: 'Todos los eventos' },
    { value: 'LOGIN_SUCCESS', label: 'Inicio de sesión exitoso' },
    { value: 'LOGIN_FAILED', label: 'Inicio de sesión fallido' },
    { value: 'LOGOUT', label: 'Cierre de sesión' },
    { value: 'MFA_CHALLENGE_SENT', label: 'Código 2FA enviado' },
    { value: 'MFA_CHALLENGE_VERIFIED', label: 'Código 2FA verificado' },
    { value: 'MFA_CHALLENGE_FAILED', label: 'Código 2FA fallido' },
    { value: 'PASSWORD_CHANGED', label: 'Contraseña cambiada' },
    { value: 'PASSWORD_RESET_REQUESTED', label: 'Restablecimiento solicitado' },
    { value: 'PASSWORD_RESET_COMPLETED', label: 'Restablecimiento completado' },
    { value: 'EMAIL_CONFIRMED', label: 'Correo confirmado' },
    { value: 'TOKEN_REFRESHED', label: 'Token renovado' },
    { value: 'TOKEN_REVOKED', label: 'Token revocado' },
    { value: 'SESSION_CREATED', label: 'Sesión creada' },
    { value: 'SESSION_EXPIRED', label: 'Sesión expirada' },
    { value: 'SESSION_REVOKED', label: 'Sesión revocada' },
    { value: 'ACCOUNT_LOCKED', label: 'Cuenta bloqueada' },
    { value: 'ACCOUNT_UNLOCKED', label: 'Cuenta desbloqueada' },
  ];

  readonly resultOptions = [
    { value: '', label: 'Todos los resultados' },
    { value: 'true', label: 'Exitoso' },
    { value: 'false', label: 'Fallido' },
  ];

  readonly recordTypeOptions = [
    { value: 'sessions', label: 'Solo inicios de sesión' },
    { value: 'all', label: 'Todos los eventos de autenticación' },
  ];

  readonly pageSizeOptions = [10, 15, 25, 50];

  readonly statCards = computed<StatCard[]>(() => {
    const s = this.stats();
    return [
      {
        label: 'Sesiones registradas',
        value: s.total,
        icon: this.faClockRotateLeft,
        classes: 'bg-slate-100 text-slate-600',
      },
      {
        label: 'Desde la plataforma',
        value: s.platform,
        icon: this.faDesktop,
        classes: 'bg-teal-50 text-teal-600',
      },
      {
        label: 'Desde aplicaciones',
        value: s.application,
        icon: this.faMobileScreenButton,
        classes: 'bg-indigo-50 text-indigo-600',
      },
      {
        label: 'Sesiones fallidas',
        value: s.failed,
        icon: this.faCircleXmark,
        classes: 'bg-red-50 text-red-500',
      },
    ];
  });

  hasFilters = computed(
    () =>
      !this.sessionsOnly() ||
      !!this.search() ||
      !!this.sourceFilter() ||
      !!this.eventTypeFilter() ||
      !!this.resultFilter() ||
      !!this.applicationFilter() ||
      !!this.domainFilter() ||
      !!this.startDate() ||
      !!this.endDate(),
  );

  ngOnInit(): void {
    this.loadCatalogs();
    this.loadEvents();
    this.loadStats();
    this.openFromQueryParam();
  }

  /** Abre el detalle de un evento cuando se llega desde una notificación (/activity?event=<id>). */
  private openFromQueryParam(): void {
    this.route.queryParamMap.pipe(take(1)).subscribe((params) => {
      const raw = params.get('event');
      if (!raw) return;
      const eventId = Number(raw);
      if (!Number.isFinite(eventId) || eventId <= 0) return;

      this.auditService.getAuthEvent(eventId).subscribe({
        next: (res) => {
          if (res.data) this.selected.set(res.data);
        },
        error: () => {},
      });
    });
  }

  private loadCatalogs(): void {
    this.applicationService.getAll().subscribe({
      next: (r) => this.applications.set(r.data ?? []),
      error: () => {},
    });

    this.domainService.getAll().subscribe({
      next: (r) => this.domains.set(r.data ?? []),
      error: () => {},
    });
  }

  loadEvents(): void {
    this.loading.set(true);
    this.auditService
      .getAuthEvents({
        page: this.currentPage(),
        pageSize: this.pageSize(),
        onlySessions: this.sessionsOnly(),
        search: this.search() || null,
        source: this.sourceFilter() || null,
        eventType: this.eventTypeFilter() || null,
        success: this.resultFilter() === '' ? null : this.resultFilter() === 'true',
        applicationId: this.applicationFilter() ? Number(this.applicationFilter()) : null,
        domainId: this.domainFilter() ? Number(this.domainFilter()) : null,
        startDate: this.toIsoStart(this.startDate()),
        endDate: this.toIsoEnd(this.endDate()),
      })
      .subscribe({
        next: (r) => {
          this.events.set(r.data?.items ?? []);
          this.totalItems.set(r.data?.totalItems ?? 0);
          this.totalPages.set(r.data?.totalPages ?? 0);
          this.loading.set(false);
        },
        error: () => {
          this.events.set([]);
          this.totalItems.set(0);
          this.totalPages.set(0);
          this.loading.set(false);
        },
      });
  }

  private loadStats(): void {
    forkJoin({
      total: this.auditService
        .getAuthEvents({ page: 1, pageSize: 1, onlySessions: true })
        .pipe(catchError(() => of(null))),
      platform: this.auditService
        .getAuthEvents({ page: 1, pageSize: 1, onlySessions: true, source: 'PLATFORM' })
        .pipe(catchError(() => of(null))),
      application: this.auditService
        .getAuthEvents({ page: 1, pageSize: 1, onlySessions: true, source: 'APPLICATION' })
        .pipe(catchError(() => of(null))),
      failed: this.auditService
        .getAuthEvents({ page: 1, pageSize: 1, onlySessions: true, success: false })
        .pipe(catchError(() => of(null))),
    }).subscribe((r) => {
      this.stats.set({
        total: r.total?.data?.totalItems ?? 0,
        platform: r.platform?.data?.totalItems ?? 0,
        application: r.application?.data?.totalItems ?? 0,
        failed: r.failed?.data?.totalItems ?? 0,
      });
    });
  }

  applyFilters(): void {
    this.currentPage.set(1);
    this.loadEvents();
  }

  clearFilters(): void {
    this.sessionsOnly.set(true);
    this.search.set('');
    this.sourceFilter.set('');
    this.eventTypeFilter.set('');
    this.resultFilter.set('');
    this.applicationFilter.set('');
    this.domainFilter.set('');
    this.startDate.set('');
    this.endDate.set('');
    this.currentPage.set(1);
    this.loadEvents();
  }

  onRecordTypeChange(value: string): void {
    this.sessionsOnly.set(value !== 'all');
    this.applyFilters();
  }

  onEventTypeChange(value: string): void {
    this.eventTypeFilter.set(value);
    // Los eventos que no son inicios de sesión solo aparecen al ampliar el historial.
    if (value && value !== 'LOGIN_SUCCESS' && value !== 'LOGIN_FAILED') {
      this.sessionsOnly.set(false);
    }
  }

  onPageSizeChange(value: string): void {
    const size = Number(value);
    if (!Number.isFinite(size) || size <= 0) return;
    this.pageSize.set(size);
    this.applyFilters();
  }

  refresh(): void {
    this.loadEvents();
    this.loadStats();
  }

  goToPage(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.currentPage()) return;
    this.currentPage.set(page);
    this.loadEvents();
  }

  openDetail(e: AuthEvent): void {
    this.selected.set(e);
  }

  closeDetail(): void {
    this.selected.set(null);
  }

  formatEventType(t: string): string {
    const text = (t || '').replace(/_/g, ' ').toLowerCase();
    return text.charAt(0).toUpperCase() + text.slice(1);
  }

  eventLabel(e: AuthEvent): string {
    const found = this.eventTypeOptions.find((o) => o.value === e.eventType);
    return found ? found.label : this.formatEventType(e.eventType);
  }

  formatDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    return (
      d.toLocaleDateString('es-ES', { day: '2-digit', month: 'short', year: 'numeric' }) +
      ' ' +
      d.toLocaleTimeString('es-ES', { hour: '2-digit', minute: '2-digit', second: '2-digit' })
    );
  }

  sourceLabel(e: AuthEvent): string {
    if (e.source === 'PLATFORM') return 'Plataforma';
    if (e.source === 'APPLICATION') return 'Aplicación';
    return 'Desconocido';
  }

  sourceClasses(e: AuthEvent): string {
    if (e.source === 'PLATFORM') return 'border-teal-200 bg-teal-50 text-teal-700';
    if (e.source === 'APPLICATION') return 'border-indigo-200 bg-indigo-50 text-indigo-700';
    return 'border-gray-200 bg-gray-100 text-gray-600';
  }

  sourceDescription(e: AuthEvent): string {
    if (e.source === 'PLATFORM') {
      return 'Inicio de sesión desde el dashboard administrativo de Auth0rize.';
    }
    if (e.source === 'APPLICATION') {
      return (
        `Inicio de sesión desde la aplicación integrada ${e.applicationName || ''}`.trim() + '.'
      );
    }
    return 'No fue posible identificar la aplicación desde la que se originó la autenticación.';
  }

  userLabel(e: AuthEvent): string {
    return e.userFullName || e.userName || e.userEmail || 'Usuario desconocido';
  }

  /** Interpreta el User-Agent para mostrar un detalle legible en la ficha del evento. */
  deviceInfo(userAgent: string): { browser: string; os: string; device: string } {
    const ua = userAgent || '';

    let browser = 'Desconocido';
    if (/Edg\//i.test(ua)) browser = 'Microsoft Edge';
    else if (/OPR\/|Opera/i.test(ua)) browser = 'Opera';
    else if (/CriOS/i.test(ua)) browser = 'Chrome (iOS)';
    else if (/FxiOS/i.test(ua)) browser = 'Firefox (iOS)';
    else if (/Firefox\//i.test(ua)) browser = 'Mozilla Firefox';
    else if (/Chrome\//i.test(ua)) browser = 'Google Chrome';
    else if (/Safari\//i.test(ua)) browser = 'Safari';
    else if (/PostmanRuntime/i.test(ua)) browser = 'Postman';
    else if (/curl\//i.test(ua)) browser = 'curl';

    let os = 'Desconocido';
    if (/Windows NT/i.test(ua)) os = 'Windows';
    else if (/Android/i.test(ua)) os = 'Android';
    else if (/iPhone|iPad|iPod/i.test(ua)) os = 'iOS';
    else if (/Mac OS X|Macintosh/i.test(ua)) os = 'macOS';
    else if (/Linux/i.test(ua)) os = 'Linux';

    let device = 'Escritorio';
    if (/iPad|Tablet/i.test(ua)) device = 'Tablet';
    else if (/Mobile|iPhone|iPod|Android/i.test(ua)) device = 'Móvil';

    return { browser, os, device };
  }

  private toIsoStart(value: string): string | null {
    return value ? new Date(`${value}T00:00:00`).toISOString() : null;
  }

  private toIsoEnd(value: string): string | null {
    return value ? new Date(`${value}T23:59:59.999`).toISOString() : null;
  }
}
