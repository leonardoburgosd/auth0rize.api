import { Component, OnInit, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faArrowLeft,
  faCircleCheck,
  faCircleExclamation,
  faFolderOpen,
  faTrashCan,
  faTriangleExclamation,
} from '@fortawesome/free-solid-svg-icons';

import {
  StorageConfig,
  StorageConfigPayload,
  StorageConfigService,
  StorageProvider,
} from '../../../core/services/storage-config.service';

interface Feedback {
  kind: 'ok' | 'error';
  message: string;
}

interface ProviderInfo {
  value: StorageProvider;
  label: string;
  description: string;
}

@Component({
  selector: 'app-storage-settings',
  standalone: true,
  imports: [CommonModule, FormsModule, FontAwesomeModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './storage-settings.component.html',
})
export class StorageSettingsComponent implements OnInit {
  private readonly storageConfigService = inject(StorageConfigService);
  private readonly router = inject(Router);

  readonly faArrowLeft = faArrowLeft;
  readonly faCircleCheck = faCircleCheck;
  readonly faCircleExclamation = faCircleExclamation;
  readonly faFolderOpen = faFolderOpen;
  readonly faTrashCan = faTrashCan;
  readonly faTriangleExclamation = faTriangleExclamation;

  readonly providers: ProviderInfo[] = [
    {
      value: 'local',
      label: 'Carpeta local',
      description: 'Guarda los archivos en una carpeta del servidor donde se ejecuta el API.',
    },
    {
      value: 's3',
      label: 'AWS S3',
      description:
        'Usa un bucket de Amazon S3 o un servicio compatible (MinIO, Cloudflare R2, etc.).',
    },
    {
      value: 'azure',
      label: 'Azure Blob Storage',
      description: 'Guarda los archivos en un contenedor de Azure Storage.',
    },
    {
      value: 'nextcloud',
      label: 'Nextcloud',
      description: 'Conecta con Nextcloud mediante WebDAV usando usuario y app password.',
    },
  ];

  loading = signal(true);
  saving = signal(false);
  deleting = signal(false);
  configured = signal(false);
  source = signal('none');
  feedback = signal<Feedback | null>(null);
  fieldError = signal('');

  s3SecretSet = signal(false);
  azureKeySet = signal(false);
  nextcloudPasswordSet = signal(false);

  provider: StorageProvider = 'local';

  localPath = '';

  s3Bucket = '';
  s3Region = 'us-east-1';
  s3AccessKey = '';
  s3SecretKey = '';
  s3Endpoint = '';
  s3UsePathStyle = false;

  azureAccount = '';
  azureContainer = '';
  azureKey = '';
  azureEndpoint = '';

  nextcloudBaseUrl = '';
  nextcloudUsername = '';
  nextcloudPassword = '';
  nextcloudFolder = 'Auth0rize';

  isEnabled = true;

  private storedProvider = '';

  ngOnInit(): void {
    this.storageConfigService.get().subscribe({
      next: (res) => {
        this.apply(res.data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  get selectedProvider(): ProviderInfo {
    return this.providers.find((p) => p.value === this.provider) ?? this.providers[0];
  }

  get providerLabel(): string {
    return this.selectedProvider.label;
  }

  /** Solo se considera clave guardada si pertenece al proveedor actualmente seleccionado. */
  get secretIsSet(): boolean {
    if (this.provider !== this.storedProvider) return false;
    switch (this.provider) {
      case 's3':
        return this.s3SecretSet();
      case 'azure':
        return this.azureKeySet();
      case 'nextcloud':
        return this.nextcloudPasswordSet();
      default:
        return false;
    }
  }

  onProviderChange(): void {
    this.fieldError.set('');
    this.feedback.set(null);
  }

  save(): void {
    this.feedback.set(null);
    this.fieldError.set('');

    if (!this.validate()) return;

    const payload: StorageConfigPayload = {
      provider: this.provider,
      localPath: this.localPath.trim(),
      s3Bucket: this.s3Bucket.trim(),
      s3Region: this.s3Region.trim(),
      s3AccessKey: this.s3AccessKey.trim(),
      s3SecretKey: this.s3SecretKey ? this.s3SecretKey : null,
      s3Endpoint: this.s3Endpoint.trim(),
      s3UsePathStyle: this.s3UsePathStyle,
      azureAccount: this.azureAccount.trim(),
      azureContainer: this.azureContainer.trim(),
      azureKey: this.azureKey ? this.azureKey : null,
      azureEndpoint: this.azureEndpoint.trim(),
      nextcloudBaseUrl: this.nextcloudBaseUrl.trim(),
      nextcloudUsername: this.nextcloudUsername.trim(),
      nextcloudPassword: this.nextcloudPassword ? this.nextcloudPassword : null,
      nextcloudFolder: this.nextcloudFolder.trim(),
      isEnabled: this.isEnabled,
    };

    this.saving.set(true);
    this.storageConfigService.save(payload).subscribe({
      next: (res) => {
        this.apply(res.data);
        this.clearSecrets();
        this.saving.set(false);
        this.feedback.set({
          kind: 'ok',
          message: res.message || 'Configuración de archivos guardada.',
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

  remove(): void {
    if (!confirm('¿Borrar la configuración del servicio de archivos?')) return;

    this.deleting.set(true);
    this.storageConfigService.remove().subscribe({
      next: () => {
        this.deleting.set(false);
        this.apply(null);
        this.feedback.set({ kind: 'ok', message: 'Configuración de archivos eliminada.' });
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
    this.router.navigate(['/dashboard']);
  }

  private validate(): boolean {
    switch (this.provider) {
      case 'local':
        if (!this.localPath.trim()) {
          this.fieldError.set('La ruta de la carpeta local es obligatoria.');
          return false;
        }
        return true;

      case 's3':
        if (!this.s3Bucket.trim()) {
          this.fieldError.set('El bucket de S3 es obligatorio.');
          return false;
        }
        if (!this.s3Region.trim()) {
          this.fieldError.set('La región de S3 es obligatoria.');
          return false;
        }
        if (!this.s3AccessKey.trim()) {
          this.fieldError.set('La access key de S3 es obligatoria.');
          return false;
        }
        if (!this.s3SecretKey && !this.secretIsSet) {
          this.fieldError.set('La secret key de S3 es obligatoria.');
          return false;
        }
        return true;

      case 'azure':
        if (!this.azureAccount.trim()) {
          this.fieldError.set('La cuenta de Azure es obligatoria.');
          return false;
        }
        if (!this.azureContainer.trim()) {
          this.fieldError.set('El contenedor de Azure es obligatorio.');
          return false;
        }
        if (!this.azureKey && !this.secretIsSet) {
          this.fieldError.set('La clave de acceso de Azure es obligatoria.');
          return false;
        }
        return true;

      case 'nextcloud':
        if (!this.nextcloudBaseUrl.trim()) {
          this.fieldError.set('La URL base de Nextcloud es obligatoria.');
          return false;
        }
        if (!this.nextcloudUsername.trim()) {
          this.fieldError.set('El usuario de Nextcloud es obligatorio.');
          return false;
        }
        if (!this.nextcloudPassword && !this.secretIsSet) {
          this.fieldError.set('La contraseña o app password de Nextcloud es obligatoria.');
          return false;
        }
        return true;
    }
  }

  private clearSecrets(): void {
    this.s3SecretKey = '';
    this.azureKey = '';
    this.nextcloudPassword = '';
  }

  private apply(data: StorageConfig | null | undefined): void {
    if (!data) {
      this.provider = 'local';
      this.localPath = '';
      this.s3Bucket = '';
      this.s3Region = 'us-east-1';
      this.s3AccessKey = '';
      this.s3Endpoint = '';
      this.s3UsePathStyle = false;
      this.azureAccount = '';
      this.azureContainer = '';
      this.azureEndpoint = '';
      this.nextcloudBaseUrl = '';
      this.nextcloudUsername = '';
      this.nextcloudFolder = 'Auth0rize';
      this.isEnabled = true;
      this.clearSecrets();
      this.configured.set(false);
      this.source.set('none');
      this.s3SecretSet.set(false);
      this.azureKeySet.set(false);
      this.nextcloudPasswordSet.set(false);
      this.storedProvider = '';
      return;
    }

    this.provider = data.provider || 'local';
    this.localPath = data.localPath || '';
    this.s3Bucket = data.s3Bucket || '';
    this.s3Region = data.s3Region || 'us-east-1';
    this.s3AccessKey = data.s3AccessKey || '';
    this.s3Endpoint = data.s3Endpoint || '';
    this.s3UsePathStyle = !!data.s3UsePathStyle;
    this.azureAccount = data.azureAccount || '';
    this.azureContainer = data.azureContainer || '';
    this.azureEndpoint = data.azureEndpoint || '';
    this.nextcloudBaseUrl = data.nextcloudBaseUrl || '';
    this.nextcloudUsername = data.nextcloudUsername || '';
    this.nextcloudFolder = data.nextcloudFolder || 'Auth0rize';
    this.isEnabled = !!data.isEnabled;
    this.configured.set(!!data.configured);
    this.source.set(data.source || 'none');
    this.s3SecretSet.set(!!data.s3SecretSet);
    this.azureKeySet.set(!!data.azureKeySet);
    this.nextcloudPasswordSet.set(!!data.nextcloudPasswordSet);
    this.storedProvider = data.provider || '';
    this.clearSecrets();
  }
}
