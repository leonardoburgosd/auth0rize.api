import {
  Component,
  inject,
  signal,
  computed,
  OnInit,
  ChangeDetectionStrategy,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faUsers,
  faCircleCheck,
  faClock,
  faCircleXmark,
  faMagnifyingGlass,
  faFileCsv,
  faPlus,
  faFilterCircleXmark,
  faPen,
  faBan,
  faTrash,
  faChevronLeft,
  faChevronRight,
  faXmark,
  faTriangleExclamation,
} from '@fortawesome/free-solid-svg-icons';
import { forkJoin } from 'rxjs';
import { UserService, User } from '../../../core/services/user.service';
import { ApplicationService, App } from '../../../core/services/application.service';
import { UserFormComponent } from '../user-form/user-form.component';

type UserState = 'activo' | 'pendiente' | 'inactivo';

@Component({
  selector: 'app-user-list',
  standalone: true,
  imports: [RouterLink, FontAwesomeModule, UserFormComponent],
  templateUrl: './user-list.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './user-list.component.scss',
})
export class UserListComponent implements OnInit {
  private userService = inject(UserService);
  private appService = inject(ApplicationService);

  readonly faUsers = faUsers;
  readonly faCircleCheck = faCircleCheck;
  readonly faClock = faClock;
  readonly faCircleXmark = faCircleXmark;
  readonly faMagnifyingGlass = faMagnifyingGlass;
  readonly faFileCsv = faFileCsv;
  readonly faPlus = faPlus;
  readonly faFilterCircleXmark = faFilterCircleXmark;
  readonly faPen = faPen;
  readonly faBan = faBan;
  readonly faTrash = faTrash;
  readonly faChevronLeft = faChevronLeft;
  readonly faChevronRight = faChevronRight;
  readonly faXmark = faXmark;
  readonly faTriangleExclamation = faTriangleExclamation;

  createOpen = signal(false);
  editId = signal<number | null>(null);
  confirmUser = signal<User | null>(null);
  deleting = signal(false);

  allUsers = signal<User[]>([]);
  allApplications = signal<App[]>([]);
  loading = signal(false);
  search = signal('');
  typeFilter = signal('');
  stateFilter = signal('');
  applicationFilter = signal('');
  currentPage = signal(1);
  pageSize = 10;
  selectedIds = signal<Set<number>>(new Set());

  readonly typeOptions = [
    { code: 'SUPERADMIN', name: 'Super Administrador' },
    { code: 'ADMIN', name: 'Administrador' },
    { code: 'USER', name: 'Usuario' },
  ];

  readonly stateOptions = [
    { value: 'activo', label: 'Activo' },
    { value: 'pendiente', label: 'Pendiente' },
    { value: 'inactivo', label: 'Inactivo' },
  ];

  stats = computed(() => {
    const list = this.allUsers();
    return {
      total: list.length,
      active: list.filter((u) => u.isActive && u.isConfirmed).length,
      pending: list.filter((u) => u.isActive && !u.isConfirmed).length,
      inactive: list.filter((u) => !u.isActive).length,
    };
  });

  filtered = computed(() => {
    const term = this.search().toLowerCase().trim();
    const type = this.typeFilter();
    const state = this.stateFilter();
    const applicationId = this.applicationFilter();

    return this.allUsers().filter((u) => {
      if (type && u.userTypeCode !== type) return false;
      if (state && this.userState(u) !== state) return false;
      if (
        applicationId &&
        !(u.applications ?? []).some((a) => String(a.applicationId) === applicationId)
      )
        return false;
      if (term) {
        const hay = `${u.firstName} ${u.lastName} ${u.email} ${u.userName}`.toLowerCase();
        if (!hay.includes(term)) return false;
      }
      return true;
    });
  });

  totalPages = computed(() => Math.max(1, Math.ceil(this.filtered().length / this.pageSize)));

  effectivePage = computed(() => Math.min(this.currentPage(), this.totalPages()));

  pagedUsers = computed(() => {
    const start = (this.effectivePage() - 1) * this.pageSize;
    return this.filtered().slice(start, start + this.pageSize);
  });

  allSelected = computed(() => {
    const page = this.pagedUsers();
    return page.length > 0 && page.every((u) => this.selectedIds().has(u.id));
  });

  ngOnInit(): void {
    this.loadUsers();
    this.loadApplications();
  }

  loadApplications(): void {
    this.appService.getAll().subscribe({
      next: (res) => {
        if (res.success) this.allApplications.set(res.data || []);
      },
    });
  }

  onCreateClosed(saved: boolean): void {
    this.closeModal();
    if (saved) this.loadUsers();
  }

  openEdit(id: number): void {
    this.editId.set(id);
    this.createOpen.set(true);
  }

  closeModal(): void {
    this.createOpen.set(false);
    this.editId.set(null);
  }

