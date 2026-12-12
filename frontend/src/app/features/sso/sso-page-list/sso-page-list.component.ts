import { Component, inject, signal, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import { faArrowLeft, faFileLines, faLayerGroup } from '@fortawesome/free-solid-svg-icons';
import { DomainService, Domain } from '../../../core/services/domain.service';
import { SsoService, SsoPage } from '../../../core/services/sso.service';

@Component({
  selector: 'app-sso-page-list',
  standalone: true,
  imports: [RouterLink, FontAwesomeModule],
  templateUrl: './sso-page-list.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './sso-page-list.component.scss',
})
export class SsoPageListComponent implements OnInit {
  private domainService = inject(DomainService);
  private ssoService = inject(SsoService);
  private route = inject(ActivatedRoute);

  readonly faArrowLeft = faArrowLeft;
  readonly faFileLines = faFileLines;
  readonly faLayerGroup = faLayerGroup;

  domains = signal<Domain[]>([]);
  selectedDomainId = signal<number | null>(null);
  pages = signal<SsoPage[]>([]);
  loading = signal(false);
  portalUrl = signal<string>('');
  copied = signal(false);

  ngOnInit(): void {
    const requestedDomainId = Number(this.route.snapshot.queryParamMap.get('domainId'));
    this.domainService.getAll().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.domains.set(res.data);
          if (this.domains().length > 0) {
            const target =
              this.domains().find((d) => d.id === requestedDomainId) ?? this.domains()[0];
            this.selectedDomainId.set(target.id);
            this.loadPages();
          }
        }
      },
    });

    this.ssoService.getPortalUrl().subscribe({
      next: (res) => {
        if (res.success && res.data?.portalBaseUrl) {
          this.portalUrl.set(res.data.portalBaseUrl);
        }
      },
    });
  }

  copyPortalUrl(): void {
    const url = this.portalUrl();
    if (!url) return;
    navigator.clipboard?.writeText(url).then(() => {
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), 1500);
    });
  }

  loadPages(): void {
    const domainId = this.selectedDomainId();
    if (!domainId) {
      this.pages.set([]);
      return;
    }
    this.loading.set(true);
    this.ssoService.getPagesByDomain(domainId).subscribe({
      next: (res) => {
        this.loading.set(false);
        if (res.success && res.data) {
          this.pages.set(res.data);
        } else {
          this.pages.set([]);
        }
      },
      error: () => {
        this.loading.set(false);
        this.pages.set([]);
      },
    });
  }

  selectedDomainName(): string {
    const d = this.domains().find((x) => x.id === this.selectedDomainId());
    return d ? d.name : '';
  }
}
