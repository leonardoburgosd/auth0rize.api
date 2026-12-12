import { Component, signal, inject, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faCircleExclamation,
  faCircleCheck,
  faSpinner,
  faTriangleExclamation,
} from '@fortawesome/free-solid-svg-icons';
import { SetupService, SetupInitializeResponse } from '../../../core/services/setup.service';

@Component({
  selector: 'app-setup-create',
  standalone: true,
  imports: [CommonModule, FormsModule, FontAwesomeModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './setup-create.component.html',
})
export class SetupCreateComponent {
  firstName = '';
  lastName = '';
  email = '';
  username = '';
  password = '';
  confirmPassword = '';

  loading = signal(false);
  errorMessage = signal('');
  created = signal<SetupInitializeResponse | null>(null);
  hasUser = signal(false);
  smtpOk = signal(true);
  errors = signal<{ email?: string; password?: string; confirm?: string }>({});

  readonly faCircleExclamation = faCircleExclamation;
  readonly faCircleCheck = faCircleCheck;
  readonly faSpinner = faSpinner;
  readonly faTriangleExclamation = faTriangleExclamation;

  private setupService = inject(SetupService);
  private router = inject(Router);

  constructor() {
    this.setupService.getStatus().subscribe({
      next: (res) => {
        const s = res.data;
        this.hasUser.set(!!s && (s.hasActiveSuperadmin || s.hasPendingSuperadmin));
        // En modo demo el correo está deshabilitado (la API responde 403), así
        // que exigir el SMTP dejaría la pantalla en un callejón sin salida.
        this.smtpOk.set(!!s && (s.smtpConfigured === true || s.isDemo === true));
      },
      error: () => this.hasUser.set(false),
    });
  }

  deriveUsername(): void {
    const norm = (s: string) =>
      s
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .toLowerCase();
    const first = norm(this.firstName).replace(/[^a-z0-9]/g, '');
    const lastParts = norm(this.lastName).split(/\s+/).filter(Boolean);
    const head = first.slice(0, 3);
    const initials = lastParts.map((p) => p.replace(/[^a-z0-9]/g, '').charAt(0)).join('');
    this.username = (head + initials).slice(0, 50);
  }

  private passwordOk(p: string): boolean {
    return p.length >= 10 && /[A-Z]/.test(p) && /[a-z]/.test(p) && /\d/.test(p);
  }

  refreshErrors(): void {
    const e: { email?: string; password?: string; confirm?: string } = {};
    const email = this.email.trim();
    if (email && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      e.email = 'Ingresa un correo electrónico válido';
    }
    if (this.password && !this.passwordOk(this.password)) {
      e.password = 'Mínimo 10 caracteres, con mayúscula, minúscula y número';
    }
    if (this.confirmPassword && this.confirmPassword !== this.password) {
      e.confirm = 'Las contraseñas no coinciden';
    }
    this.errors.set(e);
  }

  onSubmit(): void {
    if (!this.smtpOk()) {
      this.errorMessage.set('Configura el SMTP antes de crear la cuenta.');
      return;
    }

    const errors: string[] = [];
    if (!this.firstName.trim()) errors.push('El nombre es obligatorio');
    if (!this.lastName.trim()) errors.push('El apellido es obligatorio');
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(this.email.trim()))
      errors.push('Ingresa un email válido');
    if (this.username.trim().length < 3) errors.push('El usuario debe tener al menos 3 caracteres');
    if (this.password.length < 10) errors.push('La contraseña debe tener al menos 10 caracteres');
    if (!/[A-Z]/.test(this.password)) errors.push('La contraseña debe incluir una mayúscula');
    if (!/[a-z]/.test(this.password)) errors.push('La contraseña debe incluir una minúscula');
    if (!/\d/.test(this.password)) errors.push('La contraseña debe incluir un número');
    if (this.password !== this.confirmPassword) errors.push('Las contraseñas no coinciden');

    if (errors.length) {
      this.errorMessage.set(errors[0]);
      return;
    }

    this.loading.set(true);
    this.errorMessage.set('');

    this.setupService
      .initialize({
        ownerEmail: this.email.trim(),
        ownerUserName: this.username.trim(),
        ownerPassword: this.password,
        ownerConfirmPassword: this.confirmPassword,
        ownerFirstName: this.firstName.trim(),
        ownerLastName: this.lastName.trim(),
      })
      .subscribe({
        next: (res) => {
          this.loading.set(false);
          if (res.success && res.data) {
            const data = res.data;
            if (data.mfaSetupToken && data.qrCodeUri && !data.requiresEmailConfirmation) {
              this.router.navigate(['/setup/verify'], {
                queryParams: { mfa: data.mfaSetupToken, qr: data.qrCodeUri },
              });
              return;
            }
            this.created.set(data);
          } else {
            this.errorMessage.set(res.message || 'No se pudo crear la cuenta.');
          }
        },
        error: (err) => {
          this.loading.set(false);
          this.errorMessage.set(err.error?.message || err.message || 'Error de conexión');
        },
      });
  }

  goLogin(): void {
    this.router.navigate(['/login']);
  }
}
