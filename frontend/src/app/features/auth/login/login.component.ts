import { Component, signal, inject, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faShieldHalved,
  faUser,
  faRightFromBracket,
  faCircleExclamation,
  faCircleCheck,
  faSpinner,
  faArrowRight,
  faCircleInfo,
} from '@fortawesome/free-solid-svg-icons';
import { AuthService } from '../../../core/services/auth.service';
import { SetupService } from '../../../core/services/setup.service';
import { environment } from '../../../environments/environment';

interface OAuthLoginParams {
  clientId: string;
  redirectUri: string;
  scope: string;
  state: string;
  codeChallenge: string;
  codeChallengeMethod: string;
}

interface AuthorizeCodeResponse {
  code: string;
  state?: string | null;
  redirect_uri: string;
}

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, FontAwesomeModule],
  templateUrl: './login.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './login.component.scss',
})
export class LoginComponent implements OnInit {
  email = '';
  password = '';
  mfaCode = '';
  private mfaChallengeId = '';
  step = signal<1 | 2 | 3>(1);
  errorMessage = signal('');
  successMessage = signal('');
  loading = signal(false);
  showUserHint = signal(false);
  showPassHint = signal(false);

  oauth: OAuthLoginParams | null = null;
  oauthHost = '';

  /**
   * Origen real del inicio de sesión. Cuando la pantalla se abre por /oauth/authorize
   * se usa el client_id de la aplicación integrada; si no, es el dashboard administrativo.
   * Esto permite que la auditoría distinga siempre desde dónde se autenticó el usuario.
   */
  private get loginClientId(): string {
    return this.oauth?.clientId || 'auth0rize-dashboard';
  }

  readonly faShieldHalved = faShieldHalved;
  readonly faUser = faUser;
  readonly faRightFromBracket = faRightFromBracket;
  readonly faCircleExclamation = faCircleExclamation;
  readonly faCircleCheck = faCircleCheck;
  readonly faSpinner = faSpinner;
  readonly faArrowRight = faArrowRight;
  readonly faCircleInfo = faCircleInfo;

