import {
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
  ChangeDetectionStrategy,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import { IconDefinition } from '@fortawesome/fontawesome-svg-core';
import {
  faHouse,
  faUsers,
  faGlobe,
  faBuilding,
  faMobileScreenButton,
  faGear,
  faFolderOpen,
  faXmark,
  faBars,
  faMagnifyingGlass,
  faBell,
  faUser,
  faChevronDown,
  faRightFromBracket,
  faUserPen,
  faBookOpen,
  faEnvelope,
  faRobot,
  faServer,
  faClockRotateLeft,
  faTriangleExclamation,
  faRightToBracket,
  faBellSlash,
} from '@fortawesome/free-solid-svg-icons';
import { filter } from 'rxjs/operators';
import { AuthService } from '../../core/services/auth.service';
import { DemoModeService } from '../../core/services/demo-mode.service';
import { LoginNotification, NotificationService } from '../../core/services/notification.service';
import { SystemUpdateService } from '../../core/services/update.service';
import { UpdateBannerComponent } from './update-banner/update-banner.component';

interface NavItem {
  path?: string;
  label: string;
  icon: IconDefinition;
  children?: NavItem[];
}

@Component({
  selector: 'app-layout',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, FontAwesomeModule, UpdateBannerComponent],
  templateUrl: './layout.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './layout.component.scss',
})
export class LayoutComponent {
  private authService = inject(AuthService);
  private router = inject(Router);
  private demoMode = inject(DemoModeService);
  private destroyRef = inject(DestroyRef);
  user = computed(() => this.authService.currentUser());
  isDemo = this.demoMode.isDemo;
  notifications = inject(NotificationService);
  updates = inject(SystemUpdateService);
  // El superadministrador ve todos los ingresos y el administrador solo los de sus dominios.
  canSeeNotifications = computed(() => {
    this.user();
    return this.authService.isPanelUser();
  });
  // Ingresos no vistos al abrir el panel: se resaltan en la tarjeta.
  unseenIds = signal<Set<number>>(new Set());
  private openBaseline: string | null = null;
  collapsed = signal(false);
  userMenuOpen = signal(false);
  notificationsOpen = signal(false);
  currentUrl = signal(this.router.url);
  servicesOpen = signal(this.isServicesRoute(this.router.url));
  isServicesActive = computed(() => this.isServicesRoute(this.currentUrl()));

  readonly faFolderOpen = faFolderOpen;
  readonly faXmark = faXmark;
  readonly faBars = faBars;
  readonly faMagnifyingGlass = faMagnifyingGlass;
  readonly faBell = faBell;
  readonly faUser = faUser;
  readonly faChevronDown = faChevronDown;
  readonly faRightFromBracket = faRightFromBracket;
  readonly faUserPen = faUserPen;
  readonly faServer = faServer;
  readonly faTriangleExclamation = faTriangleExclamation;
  readonly faRightToBracket = faRightToBracket;
  readonly faBellSlash = faBellSlash;

  navItems: NavItem[] = [
    { path: '/dashboard', label: 'Dashboard', icon: faHouse },
    { path: '/users', label: 'Usuarios', icon: faUsers },
    { path: '/domains', label: 'Dominios', icon: faGlobe },
    { path: '/companies', label: 'Negocios', icon: faBuilding },
    { path: '/applications', label: 'Aplicaciones', icon: faMobileScreenButton },
    { path: '/activity', label: 'Actividad', icon: faClockRotateLeft },
    { path: '/docs', label: 'Documentación', icon: faBookOpen },
    {
      label: 'Servicios',
      icon: faServer,
      children: [
        { path: '/email-settings', label: 'Correo', icon: faEnvelope },
        { path: '/ai-settings', label: 'IA', icon: faRobot },
        { path: '/storage-settings', label: 'Archivos', icon: faFolderOpen },
      ],
    },
    { path: '/profile', label: 'Configuración', icon: faGear },
  ];

