import { Component, inject, signal, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faBuilding,
  faPlus,
  faPen,
  faTrash,
  faMagnifyingGlass,
  faChevronLeft,
  faChevronRight,
  faXmark,
} from '@fortawesome/free-solid-svg-icons';
import { CompanyService, Company } from '../../../core/services/company.service';
import { CompanyFormComponent } from '../company-form/company-form.component';

@Component({
  selector: 'app-company-list',
  standalone: true,
  imports: [RouterLink, FontAwesomeModule, CompanyFormComponent],
  templateUrl: './company-list.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './company-list.component.scss',
})
export class CompanyListComponent implements OnInit {
  private companyService = inject(CompanyService);

  readonly faBuilding = faBuilding;
  readonly faPlus = faPlus;
  readonly faPen = faPen;
  readonly faTrash = faTrash;
  readonly faMagnifyingGlass = faMagnifyingGlass;
  readonly faChevronLeft = faChevronLeft;
  readonly faChevronRight = faChevronRight;
  readonly faXmark = faXmark;

  createOpen = signal(false);

  companies = signal<Company[]>([]);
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
    this.createOpen.set(false);
    if (saved) this.load();
  }

  load(): void {
    this.loading.set(true);
    this.companyService
      .getPaged(this.currentPage(), this.pageSize(), undefined, this.search() || undefined)
      .subscribe({
        next: (res) => {
          this.loading.set(false);
          if (res.success && res.data) {
            this.companies.set(res.data.items || []);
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

  deleteCompany(id: number): void {
    if (confirm('¿Eliminar este negocio?')) {
      this.companyService.delete(id).subscribe({ next: () => this.load() });
    }
  }
}
