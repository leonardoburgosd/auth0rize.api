import { Component, inject, signal, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faGlobe,
  faPlus,
  faPen,
  faTrash,
  faMagnifyingGlass,
  faChevronLeft,
  faChevronRight,
  faCircleExclamation,
  faXmark,
  faTriangleExclamation,
  faFileLines,
} from '@fortawesome/free-solid-svg-icons';
import { DomainService, Domain } from '../../../core/services/domain.service';
import { DomainFormComponent } from '../domain-form/domain-form.component';

@Component({
  selector: 'app-domain-list',
  standalone: true,
  imports: [RouterLink, FontAwesomeModule, DomainFormComponent],
  templateUrl: './domain-list.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './domain-list.component.scss',
})
export class DomainListComponent implements OnInit {
  private domainService = inject(DomainService);

  readonly faGlobe = faGlobe;
  readonly faPlus = faPlus;
  readonly faPen = faPen;
  readonly faTrash = faTrash;
  readonly faMagnifyingGlass = faMagnifyingGlass;
  readonly faChevronLeft = faChevronLeft;
  readonly faChevronRight = faChevronRight;
  readonly faCircleExclamation = faCircleExclamation;
  readonly faXmark = faXmark;
  readonly faTriangleExclamation = faTriangleExclamation;
  readonly faFileLines = faFileLines;

  createOpen = signal(false);
  editId = signal<number | null>(null);
  confirmDomain = signal<Domain | null>(null);
  deleting = signal(false);

  domains = signal<Domain[]>([]);
  loading = signal(false);
  search = signal('');
  currentPage = signal(1);
  pageSize = signal(10);
  totalCount = signal(0);
  totalPages = signal(1);

  ngOnInit(): void {
    this.load();
  }

  onCreateClosed(saved: boolean): void {
    this.closeModal();
    if (saved) this.load();
  }

  openEdit(id: number): void {
    this.editId.set(id);
    this.createOpen.set(true);
  }

  closeModal(): void {
    this.createOpen.set(false);
    this.editId.set(null);
  }

  load(): void {
    this.loading.set(true);
    this.domainService
      .getPaged(this.currentPage(), this.pageSize(), this.search() || undefined)
      .subscribe({
        next: (res) => {
          this.loading.set(false);
          if (res.success && res.data) {
            this.domains.set(res.data.items || []);
            this.totalCount.set(res.data.totalCount || 0);
            this.totalPages.set(Math.ceil((res.data.totalCount || 0) / this.pageSize()));
          }
        },
        error: () => this.loading.set(false),
      });
  }

  onSearch(term: string): void {
    this.search.set(term);
    this.currentPage.set(1);
    this.load();
  }

  prevPage(): void {
    if (this.currentPage() > 1) {
      this.currentPage.set(this.currentPage() - 1);
      this.load();
    }
  }

  nextPage(): void {
    if (this.currentPage() < this.totalPages()) {
      this.currentPage.set(this.currentPage() + 1);
      this.load();
    }
  }

  openDelete(d: Domain): void {
    this.confirmDomain.set(d);
  }

  closeConfirm(): void {
    this.confirmDomain.set(null);
  }

  confirmDelete(): void {
    const d = this.confirmDomain();
    if (!d) return;

    this.deleting.set(true);
    this.domainService.delete(d.id).subscribe({
      next: () => {
        this.deleting.set(false);
        this.closeConfirm();
        this.load();
      },
      error: () => {
        this.deleting.set(false);
        this.closeConfirm();
      },
    });
  }
}
