import {
  Component,
  inject,
  signal,
  OnInit,
  Input,
  Output,
  EventEmitter,
  ChangeDetectionStrategy,
} from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Router, ActivatedRoute, RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faUserPlus,
  faUserPen,
  faFloppyDisk,
  faXmark,
  faCircleExclamation,
} from '@fortawesome/free-solid-svg-icons';
import { UserService } from '../../../core/services/user.service';
import { ApplicationService, App } from '../../../core/services/application.service';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-user-form',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, FontAwesomeModule],
  templateUrl: './user-form.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './user-form.component.scss',
})
export class UserFormComponent implements OnInit {
  @Input() asModal = false;
  @Input() editId: number | null = null;
  @Output() modalClose = new EventEmitter<boolean>();

  private fb = inject(FormBuilder);
  private userService = inject(UserService);
  private appService = inject(ApplicationService);
  private authService = inject(AuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);

  readonly faUserPlus = faUserPlus;
  readonly faUserPen = faUserPen;
  readonly faFloppyDisk = faFloppyDisk;
  readonly faXmark = faXmark;
  readonly faCircleExclamation = faCircleExclamation;

  isEdit = signal(false);
  userId = signal<number | null>(null);
  saving = signal(false);
  error = signal('');

  form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    userName: ['', Validators.required],
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    password: ['', this.isEdit() ? [] : [Validators.required, Validators.minLength(6)]],
    userTypeId: [3, Validators.required],
  });

  allApplications = signal<App[]>([]);
  selectedApplicationIds = signal<Set<number>>(new Set());
  readonly isSuperAdmin = this.authService.isSuperAdmin();

  get userTypes() {
    return this.isSuperAdmin
      ? [
          { value: 3, label: 'Usuario' },
          { value: 2, label: 'Administrador' },
          { value: 1, label: 'Superadministrador' },
        ]
      : [{ value: 3, label: 'Usuario' }];
  }

  ngOnInit(): void {
    this.loadApplications();

    const id = this.editId ?? this.route.snapshot.paramMap.get('id');
    if (id) {
      this.isEdit.set(true);
      this.userId.set(+id);
      this.loadUser(+id);
      this.form.get('password')?.clearValidators();
      this.form.get('password')?.updateValueAndValidity();
    }
  }

  loadApplications(): void {
    this.appService.getAll().subscribe({
      next: (res) => {
        if (res.success) this.allApplications.set(res.data || []);
      },
    });
  }

  isApplicationVisible(app: App): boolean {
    const type = Number(this.form.get('userTypeId')?.value);
    return type !== 3 || app.clientId !== 'auth0rize-dashboard';
  }

  toggleApplication(applicationId: number, checked: boolean): void {
    const next = new Set(this.selectedApplicationIds());
    if (checked) next.add(applicationId);
    else next.delete(applicationId);
    this.selectedApplicationIds.set(next);
  }

  loadUser(id: number): void {
    this.userService.getById(id).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.form.patchValue({
            email: res.data.email,
            userName: res.data.userName,
            firstName: res.data.firstName,
            lastName: res.data.lastName,
            userTypeId: res.data.userTypeId,
          });
          const apps = new Set((res.data.applications ?? []).map((a) => a.applicationId));
          this.selectedApplicationIds.set(apps);
        }
      },
    });
  }

  onSubmit(): void {
    if (this.form.invalid) return;

    this.saving.set(true);
    this.error.set('');

    const data = {
      ...this.form.value,
      applicationIds: [...this.selectedApplicationIds()],
    } as any;

    const req =
      this.isEdit() && this.userId()
        ? this.userService.update(this.userId()!, data)
        : this.userService.create(data);

    req.subscribe({
      next: (res) => {
        this.saving.set(false);
        if (res.success) {
          if (this.asModal) {
            this.modalClose.emit(true);
          } else {
            this.router.navigate(['/users']);
          }
        } else {
          this.error.set(res.message || 'Operation failed');
        }
      },
      error: (err) => {
        this.saving.set(false);
        this.error.set(err.error?.message || 'An error occurred');
      },
    });
  }
}
