import { Component, inject, signal, OnInit, Input, Output, EventEmitter } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Router, ActivatedRoute, RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faMobileScreen,
  faFloppyDisk,
  faXmark,
  faPlus,
  faTrash,
  faCircleExclamation
} from '@fortawesome/free-solid-svg-icons';
import { ApplicationService } from '../../../core/services/application.service';

@Component({
  selector: 'app-application-form',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, FontAwesomeModule],
  templateUrl: './application-form.component.html',
  styleUrl: './application-form.component.scss'
})
export class ApplicationFormComponent implements OnInit {
  @Input() asModal = false;
  @Output() modalClose = new EventEmitter<boolean>();

  private fb = inject(FormBuilder);
  private appService = inject(ApplicationService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);

  readonly faMobileScreen = faMobileScreen;
  readonly faFloppyDisk = faFloppyDisk;
  readonly faXmark = faXmark;
  readonly faPlus = faPlus;
  readonly faTrash = faTrash;
  readonly faCircleExclamation = faCircleExclamation;

  isEdit = signal(false);
  appId = signal<number | null>(null);
  saving = signal(false);
  error = signal('');
  redirectUris = signal<any[]>([]);
  newUri = signal('');

  form = this.fb.group({
    name: ['', Validators.required],
    description: [''],
    clientId: ['', Validators.required],
    clientSecret: [''],
    isConfidential: [true]
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.isEdit.set(true);
      this.appId.set(+id);
      this.loadApp(+id);
      this.loadRedirectUris(+id);
      this.form.get('clientSecret')?.clearValidators();
      this.form.get('clientSecret')?.updateValueAndValidity();
    }
  }

  loadApp(id: number): void {
    this.appService.getById(id).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.form.patchValue({
            name: res.data.name,
            description: res.data.description,
            clientId: res.data.clientId,
            isConfidential: res.data.isConfidential
          });
        }
      }
    });
  }

  loadRedirectUris(id: number): void {
    this.appService.getRedirectUris(id).subscribe({
      next: (res) => { if (res.success) this.redirectUris.set(res.data || []); }
    });
  }

  addUri(): void {
    const uri = this.newUri().trim();
    if (!uri || !this.appId()) return;

    this.appService.addRedirectUri(this.appId()!, { uri }).subscribe({
      next: () => {
        this.newUri.set('');
        this.loadRedirectUris(this.appId()!);
      }
    });
  }

  removeUri(uriId: number): void {
    if (!this.appId()) return;
    this.appService.removeRedirectUri(this.appId()!, uriId).subscribe({
      next: () => this.loadRedirectUris(this.appId()!)
    });
  }

  onSubmit(): void {
    if (this.form.invalid) return;
    this.saving.set(true);
    this.error.set('');

    const data = this.form.value as any;
    const req = this.isEdit() && this.appId()
      ? this.appService.update(this.appId()!, data)
      : this.appService.create(data);

    req.subscribe({
      next: (res) => {
        this.saving.set(false);
        if (res.success) {
          if (this.asModal) { this.modalClose.emit(true); }
          else { this.router.navigate(['/applications']); }
        }
        else { this.error.set(res.message || 'Failed'); }
      },
      error: (err) => { this.saving.set(false); this.error.set(err.error?.message || 'Error'); }
    });
  }
}
