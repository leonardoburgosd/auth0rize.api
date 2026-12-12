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
  faGlobe,
  faFloppyDisk,
  faXmark,
  faCircleExclamation,
  faImage,
  faUpload,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { DomainService } from '../../../core/services/domain.service';

@Component({
  selector: 'app-domain-form',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, FontAwesomeModule],
  templateUrl: './domain-form.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './domain-form.component.scss',
})
export class DomainFormComponent implements OnInit {
  @Input() asModal = false;
  @Input() editId: number | null = null;
  @Output() modalClose = new EventEmitter<boolean>();

  private fb = inject(FormBuilder);
  private domainService = inject(DomainService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);

  readonly faGlobe = faGlobe;
  readonly faFloppyDisk = faFloppyDisk;
  readonly faXmark = faXmark;
  readonly faCircleExclamation = faCircleExclamation;
  readonly faImage = faImage;
  readonly faUpload = faUpload;
  readonly faTrash = faTrash;

  isEdit = signal(false);
  domainId = signal<number | null>(null);
  saving = signal(false);
  error = signal('');
  logoPreview = signal('');
  logoFileName = signal('');

  readonly maxLogoBytes = 512 * 1024;
  private readonly acceptedLogoTypes = [
    'image/png',
    'image/jpeg',
    'image/webp',
    'image/gif',
    'image/svg+xml',
  ];

  form = this.fb.group({
    name: ['', Validators.required],
    code: ['', Validators.required],
    description: [''],
    emailDomain: ['', Validators.required],
    logoUrl: [''],
  });

  ngOnInit(): void {
    const id = this.editId ?? this.route.snapshot.paramMap.get('id');
    if (id) {
      this.isEdit.set(true);
      this.domainId.set(+id);
      this.loadDomain(+id);
    }
  }

  loadDomain(id: number): void {
    this.domainService.getById(id).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.form.patchValue(res.data);
          this.logoPreview.set(res.data.logoUrl ?? '');
        }
      },
    });
  }

  onLogoSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }

    if (!this.acceptedLogoTypes.includes(file.type)) {
      this.error.set('El logo debe ser una imagen PNG, JPG, WEBP, GIF o SVG.');
      return;
    }

    if (file.size > this.maxLogoBytes) {
      this.error.set('El logo no puede superar los 512 KB.');
      return;
    }

    const reader = new FileReader();
    reader.onload = () => {
      const dataUrl = String(reader.result ?? '');
      this.form.patchValue({ logoUrl: dataUrl });
      this.logoPreview.set(dataUrl);
      this.logoFileName.set(file.name);
      this.error.set('');
    };
    reader.onerror = () => this.error.set('No se pudo leer la imagen seleccionada.');
    reader.readAsDataURL(file);
  }

  removeLogo(): void {
    this.form.patchValue({ logoUrl: '' });
    this.logoPreview.set('');
    this.logoFileName.set('');
  }

  onSubmit(): void {
    if (this.form.invalid) return;
    this.saving.set(true);
    this.error.set('');

    const data = this.form.value as any;
    const req =
      this.isEdit() && this.domainId()
        ? this.domainService.update(this.domainId()!, data)
        : this.domainService.create(data);

    req.subscribe({
      next: (res) => {
        this.saving.set(false);
        if (res.success) {
          if (this.asModal) {
            this.modalClose.emit(true);
          } else {
            this.router.navigate(['/domains']);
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
