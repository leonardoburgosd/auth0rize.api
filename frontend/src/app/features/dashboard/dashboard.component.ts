import {
  Component,
  computed,
  inject,
  signal,
  OnInit,
  ChangeDetectionStrategy,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faUsers,
  faGlobe,
  faCircleCheck,
  faCircleXmark,
  faTriangleExclamation,
  faShieldHalved,
  faXmark,
  faChartLine,
  faChevronRight,
  faClockRotateLeft,
  faDesktop,
  faMobileScreenButton,
  faCircleQuestion,
} from '@fortawesome/free-solid-svg-icons';
import { AuthService } from '../../core/services/auth.service';
import { UserService } from '../../core/services/user.service';
import { DomainService } from '../../core/services/domain.service';
import { MfaService } from '../../core/services/mfa.service';
import { AuditService, AuthEvent, ChartPoint } from '../../core/services/audit.service';

interface BarStat {
  label: string;
  value: number;
}

interface LineDot {
  cx: number;
  cy: number;
}

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, FontAwesomeModule, RouterLink],
  templateUrl: './dashboard.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './dashboard.component.scss',
})
export class DashboardComponent implements OnInit {
  private authService = inject(AuthService);
  private userService = inject(UserService);
  private domainService = inject(DomainService);
  private mfaService = inject(MfaService);
  private auditService = inject(AuditService);
  private router = inject(Router);

  readonly faUsers = faUsers;
  readonly faGlobe = faGlobe;
  readonly faCircleCheck = faCircleCheck;
  readonly faCircleXmark = faCircleXmark;
  readonly faTriangleExclamation = faTriangleExclamation;
  readonly faShieldHalved = faShieldHalved;
  readonly faXmark = faXmark;
  readonly faChartLine = faChartLine;
  readonly faChevronRight = faChevronRight;
  readonly faClockRotateLeft = faClockRotateLeft;
  readonly faDesktop = faDesktop;
  readonly faMobileScreenButton = faMobileScreenButton;
  readonly faCircleQuestionIcon = faCircleQuestion;

  user = computed(() => this.authService.currentUser());

  totalUsers = signal(0);
  totalDomains = signal(0);
  successSessions = signal(0);
  failedSessions = signal(0);
  recentEvents = signal<AuthEvent[]>([]);
  mfaEnabled = signal(false);
  bannerDismissed = signal(false);
  showBanner = computed(() => !this.mfaEnabled() && !this.bannerDismissed());

  barTicks = signal<number[]>([]);
  barMax = signal(5);
  sessionBars = signal<BarStat[]>([]);

  lineLabels = signal<string[]>([]);
  lineMax = signal(5);
  lineYTicks = signal<number[]>([]);
  linePoints = signal('');
  lineArea = signal('');
  lineDots = signal<LineDot[]>([]);
  lineXPositions = signal<number[]>([]);
  lineTickY = signal<number[]>([]);

  private static readonly weekdayShort = ['Dom', 'Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb'];
  private static readonly monthShort = [
    'Ene',
    'Feb',
    'Mar',
    'Abr',
    'May',
    'Jun',
    'Jul',
    'Ago',
    'Sep',
    'Oct',
    'Nov',
    'Dic',
  ];

  /**
   * Las fechas llegan como ISO en UTC (00:00Z). Se leen por partes para evitar que
   * la zona horaria local desplace el día o el mes de la etiqueta.
   */
  private static chartDate(iso: string): { year: number; month: number; day: number } {
    return {
      year: Number(iso.slice(0, 4)),
      month: Number(iso.slice(5, 7)) - 1,
      day: Number(iso.slice(8, 10)),
    };
  }

  private static weekdayOf(iso: string): string {
    const { year, month, day } = DashboardComponent.chartDate(iso);
    return DashboardComponent.weekdayShort[new Date(Date.UTC(year, month, day)).getUTCDay()];
  }

  private static monthOf(iso: string): string {
    return DashboardComponent.monthShort[DashboardComponent.chartDate(iso).month];
  }

  ngOnInit(): void {
    this.loadStats();
  }

  private computeLineChart(values: number[], max: number, ticks: number[]): void {
    if (!values.length) {
      this.linePoints.set('');
      this.lineArea.set('');
      this.lineDots.set([]);
      this.lineXPositions.set([]);
      this.lineTickY.set([]);
      return;
    }

    const left = 40;
    const right = 500;
    const top = 10;
    const height = 180;
    const bottom = top + height;
    const n = values.length;

    const xs = values.map((_, i) => left + (i * (right - left)) / Math.max(1, n - 1));
    const ys = values.map((v) => top + ((max - v) / max) * height);

    this.lineXPositions.set(xs);
    this.lineDots.set(xs.map((cx, i) => ({ cx, cy: ys[i] })));
    this.linePoints.set(xs.map((x, i) => `${x},${ys[i]}`).join(' '));
    this.lineArea.set(
      `M${xs[0]},${ys[0]} ` +
        xs
          .slice(1)
          .map((x, i) => `L${x},${ys[i + 1]}`)
          .join(' ') +
        ` L${xs[n - 1]},${bottom} L${xs[0]},${bottom} Z`,
    );
    this.lineTickY.set(ticks.map((t) => top + ((max - t) / max) * height));
  }

  private niceTicks(values: number[]): { max: number; ticks: number[] } {
    const maxValue = Math.max(0, ...values);
    if (maxValue <= 0) return { max: 5, ticks: [5, 4, 3, 2, 1, 0] };
    const step = Math.max(1, Math.ceil(maxValue / 5));
    const max = step * 5;
    return { max, ticks: [5, 4, 3, 2, 1, 0].map((i) => i * step) };
  }