  private authService = inject(AuthService);
  private setupService = inject(SetupService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private http = inject(HttpClient);
  private readonly oauthBaseUrl = environment.apiUrl.replace(/\/api\/v1\/?$/, '');

  ngOnInit(): void {
    const reason = this.route.snapshot.queryParamMap.get('reason');
    if (reason === 'no-panel') {
      this.errorMessage.set(
        'Tu cuenta no tiene acceso al panel administrativo. Inicia sesión desde la aplicación que tienes asignada.',
      );
    }
    if (reason === 'session-expired') {
      const known =
        this.route.snapshot.queryParamMap.get('user') || this.authService.getLastKnownUser();
      if (known) {
        this.email = known;
        // Se muestra directamente la vista de contraseña (y luego el segundo factor si aplica).
        this.step.set(2);
      }
      this.errorMessage.set('Tu sesión ha expirado. Ingresa tu contraseña para continuar.');
    }
    this.readOAuthParams();
    this.checkEnvironment();
  }

  private readOAuthParams(): void {
    const params = this.route.snapshot.queryParamMap;
    const clientId = params.get('client_id');
    const redirectUri = params.get('redirect_uri');
    if (!clientId || !redirectUri) return;

    this.oauth = {
      clientId,
      redirectUri,
      scope: params.get('scope') ?? '',
      state: params.get('state') ?? '',
      codeChallenge: params.get('code_challenge') ?? '',
      codeChallengeMethod: params.get('code_challenge_method') ?? '',
    };

    try {
      this.oauthHost = new URL(redirectUri).host;
    } catch {
      this.oauthHost = redirectUri;
    }

    if (this.authService.isLoggedIn()) {
      this.completeOAuth();
    }
  }

  private completeOAuth(): void {
    if (!this.oauth) return;

    this.loading.set(true);
    this.errorMessage.set('');
    this.successMessage.set('Iniciando sesión en la aplicación solicitada…');

    const oauth = this.oauth;
    this.http
      .post<AuthorizeCodeResponse>(`${this.oauthBaseUrl}/oauth/authorize`, {
        response_type: 'code',
        client_id: oauth.clientId,
        redirect_uri: oauth.redirectUri,
        scope: oauth.scope,
        state: oauth.state,
        code_challenge: oauth.codeChallenge,
        code_challenge_method: oauth.codeChallengeMethod,
      })
      .subscribe({
        next: (res) => {
          try {
            const target = new URL(res.redirect_uri || oauth.redirectUri);
            target.searchParams.set('code', res.code);
            if (res.state) target.searchParams.set('state', res.state);
            this.authService.discardSession();
            window.location.assign(target.toString());
          } catch {
            this.loading.set(false);
            this.errorMessage.set('La URL de retorno de la aplicación no es válida.');
          }
        },
        error: (err: any) => {
          this.loading.set(false);
          this.successMessage.set('');
          this.errorMessage.set(
            err.error?.error_description ||
              err.error?.message ||
              'No se pudo completar el inicio de sesión en la aplicación solicitada.',
          );
        },
      });
  }

  private checkEnvironment(): void {
    this.setupService.health().subscribe({
      next: () => {
        this.setupService.getStatus().subscribe({
          next: (res) => {
            const s = res.data;
            if (!s) return;
            // En modo demo las cuentas las crea el seeder del backend: nunca se
            // envía al usuario a la configuración inicial (que pide el correo).
            if (s.isDemo) {
              if (!s.hasActiveSuperadmin) {
                this.errorMessage.set(
                  'Modo demo: las cuentas de demostración se están preparando. Recarga la página en unos segundos.',
                );
              }
              return;
            }
            if (!s.hasActiveSuperadmin) {
              if (s.hasPendingSuperadmin) {
                this.successMessage.set(
                  'Hay una cuenta de configuración pendiente. Revisa tu correo para continuar con la activación.',
                );
              } else {
                this.router.navigate(['/setup']);
              }
            }
          },
          error: () => {},
        });
      },
      error: () => {
        this.errorMessage.set(
          'No se pudo conectar con el servidor. Verifica que el backend esté activo.',
        );
      },
    });
  }

  onIdentify(): void {
    const value = this.email.trim();
    if (!value) {
      this.errorMessage.set('Ingresa tu email o nombre de usuario');
      return;
    }

    this.loading.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    this.authService.identify(value).subscribe({
      next: (response) => {
        this.loading.set(false);
        if (response.success && response.data?.exists) {
          this.email = value;
          this.password = '';
          this.step.set(2);
        } else {
          this.errorMessage.set('No encontramos una cuenta con ese email o usuario');
        }
      },
      error: (err: any) => {
        this.loading.set(false);
        this.errorMessage.set(err.error?.message || err.message || 'Error de conexión');
      },
    });
  }

  onSubmit(): void {
    if (!this.password) {
      this.errorMessage.set('Ingresa tu contraseña');
      return;
    }

    this.loading.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    this.authService
      .login({
        emailOrUserName: this.email,
        password: this.password,
        clientId: this.loginClientId,
      })
      .subscribe({
        next: (response) => {
          this.loading.set(false);
          if (response.success && response.data?.requiresMfa) {
            this.mfaChallengeId = response.data.mfaChallengeId || '';
            this.mfaCode = '';
            this.errorMessage.set('');
            this.step.set(3);
          } else if (response.success) {
            if (this.oauth) {
              this.completeOAuth();
            } else {
              this.router.navigate(['/dashboard']);
            }
          } else {
            this.errorMessage.set(response.message || 'Login failed');
          }
        },
        error: (err: any) => {
          this.loading.set(false);
          this.errorMessage.set(err.error?.message || err.message || 'Connection error');
        },
      });
  }

  onSubmitMfa(): void {
    const code = this.mfaCode.trim();
    if (code.length !== 6) {
      this.errorMessage.set('Ingresa el código de 6 dígitos');
      return;
    }

    this.loading.set(true);
    this.errorMessage.set('');

    this.authService
      .loginMfa({
        challengeId: this.mfaChallengeId,
        code,
        clientId: this.loginClientId,
      })
      .subscribe({
        next: (response) => {
          this.loading.set(false);
          if (response.success && response.data?.accessToken) {
            if (this.oauth) {
              this.completeOAuth();
            } else {
              this.router.navigate(['/dashboard']);
            }
          } else {
            this.errorMessage.set(response.message || 'Código incorrecto');
          }
        },
        error: (err: any) => {
          this.loading.set(false);
          this.errorMessage.set(err.error?.message || err.message || 'Error de conexión');
        },
      });
  }

  goBackMfa(): void {
    this.step.set(2);
    this.mfaCode = '';
    this.errorMessage.set('');
  }

  goBack(): void {
    this.step.set(1);
    this.password = '';
    this.errorMessage.set('');
    this.successMessage.set('');
  }

  onForgotUsername(): void {
    const value = this.email.trim();
    this.errorMessage.set('');
    this.successMessage.set('');

    if (!value.includes('@')) {
      this.errorMessage.set('Ingresa tu email para recibir las instrucciones');
      return;
    }

    this.loading.set(true);
    this.authService.forgotPassword(value).subscribe({
      next: () => {
        this.loading.set(false);
        this.successMessage.set('Si el email existe, te enviamos las instrucciones');
      },
      error: (err: any) => {
        this.loading.set(false);
        this.errorMessage.set(err.error?.message || 'Error de conexión');
      },
    });
  }

  onForgotPassword(): void {
    this.errorMessage.set('');
    this.successMessage.set('');
    this.loading.set(true);

    this.authService.forgotPassword(this.email).subscribe({
      next: () => {
        this.loading.set(false);
        this.successMessage.set('Si el email existe, te enviamos las instrucciones a tu correo');
      },
      error: (err: any) => {
        this.loading.set(false);
        this.errorMessage.set(err.error?.message || 'Error de conexión');
      },
    });
  }
}
