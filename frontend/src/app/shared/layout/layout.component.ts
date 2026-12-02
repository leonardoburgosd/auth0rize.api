import { Component, computed, inject, signal } from '@angular/core';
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
  faTriangleExclamation
} from '@fortawesome/free-solid-svg-icons';
import { filter } from 'rxjs/operators';
import { AuthService } from '../../core/services/auth.service';
import { DemoModeService } from '../../core/services/demo-mode.service';

interface NavItem {
  path?: string;
  label: string;
  icon: IconDefinition;
  children?: NavItem[];
}

@Component({
  selector: 'app-layout',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, FontAwesomeModule],
  templateUrl: './layout.component.html',
  styleUrl: './layout.component.scss'
})
export class LayoutComponent {
  private authService = inject(AuthService);
  private router = inject(Router);
  private demoMode = inject(DemoModeService);
  user = computed(() => this.authService.currentUser());
  isDemo = this.demoMode.isDemo;
  collapsed = signal(false);
  userMenuOpen = signal(false);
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
        { path: '/storage-settings', label: 'Archivos', icon: faFolderOpen }
      ]
    },
    { path: '/profile', label: 'Configuración', icon: faGear }
  ];

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed()
      )
      .subscribe(event => {
        this.currentUrl.set(event.urlAfterRedirects);
        if (this.isServicesRoute(event.urlAfterRedirects)) {
          this.servicesOpen.set(true);
        }
      });
  }

  toggleServices(): void {
    if (this.collapsed()) {
      this.collapsed.set(false);
      this.servicesOpen.set(true);
      return;
    }

    this.servicesOpen.update(value => !value);
  }

  private isServicesRoute(url: string): boolean {
    return url.startsWith('/email-settings') ||
      url.startsWith('/ai-settings') ||
      url.startsWith('/storage-settings');
  }

  toggleSidebar(): void {
    this.collapsed.update(v => !v);
  }

  toggleUserMenu(): void {
    this.userMenuOpen.update(v => !v);
  }

  closeUserMenu(): void {
    this.userMenuOpen.set(false);
  }

  logout(): void {
    this.userMenuOpen.set(false);
    this.authService.logout();
  }
}
