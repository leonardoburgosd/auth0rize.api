import {
  Component,
  inject,
  signal,
  computed,
  OnInit,
  ChangeDetectionStrategy,
} from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faCamera,
  faShield,
  faUser,
  faLock,
  faIdCard,
  faEnvelope,
  faCircleCheck,
  faXmark,
  faFloppyDisk,
  faTrash,
  faMobileScreen,
  faTriangleExclamation,
  faKey,
  faRightLeft,
} from '@fortawesome/free-solid-svg-icons';
import { AuthService } from '../../core/services/auth.service';
import { MfaService } from '../../core/services/mfa.service';
import { UserService, User } from '../../core/services/user.service';
import { AdminTransferComponent } from '../admin-transfer/admin-transfer.component';
import QRCode from 'qrcode';

type ProfileTab = 'personal' | 'security';

interface ProfileSnapshot {
  firstName: string;
  lastNamePaterno: string;
  lastNameMaterno: string;
  userName: string;
  email: string;
}

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [ReactiveFormsModule, FontAwesomeModule, AdminTransferComponent],
  templateUrl: './profile.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './profile.component.scss',
})
export class ProfileComponent implements OnInit {
  private authService = inject(AuthService);
  private mfaService = inject(MfaService);
  private userService = inject(UserService);
  private fb = inject(FormBuilder);

  readonly faCamera = faCamera;
  readonly faShield = faShield;
  readonly faUser = faUser;
  readonly faLock = faLock;
  readonly faIdCard = faIdCard;
  readonly faEnvelope = faEnvelope;
  readonly faCircleCheck = faCircleCheck;
  readonly faXmark = faXmark;
  readonly faFloppyDisk = faFloppyDisk;
  readonly faTrash = faTrash;
  readonly faMobileScreen = faMobileScreen;
  readonly faTriangleExclamation = faTriangleExclamation;
  readonly faKey = faKey;
  readonly faRightLeft = faRightLeft;

  user = computed(() => this.authService.currentUser());
  tab = signal<ProfileTab>('personal');

  profileUser = signal<User | null>(null);
  loading = signal(false);
  saving = signal(false);
  saveSuccess = signal(false);
  saveError = signal('');

  avatarUrl = signal<string | null>(null);
  private snapshot: ProfileSnapshot | null = null;

  mfaEnabled = signal(false);
  showQr = signal(false);
  qrData = signal('');
  qrImage = signal('');
  userMfaId = signal(0);
  mfaCode = signal('');
  mfaMessage = signal('');
  mfaError = signal(false);
  mfaWorking = signal(false);
  disableOpen = signal(false);
  disablePassword = signal('');
  disableCode = signal('');
  disableError = signal('');
  mfaIsSuperAdmin = signal(false);
  mfaCanDisable = signal(true);
  mfaSuperAdminCount = signal(0);

  passwordMessage = signal('');
  passwordError = signal(false);
  changingPassword = signal(false);

  profileForm = this.fb.group({
    firstName: ['', Validators.required],
    lastNamePaterno: ['', Validators.required],
    lastNameMaterno: [''],
    userName: ['', [Validators.required, Validators.pattern(/^[a-zA-Z0-9._-]+$/)]],
    email: ['', [Validators.required, Validators.email]],
  });

  passwordForm = this.fb.group({
    currentPassword: ['', Validators.required],
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', Validators.required],
  });

  ngOnInit(): void {
    this.loadProfile();
    this.loadMfaStatus();
  }

  setTab(tab: ProfileTab): void {
    this.tab.set(tab);
    this.saveSuccess.set(false);
    this.saveError.set('');
  }

  fullName = computed(() => {
    const p = this.profileUser();
    const u = this.user();
    const first = p?.firstName || u?.firstName || '';
    const last = p?.lastName || u?.lastName || '';
    return `${first} ${last}`.trim() || u?.userName || '';
  });

  displayUserName = computed(() => this.profileUser()?.userName || this.user()?.userName || '');
  displayEmail = computed(() => this.profileUser()?.email || this.user()?.email || '');

  isSuperAdmin = computed(() => {
    const p = this.profileUser();
    return (
      this.mfaIsSuperAdmin() ||
      !!p?.isSystemOwner ||
      (p?.userTypeCode || '').toUpperCase() === 'SUPERADMIN'
    );
  });

