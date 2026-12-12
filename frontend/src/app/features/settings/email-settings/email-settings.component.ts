import { Component, OnInit, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faArrowLeft,
  faCircleCheck,
  faCircleExclamation,
  faPaperPlane,
  faTrashCan,
  faTriangleExclamation,
} from '@fortawesome/free-solid-svg-icons';

import {
  EmailConfigService,
  EmailConfig,
  EmailConfigPayload,
} from '../../../core/services/email-config.service';
import { AuthService } from '../../../core/services/auth.service';
import { SetupService } from '../../../core/services/setup.service';

interface Feedback {
  kind: 'ok' | 'error';
  message: string;
}

@Component({
  selector: 'app-email-settings',
  standalone: true,
  imports: [CommonModule, FormsModule, FontAwesomeModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './email-settings.component.html',
})
export class EmailSettingsComponent implements OnInit {
  private readonly emailConfigService = inject(EmailConfigService);
  private readonly setupService = inject(SetupService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  /** true = pantalla completa (flujo de registro) · false = dentro del dashboard */
  readonly standalone = this.route.snapshot.data['standalone'] === true;

  readonly faArrowLeft = faArrowLeft;
  readonly faPaperPlane = faPaperPlane;
  readonly faTrashCan = faTrashCan;
  readonly faCircleCheck = faCircleCheck;
  readonly faCircleExclamation = faCircleExclamation;
  readonly faTriangleExclamation = faTriangleExclamation;

  loading = signal(true);
  saving = signal(false);
  testing = signal(false);
  deleting = signal(false);
  configured = signal(false);
  passwordSet = signal(false);
  apiKeySet = signal(false);
  source = signal('none');
  isInitialized = signal(false);
  feedback = signal<Feedback | null>(null);
  fieldError = signal('');

  provider = 'smtp';
  host = '';
  port = 587;
  useSsl = true;
  username = '';
  password = '';
  apiKey = '';
  fromAddress = '';
  fromName = 'Auth0rize';
  testTo = '';

  private readonly presets: Record<string, { host: string; port: number }> = {
    smtp: { host: '', port: 587 },
    brevo: { host: 'api.brevo.com', port: 443 },
  };

  ngOnInit(): void {
    this.emailConfigService.get().subscribe({
      next: (res) => {
        this.apply(res.data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
    this.setupService.getStatus().subscribe({
      next: (res) => this.isInitialized.set(!!res.data?.isInitialized),
    });
  }

  get providerLabel(): string {
    return this.provider === 'brevo' ? 'Brevo (API)' : 'SMTP personalizado';
  }

  get isBrevo(): boolean {
    return this.provider === 'brevo';
  }

  onProviderChange(): void {
    const preset = this.presets[this.provider];
    if (preset) {
      this.host = preset.host;
      this.port = preset.port;
      this.useSsl = true;
    }
  }

  save(): void {
    this.feedback.set(null);
    this.fieldError.set('');

    if (!this.fromAddress.trim()) {
      this.fieldError.set('El correo remitente es obligatorio.');
      return;
    }

    if (this.isBrevo) {
      if (!this.apiKey && !this.apiKeySet()) {
        this.fieldError.set('La clave de API de Brevo es obligatoria.');
        return;
      }
    } else {
      if (!this.host.trim() || !this.username.trim()) {
        this.fieldError.set('Host y usuario SMTP son obligatorios.');
        return;
      }
      if (!this.password && !this.passwordSet()) {
        this.fieldError.set('La contraseña SMTP es obligatoria.');
        return;
      }
    }

    const payload: EmailConfigPayload = {
      provider: this.provider,
      host: this.isBrevo ? 'api.brevo.com' : this.host.trim(),
      port: this.isBrevo ? 443 : Number(this.port),
      useSsl: this.isBrevo ? true : this.useSsl,
      username: this.isBrevo ? '' : this.username.trim(),
      password: this.isBrevo ? null : this.password ? this.password : null,
      apiKey: this.isBrevo ? (this.apiKey ? this.apiKey : null) : null,
      fromAddress: this.fromAddress.trim(),
      fromName: this.fromName.trim() || 'Auth0rize',
    };

    this.saving.set(true);
    this.emailConfigService.save(payload).subscribe({
      next: (res) => {
        this.apply(res.data);
        this.password = '';
        this.apiKey = '';
        this.saving.set(false);
        this.feedback.set({
          kind: 'ok',
          message: res.message || 'Configuración de correo guardada.',
        });
      },
      error: (err) => {
        this.saving.set(false);
        this.feedback.set({
          kind: 'error',
          message: err?.error?.message || 'No se pudo guardar la configuración.',
        });
      },
    });
  }

  sendTest(): void {
    this.feedback.set(null);
    const to = this.testTo.trim();
    if (!to) {
      this.feedback.set({ kind: 'error', message: 'Indica un correo de destino para la prueba.' });
      return;
    }

    this.testing.set(true);
    this.emailConfigService.test(to).subscribe({
      next: (res) => {
        this.testing.set(false);
        this.feedback.set({
          kind: 'ok',
          message: res.data?.message || `Correo de prueba enviado a ${to}.`,
        });
      },
      error: (err) => {
        this.testing.set(false);
        this.feedback.set({
          kind: 'error',
          message: err?.error?.message || 'No se pudo enviar el correo de prueba.',
        });
      },
    });
  }

  remove(): void {
    if (!confirm('¿Borrar la configuración de correo?')) return;

    this.deleting.set(true);
    this.emailConfigService.remove().subscribe({
      next: () => {
        this.deleting.set(false);
        this.apply(null);
        this.feedback.set({ kind: 'ok', message: 'Configuración de correo eliminada.' });
      },
      error: (err) => {
        this.deleting.set(false);
        this.feedback.set({
          kind: 'error',
          message: err?.error?.message || 'No se pudo eliminar la configuración.',
        });
      },
    });
  }

  goBack(): void {
    this.router.navigate([this.authService.isLoggedIn() ? '/dashboard' : '/setup']);
  }

  private apply(data: EmailConfig | null | undefined): void {
    if (data) {
      this.provider = data.provider || 'smtp';
      this.host = data.host;
      this.port = data.port;
      this.useSsl = data.useSsl;
      this.username = data.username;
      this.fromAddress = data.fromAddress;
      this.fromName = data.fromName || 'Auth0rize';
      this.passwordSet.set(!!data.passwordSet);
      this.apiKeySet.set(!!data.apiKeySet);
      this.configured.set(!!data.configured);
      this.source.set(data.source || 'none');
    } else {
      this.provider = 'smtp';
      this.host = '';
      this.port = 587;
      this.useSsl = true;
      this.username = '';
      this.password = '';
      this.apiKey = '';
      this.fromAddress = '';
      this.fromName = 'Auth0rize';
      this.passwordSet.set(false);
      this.apiKeySet.set(false);
      this.configured.set(false);
      this.source.set('none');
    }
  }
}