  loadUsers(): void {
    this.loading.set(true);
    this.userService.getPaged(1, 100).subscribe({
      next: (res) => {
        const data: any = res.data || {};
        let list: User[] = data.users ?? data.items ?? [];
        const total: number = data.totalItems ?? list.length;
        const maxPages = Math.min(Math.ceil(total / 100), 10);

        if (maxPages <= 1) {
          this.allUsers.set(list);
          this.loading.set(false);
          return;
        }

        const requests = [];
        for (let p = 2; p <= maxPages; p++) {
          requests.push(this.userService.getPaged(p, 100));
        }
        forkJoin(requests).subscribe({
          next: (results) => {
            for (const r of results) {
              const d: any = r.data || {};
              list = [...list, ...((d.users ?? d.items ?? []) as User[])];
            }
            this.allUsers.set(list);
            this.loading.set(false);
          },
          error: () => this.loading.set(false),
        });
      },
      error: () => this.loading.set(false),
    });
  }

  onSearch(term: string): void {
    this.search.set(term);
    this.currentPage.set(1);
  }

  onTypeChange(value: string): void {
    this.typeFilter.set(value);
    this.currentPage.set(1);
  }

  onStateChange(value: string): void {
    this.stateFilter.set(value);
    this.currentPage.set(1);
  }

  onApplicationChange(value: string): void {
    this.applicationFilter.set(value);
    this.currentPage.set(1);
  }

  clearFilters(): void {
    this.search.set('');
    this.typeFilter.set('');
    this.stateFilter.set('');
    this.applicationFilter.set('');
    this.currentPage.set(1);
  }

  prevPage(): void {
    if (this.effectivePage() > 1) {
      this.currentPage.set(this.effectivePage() - 1);
    }
  }

  nextPage(): void {
    if (this.effectivePage() < this.totalPages()) {
      this.currentPage.set(this.effectivePage() + 1);
    }
  }

  userState(user: User): UserState {
    if (!user.isActive) return 'inactivo';
    if (!user.isConfirmed) return 'pendiente';
    return 'activo';
  }

  stateLabel(user: User): string {
    const state = this.userState(user);
    return state === 'activo' ? 'Activo' : state === 'pendiente' ? 'Pendiente' : 'Inactivo';
  }

  initials(user: User): string {
    const f = user.firstName?.charAt(0) || '';
    const l = user.lastName?.charAt(0) || '';
    return (f + l).toUpperCase() || '?';
  }

  formatLastLogin(date: string | null): string {
    if (!date) return '—';
    const d = new Date(date);
    return (
      d.toLocaleDateString('es-ES', { day: '2-digit', month: '2-digit', year: 'numeric' }) +
      ' ' +
      d.toLocaleTimeString('es-ES', { hour: '2-digit', minute: '2-digit' })
    );
  }

  toggleSelect(id: number): void {
    const next = new Set(this.selectedIds());
    if (next.has(id)) {
      next.delete(id);
    } else {
      next.add(id);
    }
    this.selectedIds.set(next);
  }

  toggleAll(): void {
    const page = this.pagedUsers();
    const next = new Set(this.selectedIds());
    if (this.allSelected()) {
      for (const u of page) next.delete(u.id);
    } else {
      for (const u of page) next.add(u.id);
    }
    this.selectedIds.set(next);
  }

  toggleStatus(user: User): void {
    const action = user.isActive
      ? this.userService.disable(user.id)
      : this.userService.enable(user.id);

    action.subscribe({
      next: () => this.loadUsers(),
    });
  }

  openDelete(user: User): void {
    this.confirmUser.set(user);
  }

  closeConfirm(): void {
    this.confirmUser.set(null);
  }

  confirmDelete(): void {
    const user = this.confirmUser();
    if (!user) return;

    this.deleting.set(true);
    this.userService.delete(user.id).subscribe({
      next: () => {
        this.deleting.set(false);
        this.closeConfirm();
        this.loadUsers();
      },
      error: () => {
        this.deleting.set(false);
        this.closeConfirm();
      },
    });
  }

  exportCsv(): void {
    const rows = this.filtered();
    const header = ['Nombre', 'Email', 'Usuario', 'Tipo', 'Estado', 'Último acceso'];
    const data = rows.map((u) => [
      `${u.firstName} ${u.lastName}`,
      u.email,
      u.userName,
      u.userTypeName,
      this.stateLabel(u),
      u.lastLoginDate ? this.formatLastLogin(u.lastLoginDate) : '',
    ]);
    const csv = [header, ...data]
      .map((r) => r.map((c) => `"${String(c).replace(/"/g, '""')}"`).join(','))
      .join('\n');
    const blob = new Blob(['\ufeff' + csv], { type: 'text/csv;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'usuarios.csv';
    a.click();
    URL.revokeObjectURL(url);
  }
}
