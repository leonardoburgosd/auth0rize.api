import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnInit,
  afterEveryRender,
  inject,
  input,
  signal,
  viewChild
} from '@angular/core';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import QRCode from 'qrcode';

import { api } from '../auth/api';
import { LoginResult, MfaSetupResult, PortalSession, SsoRequest } from '../auth/models';
import {
  AuthPageType,
  AuthPageVariant,
  messageOf,
  readDomainParam,
  readSsoRequestFromUrl,
  redirectWithCode
} from '../auth/portal';
import { saveSsoRequest } from '../auth/storage';
import {
  clearMfaChallenge,
  consumeFlash,
  readMfaChallenge,
  readSession,
  readSsoRequest,
  saveMfaChallenge,
  saveSession
} from '../auth/storage';
import { applyBranding, defaultTemplate } from '../design/templates';
import { createPortalRequest } from '../auth/portal';
import { loadDesign } from '../design/design.service';

function normalize(value: string): string {
  return (value || '').toLowerCase().replace(/[^a-z0-9]/g, '');
}

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

/**
 * Pantalla del SSO. Renderiza el HTML predeterminado de la vista (login,
 * recuperación, restablecimiento, 2FA o confirmación) y lo conecta con la API:
 * la plantilla solo aporta el diseño y los campos `name`, el portal ejecuta el
 * flujo y termina redirigiendo a la aplicación con el authorization code.
 */
