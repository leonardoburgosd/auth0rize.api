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
  faBuilding,
  faFloppyDisk,
  faXmark,
  faCircleExclamation,
} from '@fortawesome/free-solid-svg-icons';
import { CompanyService } from '../../../core/services/company.service';
import { DomainService, Domain } from '../../../core/services/domain.service';

@Component({
  selector: 'app-company-form',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, FontAwesomeModule],
  templateUrl: './company-form.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './company-form.component.scss',
})
export class CompanyFormComponent implements OnInit {
  @Input() asModal = false;
  @Output() modalClose = new EventEmitter<boolean>();

  private fb = inject(FormBuilder);
  private companyService = inject(CompanyService);
  private domainService = inject(DomainService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);

  readonly faBuilding = faBuilding;
  readonly faFloppyDisk = faFloppyDisk;
  readonly faXmark = faXmark;
  readonly faCircleExclamation = faCircleExclamation;

  isEdit = signal(false);
  companyId = signal<number | null>(null);
  saving = signal(false);
  error = signal('');
  domains = signal<Domain[]>([]);

  form = this.fb.group({
    name: ['', Validators.required],
    code: ['', Validators.required],
    description: [''],
    domainId: [0, Validators.required],
  });

  ngOnInit(): void {
    this.domainService.getAll().subscribe({
      next: (res) => {
        if (res.success) this.domains.set(res.data || []);
      },
    });

    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.isEdit.set(true);
      this.companyId.set(+id);
      this.loadCompany(+id);
    }
  }

  loadCompany(id: number): void {
    this.companyService.getById(id).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.form.patchValue({
            name: res.data.name,
            code: res.data.code,
            description: res.data.description,
            domainId: res.data.domainId,
          });
        }
      },
    });
  }

  onSubmit(): void {
    if (this.form.invalid) return;
    this.saving.set(true);
    this.error.set('');

    const data = this.form.value as any;
    const req =
      this.isEdit() && this.companyId()
        ? this.companyService.update(this.companyId()!, data)
        : this.companyService.create(data);

    req.subscribe({
      next: (res) => {
        this.saving.set(false);
        if (res.success) {
          if (this.asModal) {
            this.modalClose.emit(true);
          } else {
            this.router.navigate(['/companies']);
          }
        } else {
          this.error.set(res.message || 'Failed');
        }
      },
      error: (err) => {
        this.saving.set(false);
        this.error.set(err.error?.message || 'Error');
      },
    });
  }
}
