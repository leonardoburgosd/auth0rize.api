import { Component, DestroyRef, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';

interface DocsNavItem {
  path: string;
  label: string;
  exact?: boolean;
}

@Component({
  selector: 'app-docs-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div
      class="flex min-h-[calc(100vh-8.5rem)] overflow-hidden rounded-xl border border-gray-200 bg-white"
    >
      <aside class="w-64 shrink-0 border-r border-gray-200 bg-slate-50 p-4">
        <p class="px-3 text-xs font-semibold uppercase tracking-wider text-slate-400">
          Documentación
        </p>
        <nav class="mt-3 space-y-1">
          @for (item of navItems; track item.path) {
            <a
              [routerLink]="item.path"
              routerLinkActive="!bg-teal-500 !text-white"
              [routerLinkActiveOptions]="{ exact: item.exact === true }"
              class="block rounded-lg px-3 py-2 text-sm font-medium text-slate-600 transition-colors hover:bg-slate-200 hover:text-slate-900"
            >
              {{ item.label }}
            </a>
          }

          <div>
            <button
              type="button"
              class="flex w-full items-center justify-between rounded-lg px-3 py-2 text-sm font-medium text-slate-600 transition-colors hover:bg-slate-200 hover:text-slate-900"
              [attr.aria-expanded]="implementationExpanded()"
              aria-controls="docs-implementation-menu"
              (click)="toggleImplementation()"
            >
              <span>Implementación</span>
              <svg
                class="h-3.5 w-3.5 text-slate-400 transition-transform"
                [class.rotate-180]="implementationExpanded()"
                viewBox="0 0 20 20"
                fill="currentColor"
                aria-hidden="true"
              >
                <path
                  fill-rule="evenodd"
                  d="M5.23 7.21a.75.75 0 011.06.02L10 11.17l3.71-3.94a.75.75 0 111.08 1.04l-4.25 4.5a.75.75 0 01-1.08 0l-4.25-4.5a.75.75 0 01.02-1.06z"
                  clip-rule="evenodd"
                />
              </svg>
            </button>

            @if (implementationExpanded()) {
              <div
                id="docs-implementation-menu"
                class="mt-1 ml-3 space-y-0.5 border-l border-slate-200 pl-2"
              >
                @for (item of implementationItems; track item.path) {
                  <a
                    [routerLink]="item.path"
                    routerLinkActive="!bg-teal-500 !text-white"
                    class="block rounded-lg px-3 py-1.5 text-[13px] font-medium text-slate-600 transition-colors hover:bg-slate-200 hover:text-slate-900"
                  >
                    {{ item.label }}
                  </a>
                }
              </div>
            }
          </div>

          @for (item of footerNavItems; track item.path) {
            <a
              [routerLink]="item.path"
              routerLinkActive="!bg-teal-500 !text-white"
              class="block rounded-lg px-3 py-2 text-sm font-medium text-slate-600 transition-colors hover:bg-slate-200 hover:text-slate-900"
            >
              {{ item.label }}
            </a>
          }
        </nav>
        <div class="mt-6 border-t border-slate-200 pt-4">
          <a
            routerLink="/dashboard"
            class="block rounded-lg px-3 py-2 text-sm text-slate-500 hover:text-slate-900"
          >
            &larr; Volver al dashboard
          </a>
        </div>
      </aside>
      <div class="min-w-0 flex-1 p-8">
        <router-outlet />
      </div>
    </div>
  `,
})
export class DocsShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly implementationExpanded = signal(false);

  readonly navItems: DocsNavItem[] = [
    { path: '/docs', label: 'Inicio', exact: true },
    { path: '/docs/integracion', label: 'Integración SSO (paso a paso)' },
    { path: '/docs/funcionalidades', label: 'Dominios, negocios y aplicaciones' },
  ];

  readonly implementationItems: DocsNavItem[] = [
    { path: '/docs/react', label: 'React' },
    { path: '/docs/angular', label: 'Angular' },
    { path: '/docs/dotnet', label: '.NET' },
    { path: '/docs/node', label: 'Node.js / Nest.js' },
    { path: '/docs/vue', label: 'Vue' },
    { path: '/docs/endpoints', label: 'Referencia de endpoints' },
  ];

  readonly footerNavItems: DocsNavItem[] = [
    { path: '/docs/seguridad', label: 'Seguridad' },
    { path: '/docs/hosting', label: 'Despliegue self-hosted' },
  ];

  constructor() {
    this.syncImplementation(this.router.url);
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((event) => this.syncImplementation(event.urlAfterRedirects));
  }

  toggleImplementation(): void {
    this.implementationExpanded.update((expanded) => !expanded);
  }

  private syncImplementation(url: string): void {
    if (this.implementationItems.some((item) => url.startsWith(item.path))) {
      this.implementationExpanded.set(true);
    }
  }
}