  mfaDisableAllowed = computed(() => this.mfaCanDisable() && !this.isSuperAdmin());
  mfaLocked = computed(() => this.mfaEnabled() && !this.mfaDisableAllowed());

  mfaLockMessage = computed(() => {
    const p = this.profileUser();
    if (p?.isSystemOwner) {
      return 'Eres el propietario del sistema (superadministrador). Para deshabilitar 2FA primero transfiere la propiedad a otro administrador desde el panel de Transferencia de Administrador de esta misma pestaña; al completarla pasarás a Administrador y esta opción se habilitará.';
    }
    if (this.mfaSuperAdminCount() === 1) {
      return 'Eres el único superadministrador activo. Para deshabilitar 2FA primero cambia tu rango a Administrador (sin capacidad de crear cuentas de usuario) desde Usuarios, y asegúrate de que otro superadministrador permanezca activo.';
    }
    return 'Mientras tu rango sea Superadministrador no puedes deshabilitar 2FA. Primero cambia tu rango a Administrador (sin capacidad de crear cuentas de usuario) desde Usuarios → Editar.';
  });

  roleLabel = computed(() => {
    const p = this.profileUser();
    if (p?.userTypeName) return p.userTypeName;
    const byCode: Record<string, string> = {
      SUPERADMIN: 'Super Administrador',
      ADMIN: 'Administrador',
      USER: 'Usuario',
    };
    if (p?.userTypeCode && byCode[p.userTypeCode]) return byCode[p.userTypeCode];
    const byId: Record<number, string> = {
      1: 'Super Administrador',
      2: 'Administrador',
      3: 'Usuario',
    };
    if (p && byId[p.userTypeId]) return byId[p.userTypeId];
    return 'Usuario';
  });

  initials = computed(() => {
    const parts = this.fullName().split(/\s+/).filter(Boolean);
    if (parts.length === 0) return '?';
    if (parts.length === 1) return parts[0].substring(0, 2).toUpperCase();
    return (parts[0][0] + parts[1][0]).toUpperCase();
  });

  loadProfile(): void {
    const u = this.user();
    if (!u) return;
    this.loading.set(true);
    this.userService.getById(u.userId).subscribe({
      next: (res) => {
        this.loading.set(false);
        if (res.success && res.data) {
          this.profileUser.set(res.data);
          this.patchForm(res.data);
        } else {
          this.patchFormFromAuth();
        }
      },
      error: () => {
        this.loading.set(false);
        this.patchFormFromAuth();
      },
    });
  }

  private patchFormFromAuth(): void {
    const u = this.user();
    if (!u) return;
    this.patchForm({
      firstName: u.firstName,
      lastName: u.lastName,
      userName: u.userName,
      email: u.email,
    });
  }

  private patchForm(data: {
    firstName: string;
    lastName: string;
    userName: string;
    email: string;
  }): void {
    const parts = (data.lastName || '').split(' ');
    const paterno = parts[0] || '';
    const materno = parts.slice(1).join(' ');
    this.profileForm.patchValue({
      firstName: data.firstName || '',
      lastNamePaterno: paterno,
      lastNameMaterno: materno,
      userName: data.userName || '',
      email: data.email || '',
    });
    const v = this.profileForm.value;
    this.snapshot = {
      firstName: v.firstName || '',
      lastNamePaterno: v.lastNamePaterno || '',
      lastNameMaterno: v.lastNameMaterno || '',
      userName: v.userName || '',
      email: v.email || '',
    };
  }

  cancelEdit(): void {
    if (this.snapshot) {
      this.profileForm.patchValue({ ...this.snapshot });
    }
    this.saveSuccess.set(false);
    this.saveError.set('');
  }

  saveProfile(): void {
    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }
    const u = this.user();
    if (!u) return;

    const v = this.profileForm.value;
    const lastName = [v.lastNamePaterno, v.lastNameMaterno]
      .map((s) => (s || '').trim())
      .filter(Boolean)
      .join(' ');

    const data = {
      email: v.email!,
      userName: v.userName!,
      firstName: v.firstName!,
      lastName,
      isActive: this.profileUser()?.isActive ?? true,
    };