  private applyBars(points: ChartPoint[]): void {
    const bars: BarStat[] = points.map((p) => ({
      label: DashboardComponent.weekdayOf(p.date),
      value: p.count,
    }));
    const { max, ticks } = this.niceTicks(bars.map((b) => b.value));
    this.sessionBars.set(bars);
    this.barMax.set(max);
    this.barTicks.set(ticks);
  }

  private applyLine(points: ChartPoint[]): void {
    const values = points.map((p) => p.count);
    const labels = points.map((p) => DashboardComponent.monthOf(p.date));
    const { max, ticks } = this.niceTicks(values);
    this.lineLabels.set(labels);
    this.lineMax.set(max);
    this.lineYTicks.set(values.length ? ticks : []);
    this.computeLineChart(values, max, ticks);
  }

  private loadStats(): void {
    const u = this.user();
    if (u) {
      this.mfaService.getStatus(u.userId).subscribe({
        next: (r) => {
          if (r.success && r.data) {
            this.mfaEnabled.set(!!r.data.isVerified);
          }
        },
        error: () => {},
      });
    }

    this.userService.getPaged(1, 1).subscribe({
      next: (r) => {
        const t = r.data?.totalItems;
        if (t != null) this.totalUsers.set(t);
      },
      error: () => {},
    });

    this.domainService.getPaged(1, 1).subscribe({
      next: (r) => {
        const t = r.data?.totalItems;
        if (t != null) this.totalDomains.set(t);
      },
      error: () => {},
    });

    this.auditService.getAuthEvents({ page: 1, pageSize: 10, onlySessions: true }).subscribe({
      next: (r) => {
        this.recentEvents.set(r.data?.items ?? []);
      },
      error: () => {},
    });

    this.auditService
      .getAuthEvents({ page: 1, pageSize: 1, onlySessions: true, success: true })
      .subscribe({
        next: (r) => this.successSessions.set(r.data?.totalItems ?? 0),
        error: () => {},
      });

    this.auditService
      .getAuthEvents({ page: 1, pageSize: 1, onlySessions: true, success: false })
      .subscribe({
        next: (r) => this.failedSessions.set(r.data?.totalItems ?? 0),
        error: () => {},
      });

    this.auditService.getDashboardStats().subscribe({
      next: (r) => {
        const stats = r.data;
        if (!stats) return;
        this.applyBars(stats.sessionsByDay ?? []);
        this.applyLine(stats.usersByMonth ?? []);
      },
      error: () => {},
    });
  }

  dismissBanner(): void {
    this.bannerDismissed.set(true);
  }

  activateMfa(): void {
    this.router.navigate(['/profile']);
  }

  logout(): void {
    this.authService.logout();
  }

  formatEventType(t: string): string {
    const text = t.replace(/_/g, ' ').toLowerCase();
    return text.charAt(0).toUpperCase() + text.slice(1);
  }

  private static readonly eventLabels: Record<string, string> = {
    LOGIN_SUCCESS: 'Inicio de sesión exitoso',
    LOGIN_FAILED: 'Inicio de sesión fallido',
    LOGOUT: 'Cierre de sesión',
    MFA_CHALLENGE_SENT: 'Código 2FA enviado',
    MFA_CHALLENGE_VERIFIED: 'Código 2FA verificado',
    MFA_CHALLENGE_FAILED: 'Código 2FA fallido',
    PASSWORD_CHANGED: 'Contraseña cambiada',
    PASSWORD_RESET_REQUESTED: 'Restablecimiento solicitado',
    PASSWORD_RESET_COMPLETED: 'Restablecimiento completado',
    EMAIL_CONFIRMED: 'Correo confirmado',
    TOKEN_REFRESHED: 'Token renovado',
    TOKEN_REVOKED: 'Token revocado',
    SESSION_CREATED: 'Sesión creada',
    SESSION_EXPIRED: 'Sesión expirada',
    SESSION_REVOKED: 'Sesión revocada',
    ACCOUNT_LOCKED: 'Cuenta bloqueada',
    ACCOUNT_UNLOCKED: 'Cuenta desbloqueada',
  };

  eventLabel(e: AuthEvent): string {
    return DashboardComponent.eventLabels[e.eventType] ?? this.formatEventType(e.eventType);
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

  sourceTitle(e: AuthEvent): string {
    if (e.source === 'PLATFORM') {
      return 'Inicio de sesión desde la plataforma de administración';
    }
    if (e.source === 'APPLICATION') {
      return `Inicio de sesión desde la aplicación ${e.applicationName || 'integrada'}`;
    }
    return 'No se pudo identificar la aplicación de origen';
  }

  /** Texto explícito del origen para que cada sesión se distinga a simple vista. */
  sourceOrigin(e: AuthEvent): string {
    if (e.source === 'PLATFORM') {
      return 'Desde la plataforma de administración';
    }
    if (e.source === 'APPLICATION') {
      return `Desde la aplicación ${e.applicationName || 'integrada'}`;
    }
    return 'Origen no identificado';
  }

  userLabel(e: AuthEvent): string {
    return e.userFullName || e.userName || e.userEmail || 'Usuario desconocido';
  }

  formatDate(iso: string): string {
    const d = new Date(iso);
    return (
      d.toLocaleDateString('es-ES', { day: '2-digit', month: 'short' }) +
      ' ' +
      d.toLocaleTimeString('es-ES', { hour: '2-digit', minute: '2-digit' })
    );
  }
}