@Component({
  selector: 'app-auth-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (html(); as content) {
      <div #host class="portal-page" [innerHTML]="content"></div>
    } @else {
      <div class="flex min-h-screen items-center justify-center bg-slate-50">
        <span class="h-9 w-9 animate-spin rounded-full border-2 border-slate-300 border-t-indigo-600"></span>
      </div>
    }
  `
})
export class AuthPageComponent implements OnInit {
  readonly page = input.required<AuthPageType>();
  readonly variant = input<AuthPageVariant>('default');

  private readonly sanitizer = inject(DomSanitizer);
  private readonly hostRef = viewChild<ElementRef<HTMLElement>>('host');

  readonly html = signal<SafeHtml | null>(null);

  private root: HTMLElement | null = null;
  private sso: SsoRequest | null = null;
  private flash = '';
  private mfaSetup: MfaSetupResult | null = null;
  private readonly pendingMount = signal(false);

  constructor() {
    afterEveryRender(() => {
      if (!this.pendingMount()) return;
      this.pendingMount.set(false);
      this.mount();
    });
  }

  async ngOnInit(): Promise<void> {
    this.flash = consumeFlash();

    const fromUrl = readSsoRequestFromUrl();
    if (fromUrl) saveSsoRequest(fromUrl);

    this.sso = fromUrl ?? readSsoRequest();
    if (!this.sso) {
      this.sso = await createPortalRequest();
      saveSsoRequest(this.sso);
    }

    const design = await loadDesign(this.sso.clientId, readDomainParam());
    const key = this.variant() === 'mfa-setup' ? 'MFA' : this.page();
    const template = design.pages[key] ?? defaultTemplate(this.page());

    this.html.set(this.sanitizer.bypassSecurityTrustHtml(this.clean(applyBranding(template, design))));
    this.pendingMount.set(true);
  }

  private async onSubmit(): Promise<void> {
    this.clearMessages();
    this.setLoading(true);

    try {
      switch (this.page()) {
        case 'LOGIN':
          await this.submitLogin();
          break;
        case 'FORGOT_PASSWORD':
          await this.submitForgotPassword();
          break;
        case 'RESET_PASSWORD':
          await this.submitResetPassword();
          break;
        case 'MFA':
          await (this.variant() === 'mfa-setup' ? this.submitMfaSetup() : this.submitMfa());
          break;
        case 'ACCOUNT_CONFIRMATION':
          await this.submitConfirmation();
          break;
      }
    } catch (error) {
      this.showMessage('error', messageOf(error));
    } finally {
      this.setLoading(false);
    }
  }

  /* Login ---------------------------------------------------------------- */

  private async submitLogin(): Promise<void> {
    const username = this.value('username', 'email', 'user', 'identifier');
    const passwordField = this.field('password');
    if (!username) throw new Error('Ingresa tu nombre de usuario o correo.');

    if (!passwordField) {
      // La plantilla solo tiene el campo de usuario: se resuelve en dos pasos.
      const exists = await api.identify(username);
      if (!exists) throw new Error('No encontramos una cuenta con ese usuario o correo.');

      this.revealPasswordField();
      this.showMessage('notice', 'Ingresa tu contraseña para continuar.');
      return;
    }

    const password = passwordField.value;
    if (!password) throw new Error('Ingresa tu contraseña.');

    const result = await api.login(username, password, this.sso?.clientId ?? '');
    if (result.requiresMfa) {
      saveMfaChallenge({
        challengeId: result.mfaChallengeId ?? '',
        clientId: this.sso?.clientId ?? '',
        createdAt: Date.now()
      });
      window.location.assign('/mfa');
      return;
    }

    await this.finish(result);
  }

  /* Recuperar / restablecer contraseña ---------------------------------- */

  private async submitForgotPassword(): Promise<void> {
    const email = this.value('email', 'username');
    if (!email.includes('@')) throw new Error('Ingresa el correo de tu cuenta.');

    await api.forgotPassword(email, this.sso?.clientId ?? '');
    this.showMessage(
      'notice',
      'Si el correo está registrado, enviamos las instrucciones para restablecer tu contraseña.'
    );
  }

  private async submitResetPassword(): Promise<void> {
    const params = new URLSearchParams(window.location.search);
    const token = params.get('token') ?? '';
    const userId = Number(params.get('userId') ?? 0);
    if (!token || !userId) {
      throw new Error('El enlace de restablecimiento no es válido o está incompleto.');
    }

    const password = this.value('password', 'newpassword', 'password1');
    const confirmation = this.value('confirmpassword', 'passwordconfirm', 'password2', 'confirm');
    if (password.length < 8) throw new Error('La contraseña debe tener al menos 8 caracteres.');
    if (password !== confirmation) throw new Error('Las contraseñas no coinciden.');

    await api.resetPassword(token, userId, password, confirmation);
    this.showMessage('notice', 'Tu contraseña se actualizó. Ya puedes iniciar sesión.');
  }

  /* Segundo factor ------------------------------------------------------ */

  private async submitMfa(): Promise<void> {
    const challenge = readMfaChallenge();
    if (!challenge) {
      throw new Error('Tu verificación en dos pasos expiró. Vuelve a iniciar sesión.');
    }

    const code = this.value('code', 'otp', 'totp', 'token', 'mfacode');
    if (!code) throw new Error('Ingresa el código de verificación.');

    const result = await api.loginMfa(challenge.challengeId, code, challenge.clientId || this.sso?.clientId || '');
    clearMfaChallenge();
    await this.finish(result);
  }

  private async startMfaSetup(): Promise<void> {
    const session = readSession();
    if (!session) {
      this.showMessage('error', 'Inicia sesión para configurar la verificación en dos pasos.');
      return;
    }

    this.setLoading(true);
    try {
      const setup = await api.mfaSetup(session.accessToken, session.user.sub);
      this.mfaSetup = setup;

      const qr = await QRCode.toDataURL(setup.qrCodeUri, { margin: 1, width: 320 });
      const panel = document.createElement('div');
      panel.className = 'mb-6 rounded-xl border border-slate-200 bg-slate-50 p-4 text-center';
      panel.innerHTML =
        `<img src="${qr}" alt="Código QR del segundo factor" class="mx-auto h-40 w-40" />` +
        `<p class="mt-3 text-xs font-medium uppercase tracking-wide text-slate-500">Clave manual</p>` +
        `<code class="mt-1 block break-all text-sm font-semibold text-slate-800">${escapeHtml(setup.secret)}</code>`;

      if (setup.backupCodes?.length) {
        panel.innerHTML +=
          `<p class="mt-3 text-xs font-medium uppercase tracking-wide text-slate-500">Códigos de respaldo</p>` +
          `<p class="mt-1 text-xs text-slate-600">${setup.backupCodes.map(escapeHtml).join(' · ')}</p>`;
      }

      const field = this.field('code', 'otp', 'totp', 'token', 'mfacode');
      const anchor = field?.closest('div') ?? this.root?.querySelector('form') ?? this.root;
      anchor?.insertAdjacentElement('beforebegin', panel);
    } catch (error) {
      this.showMessage('error', messageOf(error));
    } finally {
      this.setLoading(false);
    }
  }

  private async submitMfaSetup(): Promise<void> {
    const session = readSession();
    if (!session) throw new Error('Inicia sesión para configurar la verificación en dos pasos.');
    if (!this.mfaSetup) throw new Error('La configuración del segundo factor no está lista; recarga la página.');

    const code = this.value('code', 'otp', 'totp', 'token', 'mfacode');
    if (!code) throw new Error('Ingresa el código de 6 dígitos que muestra tu aplicación.');

    await api.mfaConfirm(session.accessToken, session.user.sub, this.mfaSetup.userMfaId, code);
    this.showMessage('notice', 'La verificación en dos pasos quedó activada.');
  }

  private async submitConfirmation(): Promise<void> {
    const params = new URLSearchParams(window.location.search);
    const token = params.get('token') ?? '';
    const userId = Number(params.get('userId') ?? 0);
    if (!token || !userId) throw new Error('El enlace de confirmación no es válido o está incompleto.');

    await api.confirmEmail(token, userId);
    this.showMessage('notice', 'Tu cuenta quedó confirmada. Ya puedes iniciar sesión.');
  }

  /* Final del flujo ------------------------------------------------------ */

  private async finish(result: LoginResult): Promise<void> {
    if (!result.accessToken) throw new Error('La respuesta de autenticación no incluyó un token de acceso.');
    if (!this.sso) throw new Error('Falta la configuración OAuth de la aplicación.');

    const session: PortalSession = {
      accessToken: result.accessToken,
      refreshToken: result.refreshToken ?? '',
      expiresAt: Date.now() + (result.expiresIn ?? 3600) * 1000,
      user: {
        sub: result.userId,
        email: result.email,
        userName: result.userName || null,
        firstName: result.firstName || null,
        lastName: result.lastName || null,
        emailVerified: result.isConfirmed
      }
    };
    saveSession(session);

    const code = await api.authorizeCode(result.accessToken, this.sso);
    redirectWithCode(this.sso, code);
  }

  /* Montaje del HTML ----------------------------------------------------- */

  private mount(): void {
    const host = this.hostRef()?.nativeElement;
    if (!host) return;
    this.root = host;

    host.querySelectorAll<HTMLImageElement>('img').forEach(image => {
      const src = image.getAttribute('src')?.trim() ?? '';
      if (!src || src === 'null' || src === 'undefined') image.remove();
    });

    const form = host.querySelector('form');
    const submit = () => void this.onSubmit();
    if (form) {
      form.addEventListener('submit', event => {
        event.preventDefault();
        submit();
      });
    } else {
      host.addEventListener('click', event => {
        const button = (event.target as HTMLElement).closest('button');
        if (button && !button.disabled) {
          event.preventDefault();
          submit();
        }
      });
    }

    host.addEventListener('click', event => {
      const anchor = (event.target as HTMLElement).closest('a');
      const href = anchor?.getAttribute('href') ?? '';
      if (!anchor || !href || href.startsWith('#') || /^[a-z][a-z0-9+.-]*:/i.test(href) || href.startsWith('//')) {
        return;
      }
      event.preventDefault();
      window.location.assign(href);
    });

    void this.prepare();
  }

  private async prepare(): Promise<void> {
    if (this.flash) {
      this.showMessage('error', this.flash);
      this.flash = '';
    }

    switch (this.page()) {
      case 'MFA':
        if (this.variant() === 'mfa-setup') await this.startMfaSetup();
        else if (!readMfaChallenge()) {
          this.showMessage('error', 'Tu verificación en dos pasos expiró. Vuelve a iniciar sesión.');
        }
        break;
      case 'RESET_PASSWORD':
      case 'ACCOUNT_CONFIRMATION': {
        const params = new URLSearchParams(window.location.search);
        if (!params.get('token') || !params.get('userId')) {
          this.showMessage('error', 'El enlace no es válido o está incompleto.');
        }
        break;
      }
      default:
        break;
    }
  }

  /* Utilidades ---------------------------------------------------------- */

  private field(...names: string[]): HTMLInputElement | null {
    const root = this.root;
    if (!root) return null;

    const wanted = names.map(normalize);
    const candidates = Array.from(root.querySelectorAll<HTMLInputElement>('input, textarea'));
    return (
      candidates.find(input => wanted.includes(normalize(input.getAttribute('name') || input.id || ''))) ?? null
    );
  }

  private value(...names: string[]): string {
    return (this.field(...names)?.value ?? '').trim();
  }

  private revealPasswordField(): void {
    const form = this.root?.querySelector('form') ?? this.root;
    if (!form) return;
    if (form.querySelector('[data-sso-password-revealed]')) return;

    const wrapper = document.createElement('div');
    wrapper.setAttribute('data-sso-password-revealed', '');
    wrapper.className = 'mt-4 text-left';
    wrapper.innerHTML =
      `<label class="mb-1 block text-sm font-medium text-slate-700" for="sso-password">Contraseña</label>` +
      `<input id="sso-password" name="password" type="password" autocomplete="current-password" placeholder="••••••••" ` +
      `class="w-full rounded-lg border border-slate-300 bg-white px-4 py-2.5 text-sm text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200" />`;

    const changeAccount = document.createElement('div');
    changeAccount.setAttribute('data-sso-change-account', '');
    changeAccount.className = 'mt-2 text-right text-sm';
    changeAccount.innerHTML = `<button type="button" class="text-indigo-600 hover:underline">Cambiar de cuenta</button>`;

    const button = form.querySelector<HTMLButtonElement>('button[type="submit"], button');
    if (button?.parentElement) {
      button.parentElement.insertAdjacentElement('beforebegin', wrapper);
      wrapper.insertAdjacentElement('afterend', changeAccount);
    } else {
      form.appendChild(wrapper);
      form.appendChild(changeAccount);
    }

    changeAccount.querySelector('button')?.addEventListener('click', () => {
      wrapper.remove();
      changeAccount.remove();
      const usernameField = this.field('username', 'email', 'user', 'identifier');
      if (usernameField) {
        usernameField.value = '';
        usernameField.focus();
      }
      this.clearMessages();
    });

    wrapper.querySelector('input')?.focus();
  }

  private showMessage(kind: 'error' | 'notice', text: string): void {
    const root = this.root;
    if (!root) return;

    let element = root.querySelector<HTMLElement>(`[data-sso-${kind}]`);
    if (!element) {
      element = document.createElement('p');
      element.setAttribute(`data-sso-${kind}`, '');
      element.className =
        kind === 'error'
          ? 'mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-left text-sm text-red-700'
          : 'mb-4 rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-left text-sm text-emerald-700';
      const container = root.querySelector('form') ?? root;
      container.insertBefore(element, container.firstChild);
    }
    element.textContent = text;
  }

  private clearMessages(): void {
    this.root?.querySelectorAll('[data-sso-error], [data-sso-notice]').forEach(element => {
      element.textContent = '';
    });
  }

  private setLoading(loading: boolean): void {
    const root = this.root;
    if (!root) return;

    root.querySelectorAll<HTMLButtonElement>('button').forEach(button => {
      button.disabled = loading;
      button.classList.toggle('opacity-60', loading);
      button.classList.toggle('cursor-progress', loading);
    });
    root.querySelectorAll<HTMLInputElement>('input, textarea').forEach(input => {
      input.readOnly = loading;
    });
  }

  /** Quita scripts, estilos y manejadores antes de inyectar la plantilla. */
  private clean(html: string): string {
    const template = document.createElement('template');
    template.innerHTML = html;

    template.content.querySelectorAll('script, iframe, object, embed, link, style').forEach(node => node.remove());
    template.content.querySelectorAll<HTMLElement>('*').forEach(element => {
      for (const attribute of Array.from(element.attributes)) {
        const name = attribute.name.toLowerCase();
        if (name.startsWith('on')) element.removeAttribute(attribute.name);
        if (
          (name === 'href' || name === 'src' || name === 'action') &&
          attribute.value.trim().toLowerCase().startsWith('javascript:')
        ) {
          element.removeAttribute(attribute.name);
        }
      }
    });

    return template.innerHTML;
  }
}