    this.saving.set(true);
    this.saveSuccess.set(false);
    this.saveError.set('');

    this.userService.update(u.userId, data).subscribe({
      next: (res) => {
        this.saving.set(false);
        if (res.success) {
          this.saveSuccess.set(true);
          this.authService.updateCurrentUser({
            firstName: data.firstName,
            lastName: data.lastName,
            userName: data.userName,
            email: data.email,
          });
          this.profileUser.update((p) => (p ? { ...p, ...data } : p));
          this.snapshot = {
            firstName: v.firstName!,
            lastNamePaterno: v.lastNamePaterno!,
            lastNameMaterno: v.lastNameMaterno || '',
            userName: v.userName!,
            email: v.email!,
          };
        } else {
          this.saveError.set(res.message || 'No se pudieron guardar los cambios.');
        }
      },
      error: (err) => {
        this.saving.set(false);
        this.saveError.set(this.apiError(err, 'No se pudieron guardar los cambios.'));
      },
    });
  }

  onAvatarSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => this.avatarUrl.set(reader.result as string);
    reader.readAsDataURL(file);
    input.value = '';
  }

  removePhoto(): void {
    this.avatarUrl.set(null);
  }

  refreshSecurityStatus(): void {
    this.mfaMessage.set('');
    this.mfaError.set(false);
    this.disableError.set('');
    this.loadProfile();
    this.loadMfaStatus();
  }

  loadMfaStatus(): void {
    const u = this.user();
    if (!u) return;
    this.mfaService.getStatus(u.userId).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.mfaEnabled.set(!!(res.data.isEnabled && res.data.isVerified));
          this.userMfaId.set(res.data.id || 0);
          this.mfaIsSuperAdmin.set(!!res.data.isSuperAdmin);
          this.mfaCanDisable.set(res.data.canDisable !== false);
          this.mfaSuperAdminCount.set(Number(res.data.superAdminCount ?? 0));
          if (res.data.isSuperAdmin && res.data.canDisable === false) {
            this.disableOpen.set(false);
          }
        }
      },
    });
  }

  onToggleMfa(checked: boolean): void {
    if (checked) {
      if (this.mfaEnabled() || this.showQr() || this.mfaWorking()) return;
      this.disableOpen.set(false);
      this.enableMfa();
    } else {
      if (this.showQr()) {
        this.cancelQrSetup();
        return;
      }
      if (!this.mfaDisableAllowed()) {
        this.disableOpen.set(false);
        this.disablePassword.set('');
        this.disableCode.set('');
        this.disableError.set('');
        this.mfaError.set(true);
        this.mfaMessage.set(this.mfaLockMessage());
        return;
      }
      if (this.mfaEnabled()) {
        this.disableOpen.set(true);
        this.disableError.set('');
        this.disablePassword.set('');
        this.disableCode.set('');
      }
    }
  }

  enableMfa(): void {
    const u = this.user();
    if (!u) return;
    this.mfaMessage.set('');
    this.mfaError.set(false);
    this.mfaWorking.set(true);
    this.mfaService.setup({ userId: u.userId, mfaType: 'TOTP' }).subscribe({
      next: (res) => {
        this.mfaWorking.set(false);
        if (res.success && res.data) {
          this.userMfaId.set(res.data.userMfaId || 0);
          this.qrData.set(res.data.qrCodeUri || res.data.secret || '');
          this.qrImage.set('');
          if (res.data.qrCodeUri) {
            QRCode.toDataURL(res.data.qrCodeUri, { width: 180, margin: 1 })
              .then((url) => this.qrImage.set(url))
              .catch(() => this.qrImage.set(''));
          }
          this.mfaCode.set('');
          this.showQr.set(true);
          this.mfaMessage.set(
            'Escanea el código QR con tu app de autenticación y escribe el código para confirmar.',
          );
        } else {
          this.mfaError.set(true);
          this.mfaMessage.set(res.message || 'No se pudo iniciar la configuración de 2FA.');
        }
      },
      error: (err) => {
        this.mfaWorking.set(false);
        this.mfaError.set(true);
        this.mfaMessage.set(this.apiError(err, 'No se pudo iniciar la configuración de 2FA.'));
      },
    });
  }

  cancelQrSetup(): void {
    this.showQr.set(false);
    this.qrImage.set('');
    this.mfaCode.set('');
    this.mfaMessage.set('');
    this.mfaError.set(false);
  }

  confirmMfa(): void {
    const u = this.user();
    if (!u) return;
    const code = this.mfaCode().trim();
    if (code.length < 6) {
      this.mfaError.set(true);
      this.mfaMessage.set('Escribe el código de 6 dígitos.');
      return;
    }
    this.mfaWorking.set(true);
    this.mfaService.confirm({ userId: u.userId, userMfaId: this.userMfaId(), code }).subscribe({
      next: (res) => {
        this.mfaWorking.set(false);
        if (res.success) {
          this.mfaEnabled.set(true);
          this.showQr.set(false);
          this.mfaCode.set('');
          this.mfaError.set(false);
          this.mfaMessage.set('La autenticación de doble factor está activada.');
        } else {
          this.mfaError.set(true);
          this.mfaMessage.set(res.message || 'El código no es válido.');
        }
      },
      error: (err) => {
        this.mfaWorking.set(false);
        this.mfaError.set(true);
        this.mfaMessage.set(this.apiError(err, 'El código no es válido.'));
      },
    });
  }

  cancelDisable(): void {
    this.disableOpen.set(false);
    this.disablePassword.set('');
    this.disableCode.set('');
    this.disableError.set('');
  }

  confirmDisable(): void {
    const u = this.user();
    if (!u) return;
    if (!this.mfaDisableAllowed()) {
      this.disableError.set(this.mfaLockMessage());
      this.mfaError.set(true);
      this.mfaMessage.set(this.mfaLockMessage());
      return;
    }
    const password = this.disablePassword();
    const code = this.disableCode().trim();
    if (!password || code.length < 6) {
      this.disableError.set('Ingresa tu contraseña y el código de 6 dígitos.');
      return;
    }
    this.mfaWorking.set(true);
    this.disableError.set('');
    this.mfaService
      .disable({ userId: u.userId, userMfaId: this.userMfaId(), password, code })
      .subscribe({
        next: (res) => {
          this.mfaWorking.set(false);
          if (res.success) {
            this.mfaEnabled.set(false);
            this.disableOpen.set(false);
            this.disablePassword.set('');
            this.disableCode.set('');
            this.mfaError.set(false);
            this.mfaMessage.set('La autenticación de doble factor se deshabilitó.');
          } else {
            this.disableError.set(res.message || 'No se pudo deshabilitar 2FA.');
          }
        },
        error: (err) => {
          this.mfaWorking.set(false);
          this.disableError.set(this.apiError(err, 'No se pudo deshabilitar 2FA.'));
        },
      });
  }

  changePassword(): void {
    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      return;
    }
    const { currentPassword, newPassword, confirmPassword } = this.passwordForm.value;
    if (newPassword !== confirmPassword) {
      this.passwordError.set(true);
      this.passwordMessage.set('Las contraseñas no coinciden.');
      return;
    }

    this.changingPassword.set(true);
    this.passwordMessage.set('');
    this.passwordError.set(false);

    this.authService
      .changePassword({
        currentPassword: currentPassword!,
        newPassword: newPassword!,
        confirmPassword: confirmPassword!,
      })
      .subscribe({
        next: (res) => {
          this.changingPassword.set(false);
          if (res.success) {
            this.passwordError.set(false);
            this.passwordMessage.set('Tu contraseña se actualizó correctamente.');
            this.passwordForm.reset();
          } else {
            this.passwordError.set(true);
            this.passwordMessage.set(res.message || 'No se pudo cambiar la contraseña.');
          }
        },
        error: (err) => {
          this.changingPassword.set(false);
          this.passwordError.set(true);
          this.passwordMessage.set(this.apiError(err, 'No se pudo cambiar la contraseña.'));
        },
      });
  }

  private apiError(err: any, fallback: string): string {
    const errors = err?.error?.errors;
    if (errors && typeof errors === 'object') {
      const msgs = Object.values(errors).flat() as string[];
      if (msgs.length) return msgs.join(' ');
    }
    return err?.error?.message || fallback;
  }
}