  constructor() {
    this.notifications.start();
    this.updates.start();
    this.destroyRef.onDestroy(() => {
      this.notifications.stop();
      this.updates.stop();
    });

    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((event) => {
        this.currentUrl.set(event.urlAfterRedirects);
        this.notificationsOpen.set(false);
        this.openBaseline = null;
        this.unseenIds.set(new Set());
        if (this.isServicesRoute(event.urlAfterRedirects)) {
          this.servicesOpen.set(true);
        }
      });

    effect(() => {
      const items = this.notifications.items();
      if (!this.notificationsOpen() || !this.openBaseline) return;
      const baselineMs = Date.parse(this.openBaseline);
      if (!Number.isFinite(baselineMs)) return;
      const next = new Set(this.unseenIds());
      let changed = false;
      for (const item of items) {
        if (!next.has(item.id) && Date.parse(item.registrationDate) > baselineMs) {
          next.add(item.id);
          changed = true;
        }
      }
      if (changed) this.unseenIds.set(next);
    });
  }

  toggleServices(): void {
    if (this.collapsed()) {
      this.collapsed.set(false);
      this.servicesOpen.set(true);
      return;
    }

    this.servicesOpen.update((value) => !value);
  }

  private isServicesRoute(url: string): boolean {
    return (
      url.startsWith('/email-settings') ||
      url.startsWith('/ai-settings') ||
      url.startsWith('/storage-settings')
    );
  }

  toggleSidebar(): void {
    this.collapsed.update((v) => !v);
  }

  toggleNotifications(): void {
    const next = !this.notificationsOpen();
    this.notificationsOpen.set(next);
    if (next) {
      // Se capturan los no vistos ANTES de marcarlos como leídos para poder resaltarlos.
      this.openBaseline = this.notifications.lastSeen();
      const unseen = new Set(
        this.notifications
          .items()
          .filter((n) => this.notifications.isUnread(n))
          .map((n) => n.id),
      );
      this.unseenIds.set(unseen);
      // Abrir el panel marca los ingresos como leídos y oculta el globo hasta el próximo login.
      this.notifications.markAllRead();
    } else {
      this.openBaseline = null;
      this.unseenIds.set(new Set());
    }
  }

  closeNotifications(): void {
    this.notificationsOpen.set(false);
    this.openBaseline = null;
    this.unseenIds.set(new Set());
  }

  openNotification(notification: LoginNotification): void {
    this.notificationsOpen.set(false);
    this.openBaseline = null;
    this.unseenIds.set(new Set());
    this.router.navigate(['/activity'], { queryParams: { event: notification.id } });
  }

  openAllNotifications(): void {
    this.notificationsOpen.set(false);
    this.openBaseline = null;
    this.unseenIds.set(new Set());
    this.router.navigate(['/notifications']);
  }

  notificationTitle(notification: LoginNotification): string {
    return (
      notification.userFullName || notification.userName || notification.userEmail || 'Usuario'
    );
  }

  notificationSubtitle(notification: LoginNotification): string {
    const origin =
      notification.source === 'PLATFORM'
        ? 'Plataforma'
        : notification.applicationName || 'Aplicación';
    const action =
      notification.eventType === 'LOGOUT'
        ? 'Cerró sesión'
        : notification.eventType === 'LOGIN_FAILED'
          ? 'Intento fallido de inicio de sesión'
          : 'Inició sesión';
    return `${action} · ${this.userTypeLabel(notification.userTypeCode)} · ${origin}`;
  }

  userTypeLabel(code: string): string {
    const type = (code || '').toUpperCase();
    if (type === 'SUPERADMIN') return 'Superadministrador';
    if (type === 'ADMIN') return 'Administrador';
    return 'Usuario';
  }

  relativeTime(iso: string): string {
    if (!iso) return '';
    const date = new Date(iso);
    const seconds = Math.round((Date.now() - date.getTime()) / 1000);
    if (!Number.isFinite(seconds)) return '';
    if (seconds < 60) return 'Hace un momento';
    const minutes = Math.floor(seconds / 60);
    if (minutes < 60) return `Hace ${minutes} min`;
    const hours = Math.floor(minutes / 60);
    if (hours < 24) return `Hace ${hours} h`;
    const days = Math.floor(hours / 24);
    if (days < 7) return `Hace ${days} d`;
    return date.toLocaleDateString('es-ES', { day: '2-digit', month: 'short', year: 'numeric' });
  }

  toggleUserMenu(): void {
    this.userMenuOpen.update((v) => !v);
  }

  closeUserMenu(): void {
    this.userMenuOpen.set(false);
  }

  logout(): void {
    this.userMenuOpen.set(false);
    this.authService.logout();
  }
}
