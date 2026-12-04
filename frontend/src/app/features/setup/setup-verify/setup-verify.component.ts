import { Component, signal, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faCircleExclamation,
  faCircleCheck,
  faSpinner,
  faShieldHalved
} from '@fortawesome/free-solid-svg-icons';
import QRCode from 'qrcode';
import { SetupService } from '../../../core/services/setup.service';

type VerifyState = 'loading' | 'error' | 'mfa' | 'done';

@Component({
  selector: 'app-setup-verify',
  standalone: true,
  imports: [CommonModule, FormsModule, FontAwesomeModule],
  templateUrl: './setup-verify.component.html'
})
export class SetupVerifyComponent implements OnInit {
  state = signal<VerifyState>('loading');
  message = signal('');
  errorMessage = signal('');
  qrImage = signal('');
  hasUser = signal(false);
  code = '';
  confirming = signal(false);

  private mfaSetupToken = '';

  readonly faCircleExclamation = faCircleExclamation;
  readonly faCircleCheck = faCircleCheck;
  readonly faSpinner = faSpinner;
  readonly faShieldHalved = faShieldHalved;

  private setupService = inject(SetupService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  ngOnInit(): void {
    this.setupService.getStatus().subscribe({
      next: res => {
        const s = res.data;
        this.hasUser.set(!!s && (s.hasActiveSuperadmin || s.hasPendingSuperadmin));
      },
      error: () => this.hasUser.set(false)
    });

    const params = this.route.snapshot.queryParamMap;
    const token = params.get('token');
    const mfa = params.get('mfa');
    const qr = params.get('qr');

    if (mfa) {
      this.mfaSetupToken = mfa;
      if (qr) this.renderQr(qr);
      this.message.set('Registra tu 2FA (obligatorio) para activar tu cuenta.');
      this.state.set('mfa');
      return;
    }

    if (!token) {
      this.message.set('El enlace de verificación no es válido.');
      this.state.set('error');
      return;
    }

    this.setupService.verifyLink(token).subscribe({
      next: res => {
        const d = res.data;
        if (!res.success || !d) {
          this.message.set(res.message || 'No se pudo verificar el enlace.');
          this.state.set('error');
          return;
        }
        if (d.mfaRequired && d.mfaSetupToken) {
          this.mfaSetupToken = d.mfaSetupToken;
          if (d.qrCodeUri) this.renderQr(d.qrCodeUri);
          this.message.set(d.message);
          this.state.set('mfa');
        } else {
          this.message.set(d.message);
          this.state.set('done');
        }
      },
      error: err => {
        this.message.set(err.error?.message || 'El enlace de verificación no es válido o expiró.');
        this.state.set('error');
      }
    });
  }

  private renderQr(uri: string): void {
    QRCode.toDataURL(uri, { width: 180, margin: 1 })
      .then(url => this.qrImage.set(url))
      .catch(() => this.qrImage.set(''));
  }

  confirm(): void {
    const code = this.code.trim();
    if (code.length !== 6) {
      this.errorMessage.set('Ingresa el código de 6 dígitos.');
      return;
    }

    this.confirming.set(true);
    this.errorMessage.set('');

    this.setupService.confirmMfa({ mfaSetupToken: this.mfaSetupToken, code }).subscribe({
      next: res => {
        this.confirming.set(false);
        this.message.set(res.message || 'Cuenta activada. Ya puedes iniciar sesión.');
        this.state.set('done');
      },
      error: err => {
        this.confirming.set(false);
        this.errorMessage.set(err.error?.message || err.message || 'Código incorrecto.');
      }
    });
  }

  goLogin(): void {
    const queryParams: Record<string, string> = {};
    try {
      const sp = new URLSearchParams(window.location.search);
      for (const key of ['client_id', 'redirect_uri', 'scope', 'state', 'code_challenge', 'code_challenge_method']) {
        const value = sp.get(key);
        if (value) queryParams[key] = value;
      }
    } catch {}
    this.router.navigate(['/login'], { queryParams });
  }
}
