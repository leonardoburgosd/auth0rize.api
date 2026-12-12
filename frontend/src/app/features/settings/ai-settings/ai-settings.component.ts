import { Component, OnInit, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faArrowLeft,
  faCircleCheck,
  faCircleExclamation,
  faEraser,
  faList,
  faPaperPlane,
  faTrashCan,
  faTriangleExclamation,
} from '@fortawesome/free-solid-svg-icons';

import {
  AiConfigService,
  AiConfig,
  AiConfigPayload,
  AiModelInfo,
} from '../../../core/services/ai-config.service';
import { AuthService } from '../../../core/services/auth.service';
import { SetupService } from '../../../core/services/setup.service';

interface Feedback {
  kind: 'ok' | 'error';
  message: string;
}

interface ProviderInfo {
  value: string;
  label: string;
  baseUrl: string;
  keyPlaceholder: string;
}

@Component({
  selector: 'app-ai-settings',
  standalone: true,
  imports: [CommonModule, FormsModule, FontAwesomeModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './ai-settings.component.html',
})
export class AiSettingsComponent implements OnInit {
  private readonly aiConfigService = inject(AiConfigService);
  private readonly setupService = inject(SetupService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  /** true = pantalla completa (flujo de registro) · false = dentro del dashboard */
  readonly standalone = this.route.snapshot.data['standalone'] === true;

  readonly faArrowLeft = faArrowLeft;
  readonly faEraser = faEraser;
  readonly faList = faList;
  readonly faPaperPlane = faPaperPlane;
  readonly faTrashCan = faTrashCan;
  readonly faCircleCheck = faCircleCheck;
  readonly faCircleExclamation = faCircleExclamation;
  readonly faTriangleExclamation = faTriangleExclamation;

  readonly providers: ProviderInfo[] = [
    {
      value: 'groq',
      label: 'Groq',
      baseUrl: 'https://api.groq.com/openai/v1',
      keyPlaceholder: 'gsk_...',
    },
    {
      value: 'cerebras',
      label: 'Cerebras',
      baseUrl: 'https://api.cerebras.ai/v1',
      keyPlaceholder: 'csk-...',
    },
    {
      value: 'openrouter',
      label: 'OpenRouter',
      baseUrl: 'https://openrouter.ai/api/v1',
      keyPlaceholder: 'sk-or-...',
    },
    {
      value: 'ollama',
      label: 'Ollama (online)',
      baseUrl: 'https://ollama.com/v1',
      keyPlaceholder: 'ollama_...',
    },
  ];

  loading = signal(true);
  saving = signal(false);
  testing = signal(false);
  deleting = signal(false);
  configured = signal(false);
  apiKeySet = signal(false);
  source = signal('none');
  isInitialized = signal(false);
  feedback = signal<Feedback | null>(null);
  fieldError = signal('');
  reply = signal('');
  testError = signal('');
  testedAt = signal('');

  /** Catálogo de modelos que devuelve el proveedor configurado. */
  models = signal<AiModelInfo[]>([]);
  loadingModels = signal(false);
  modelsError = signal('');
  /** true = el usuario eligió escribir el modelo a mano en lugar de usar el desplegable. */
  manualModel = signal(false);

  provider = 'groq';
  baseUrl = '';
  model = '';
  apiKey = '';
  isEnabled = true;
  testPrompt = 'Responde únicamente con la palabra: OK';

  /** Opción especial del desplegable para escribir el modelo manualmente. */
  readonly MANUAL_MODEL = '__manual__';

  /** Proveedor y clave que existen guardados en el servidor (para detectar cambios de proveedor). */
  private storedProvider = '';
  private hasStoredKey = false;
  /** Último modelo seleccionado antes de pasar al modo manual. */
  private modelBeforeManual = '';
  /** Modelo guardado en el servidor (para etiquetar la opción del desplegable). */
  storedModel = '';

  ngOnInit(): void {
    this.aiConfigService.get().subscribe({
      next: (res) => {
        this.apply(res.data);
        this.loading.set(false);
        if (this.apiKeySet()) this.loadModels();
      },
      error: () => this.loading.set(false),
    });
    this.setupService.getStatus().subscribe({
      next: (res) => this.isInitialized.set(!!res.data?.isInitialized),
    });
  }

  get selectedProvider(): ProviderInfo {
    return this.providers.find((p) => p.value === this.provider) ?? this.providers[0];
  }

  get keyPlaceholder(): string {
    return this.apiKeySet()
      ? 'Deja vacío para mantener la clave guardada'
      : this.selectedProvider.keyPlaceholder;
  }

  onProviderChange(): void {
    this.baseUrl = this.selectedProvider.baseUrl;
    // La clave guardada solo aplica al proveedor con el que se guardó.
    this.apiKeySet.set(this.hasStoredKey && this.storedProvider === this.provider);
    this.models.set([]);
    this.modelsError.set('');
    this.manualModel.set(false);
    if (this.apiKeySet()) this.loadModels();
  }

  onModelChange(value: string): void {
    if (value === this.MANUAL_MODEL) {
      this.modelBeforeManual = this.model;
      this.manualModel.set(true);
      this.model = '';
      return;
    }
    this.model = value;
  }

  backToSelect(): void {
    this.manualModel.set(false);
    // Si no se escribió nada, se recupera la selección anterior.
    if (!this.model.trim()) this.model = this.modelBeforeManual;
  }

  /** Pide al proveedor configurado su catálogo de modelos (usa la clave guardada si no se ha escrito una nueva). */
  loadModels(): void {
    this.modelsError.set('');
    this.loadingModels.set(true);

    this.aiConfigService
      .listModels({
        provider: this.provider,
        baseUrl: this.baseUrl.trim() || this.selectedProvider.baseUrl,
        apiKey: this.apiKey ? this.apiKey.trim() : null,
      })
      .subscribe({
        next: (res) => {
          this.loadingModels.set(false);
          const list = res.data?.models ?? [];
          this.models.set(list);
          if (!list.length) this.modelsError.set('El proveedor no devolvió modelos disponibles.');
        },
        error: (err) => {
          this.loadingModels.set(false);
          this.models.set([]);
          this.modelsError.set(
            err?.error?.message || 'No se pudo obtener la lista de modelos del proveedor.',
          );
        },
      });
  }

  save(): void {
    this.feedback.set(null);
    this.fieldError.set('');

    if (!this.baseUrl.trim()) {
      this.fieldError.set('La URL base del API es obligatoria.');
      return;
    }
    if (!this.model.trim()) {
      this.fieldError.set('El modelo es obligatorio.');
      return;
    }
    if (!this.apiKey && !this.apiKeySet()) {
      this.fieldError.set('La clave de API es obligatoria.');
      return;
    }

    const payload: AiConfigPayload = {
      provider: this.provider,
      baseUrl: this.baseUrl.trim(),
      apiKey: this.apiKey ? this.apiKey : null,
      model: this.model.trim(),
      isEnabled: this.isEnabled,
    };

    this.saving.set(true);
    this.aiConfigService.save(payload).subscribe({
      next: (res) => {
        this.apply(res.data);
        this.apiKey = '';
        this.saving.set(false);
        this.feedback.set({ kind: 'ok', message: res.message || 'Configuración de IA guardada.' });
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
    this.testError.set('');
    this.reply.set('');
    this.testedAt.set('');
    const prompt = this.testPrompt.trim();
    if (!prompt) {
      this.testError.set('Escribe un prompt para probar el modelo.');
      return;
    }

    this.testing.set(true);
    this.aiConfigService.test(prompt).subscribe({
      next: (res) => {
        this.testing.set(false);
        if (res.data?.success === false || !res.data?.reply) {
          this.testError.set(res.data?.message || 'El proveedor no devolvió respuesta.');
          return;
        }
        this.reply.set(res.data.reply);
        this.testedAt.set(
          new Date().toLocaleTimeString('es-ES', {
            hour: '2-digit',
            minute: '2-digit',
            second: '2-digit',
          }),
        );
      },
      error: (err) => {
        this.testing.set(false);
        this.testError.set(err?.error?.message || 'No se pudo consultar el proveedor de IA.');
      },
    });
  }

  clearTest(): void {
    this.testPrompt = '';
    this.reply.set('');
    this.testError.set('');
    this.testedAt.set('');
  }

  remove(): void {
    if (!confirm('¿Borrar la configuración de IA?')) return;

    this.deleting.set(true);
    this.aiConfigService.remove().subscribe({
      next: () => {
        this.deleting.set(false);
        this.apply(null);
        this.feedback.set({ kind: 'ok', message: 'Configuración de IA eliminada.' });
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

  private apply(data: AiConfig | null | undefined): void {
    if (data) {
      this.provider = data.provider || 'groq';
      this.baseUrl = data.baseUrl;
      this.model = data.model;
      this.isEnabled = data.isEnabled;
      this.apiKeySet.set(!!data.apiKeySet);
      this.configured.set(!!data.configured);
      this.source.set(data.source || 'none');
      this.storedProvider = data.provider || '';
      this.hasStoredKey = !!data.apiKeySet;
      this.storedModel = data.model || '';
      this.manualModel.set(false);
      this.modelBeforeManual = '';
    } else {
      this.provider = 'groq';
      this.baseUrl = this.providers[0].baseUrl;
      this.model = '';
      this.apiKey = '';
      this.isEnabled = true;
      this.apiKeySet.set(false);
      this.configured.set(false);
      this.source.set('none');
      this.reply.set('');
      this.testError.set('');
      this.testedAt.set('');
      this.storedProvider = '';
      this.hasStoredKey = false;
      this.storedModel = '';
      this.models.set([]);
      this.modelsError.set('');
      this.manualModel.set(false);
      this.modelBeforeManual = '';
    }
  }
}
