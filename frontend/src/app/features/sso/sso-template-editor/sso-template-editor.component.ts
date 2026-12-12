import {
  Component,
  ElementRef,
  inject,
  signal,
  computed,
  viewChild,
  OnInit,
  DestroyRef,
  ChangeDetectionStrategy,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faArrowLeft,
  faPlus,
  faTrash,
  faFloppyDisk,
  faCircleCheck,
  faCircleExclamation,
  faCircleXmark,
  faLayerGroup,
  faRotateLeft,
  faImage,
  faExpand,
  faCompress,
} from '@fortawesome/free-solid-svg-icons';
import { SsoService, SsoPage, SsoTemplate } from '../../../core/services/sso.service';
import { CodeEditorComponent } from '../../../shared/components/code-editor/code-editor.component';
import {
  SsoFieldRequirement,
  findMissingSsoFields,
  ssoFieldCompletions,
  ssoFieldRequirements,
  ssoPageTypeLabel,
  ssoTemplateHasCss,
  ssoTemplateSnippets,
} from './sso-template-fields';

@Component({
  selector: 'app-sso-template-editor',
  standalone: true,
  imports: [RouterLink, FontAwesomeModule, CodeEditorComponent],
  templateUrl: './sso-template-editor.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './sso-template-editor.component.scss',
})
export class SsoTemplateEditorComponent implements OnInit {
  private ssoService = inject(SsoService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private sanitizer = inject(DomSanitizer);
  private destroyRef = inject(DestroyRef);
  private currentPageId = 0;

  private readonly tailwindCdn =
    '<script src="https://cdn.jsdelivr.net/npm/@tailwindcss/browser@4" defer></script>';

  readonly faArrowLeft = faArrowLeft;
  readonly faPlus = faPlus;
  readonly faTrash = faTrash;
  readonly faFloppyDisk = faFloppyDisk;
  readonly faCircleCheck = faCircleCheck;
  readonly faCircleExclamation = faCircleExclamation;
  readonly faCircleXmark = faCircleXmark;
  readonly faLayerGroup = faLayerGroup;
  readonly faRotateLeft = faRotateLeft;
  readonly faImage = faImage;
  readonly faExpand = faExpand;
  readonly faCompress = faCompress;

  private readonly htmlEditor = viewChild<CodeEditorComponent>('htmlEditor');
  private readonly htmlEditorPanel = viewChild<ElementRef<HTMLElement>>('htmlEditorPanel');

  page = signal<SsoPage | null>(null);
  templates = signal<SsoTemplate[]>([]);
  selectedId = signal<number | null>(null);
  isNew = signal(false);
  loading = signal(false);
  saving = signal(false);
  message = signal('');
  error = signal('');

  name = signal('');
  html = signal('');
  isActive = signal(true);
  isDefault = signal(false);
  editorExpanded = signal(false);
  editorHeight = signal<number | null>(null);

  private resizeStart: { pointerY: number; height: number } | null = null;
  private removeResizeListeners: (() => void) | null = null;

  readonly pageType = computed(() => (this.page()?.pageType || 'LOGIN').toUpperCase());
  readonly pageTypeLabel = computed(() => ssoPageTypeLabel(this.pageType()));
  readonly domainName = computed(() => this.page()?.domainName?.trim() ?? '');
  readonly domainLogo = computed(() => this.page()?.domainLogoUrl?.trim() ?? '');
  readonly hasDomainLogo = computed(() => this.domainLogo().length > 0);
  readonly requiredFields = computed<SsoFieldRequirement[]>(() =>
    ssoFieldRequirements(this.pageType()),
  );
  readonly missingFields = computed<SsoFieldRequirement[]>(() =>
    findMissingSsoFields(this.pageType(), this.html()),
  );
  readonly templateHasCss = computed(() => ssoTemplateHasCss(this.html()));
  readonly templateIsValid = computed(
    () => this.missingFields().length === 0 && !this.templateHasCss(),
  );
  readonly fieldCompletions = computed(() => ssoFieldCompletions(this.pageType()));
  readonly htmlSnippets = computed(() => ssoTemplateSnippets(this.pageType()));

  previewDoc = computed<SafeHtml>(() =>
    this.sanitizer.bypassSecurityTrustHtml(this.buildPreviewDocument()),
  );

  private readonly logoFallback = '/icon.png';

  private buildPreviewDocument(): string {
    const domainLogo = this.domainLogo();
    const logoSrc = domainLogo || this.logoFallback;
    const rawHtml = this.html();
    const usesLogoToken = /{{\s*logoUrl\s*}}/i.test(rawHtml);
    const html = rawHtml.replace(/{{\s*logoUrl\s*}}/gi, logoSrc);
    const injection = this.tailwindCdn;
    const head = `<meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1">${injection}`;

    if (!html.trim()) {
      return `<!DOCTYPE html><html><head>${head}</head><body class="m-0"><div class="flex min-h-screen items-center justify-center bg-slate-900 p-6 text-center text-sm text-slate-400">La vista previa aparecerá aquí.</div></body></html>`;
    }

    const isFullDocument =
      /<!DOCTYPE/i.test(html) || /<html[\s>]/i.test(html) || /<head[\s>]/i.test(html);

    if (!isFullDocument) {
      const bodyOnly = /<body[\s>]/i.test(html)
        ? (html.match(/<body[^>]*>([\s\S]*)<\/body>/i)?.[1] ?? html)
        : html;
      const brandedBody = this.needsLogoInjection(usesLogoToken, domainLogo)
        ? this.injectLogoBlock(bodyOnly, logoSrc)
        : bodyOnly;
      return `<!DOCTYPE html><html><head>${head}</head><body class="m-0">${brandedBody}</body></html>`;
    }

    const brandedHtml = this.needsLogoInjection(usesLogoToken, domainLogo)
      ? html.replace(/<body[^>]*>/i, (match) => `${match}${this.logoBlock(logoSrc)}`)
      : html;

    if (/<\/head>/i.test(brandedHtml)) {
      return brandedHtml.replace(/<\/head>/i, `${injection}</head>`);
    }

    if (/<head[^>]*>/i.test(brandedHtml)) {
      return brandedHtml.replace(/<head[^>]*>/i, (m) => `${m}${injection}`);
    }

    if (/<html[^>]*>/i.test(brandedHtml)) {
      return brandedHtml.replace(/<html[^>]*>/i, (m) => `${m}<head>${head}</head>`);
    }

    return `<!DOCTYPE html><html><head>${head}</head><body class="m-0">${brandedHtml}</body></html>`;
  }

  /** El logo del dominio se aplica a todas las plantillas aunque no usen {{logoUrl}}. */
  private needsLogoInjection(usesLogoToken: boolean, domainLogo: string): boolean {
    return !usesLogoToken && domainLogo.length > 0;
  }

  private injectLogoBlock(bodyHtml: string, logoSrc: string): string {
    if (/<body[^>]*>/i.test(bodyHtml)) {
      return bodyHtml.replace(/<body[^>]*>/i, (match) => `${match}${this.logoBlock(logoSrc)}`);
    }
    return `${this.logoBlock(logoSrc)}${bodyHtml}`;
  }

  private logoBlock(logoSrc: string): string {
    return `<div class="pointer-events-none fixed inset-x-0 top-6 z-50 flex justify-center"><img src="${logoSrc}" alt="Logo del dominio" class="h-11 w-auto max-w-[190px] object-contain" data-domain-logo="true" /></div>`;
  }

  backQueryParams = computed<Record<string, number>>(() => {
    const domainId = this.page()?.domainId;
    const params: Record<string, number> = {};
    if (domainId) {
      params['domainId'] = domainId;
    }
    return params;
  });

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const pageId = Number(params.get('pageId'));
      if (Number.isNaN(pageId) || pageId <= 0) {
        this.router.navigate(['/sso']);
        return;
      }

      this.currentPageId = pageId;
      this.resetEditorState();
      this.loadPage(pageId);
      this.loadTemplates(pageId, true);
    });

    this.destroyRef.onDestroy(() => this.stopEditorResize());
  }

  private resetEditorState(): void {
    this.page.set(null);
    this.templates.set([]);
    this.selectedId.set(null);
    this.isNew.set(false);
    this.name.set('');
    this.html.set('');
    this.isActive.set(true);
    this.isDefault.set(false);
    this.loading.set(false);
    this.saving.set(false);
    this.message.set('');
    this.error.set('');
  }

  loadPage(pageId: number): void {
    this.ssoService.getPage(pageId).subscribe({
      next: (res) => {
        if (pageId !== this.currentPageId) {
          return;
        }
        if (res.success && res.data) {
          this.page.set(res.data);
          if (this.isNew()) {
            this.html.set(this.defaultHtml());
          }
        }
      },
    });
  }

  loadTemplates(pageId: number, autoSelect: boolean): void {
    this.loading.set(true);
    this.ssoService.getTemplatesByPage(pageId).subscribe({
      next: (res) => {
        if (pageId !== this.currentPageId) {
          return;
        }
        this.loading.set(false);
        if (res.success && res.data) {
          this.templates.set(res.data);
          if (autoSelect && res.data.length > 0) {
            const preferred = res.data.find((t) => t.isDefault) ?? res.data[0];
            this.selectTemplate(preferred.id);
          } else if (autoSelect && res.data.length === 0) {
            this.newTemplate();
          }
        }
      },
      error: () => {
        if (pageId !== this.currentPageId) {
          return;
        }
        this.loading.set(false);
        if (autoSelect) {
          this.newTemplate();
        }
      },
    });
  }

  onTemplateChange(value: string): void {
    const id = Number(value);
    if (!Number.isNaN(id) && id > 0) {
      this.selectTemplate(id);
    }
  }

  selectTemplate(id: number): void {
    this.ssoService.getTemplate(id).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          const t = res.data;
          this.selectedId.set(t.id);
          this.isNew.set(false);
          this.name.set(t.name);
          this.html.set(t.htmlTemplate);
          this.isActive.set(t.isActive);
          this.isDefault.set(t.isDefault);
          this.message.set('');
          this.error.set('');
        }
      },
    });
  }

  newTemplate(): void {
    this.selectedId.set(null);
    this.isNew.set(true);
    this.name.set('New Template');
    this.html.set(this.defaultHtml());
    this.isActive.set(true);
    this.isDefault.set(false);
    this.message.set('');
    this.error.set('');
  }

  isFieldMissing(field: SsoFieldRequirement): boolean {
    return this.missingFields().some((missing) => missing.key === field.key);
  }

  insertField(field: SsoFieldRequirement): void {
    const editor = this.htmlEditor();
    if (!editor) {
      return;
    }
    editor.insertAtCursor(`\n${field.snippet}`);
    this.error.set('');
  }

  insertLogo(): void {
    const editor = this.htmlEditor();
    if (!editor) {
      return;
    }
    editor.insertAtCursor(
      '\n<img class="mx-auto mt-16 block h-14 w-14" src="{{logoUrl}}" alt="Logo" />',
    );
    this.error.set('');
    this.message.set(
      'Logo del dominio insertado. Se reemplaza por el logo configurado en el dominio.',
    );
  }

  toggleEditorExpanded(): void {
    const expanding = !this.editorExpanded();
    this.editorHeight.set(null);
    this.editorExpanded.set(expanding);

    if (expanding) {
      setTimeout(() => {
        this.htmlEditorPanel()?.nativeElement.scrollIntoView({
          behavior: 'smooth',
          block: 'start',
        });
      }, 60);
    }
  }

  startEditorResize(event: PointerEvent): void {
    const panel = this.htmlEditorPanel()?.nativeElement;
    if (!panel || event.button !== 0) {
      return;
    }

    event.preventDefault();
    this.stopEditorResize();

    const startHeight = panel.getBoundingClientRect().height;
    this.resizeStart = { pointerY: event.clientY, height: startHeight };
    this.editorHeight.set(Math.round(startHeight));
    document.body.classList.add('editor-resizing');

    const onPointerMove = (moveEvent: PointerEvent) => {
      if (!this.resizeStart) {
        return;
      }
      const delta = moveEvent.clientY - this.resizeStart.pointerY;
      this.editorHeight.set(Math.max(240, Math.round(this.resizeStart.height + delta)));
    };
    const onPointerUp = () => this.stopEditorResize();

    this.removeResizeListeners = () => {
      window.removeEventListener('pointermove', onPointerMove);
      window.removeEventListener('pointerup', onPointerUp);
      window.removeEventListener('pointercancel', onPointerUp);
    };
    window.addEventListener('pointermove', onPointerMove);
    window.addEventListener('pointerup', onPointerUp);
    window.addEventListener('pointercancel', onPointerUp);
  }

  resetEditorHeight(): void {
    this.stopEditorResize();
    this.editorHeight.set(null);
  }

  private stopEditorResize(): void {
    this.removeResizeListeners?.();
    this.removeResizeListeners = null;
    this.resizeStart = null;
    document.body.classList.remove('editor-resizing');
  }

  save(): void {
    const pageId = this.page()?.id;
    if (!pageId) {
      return;
    }
    if (!this.name().trim()) {
      this.error.set('El nombre de la plantilla es obligatorio.');
      return;
    }

    const normalizedHtml = this.normalizeHtml(this.html());
    if (!normalizedHtml) {
      this.error.set('El HTML de la plantilla es obligatorio.');
      return;
    }

    const missing = findMissingSsoFields(this.pageType(), normalizedHtml);
    if (missing.length > 0) {
      this.error.set(
        `No se puede guardar: faltan los campos básicos de "${this.pageTypeLabel()}": ` +
          missing.map((field) => `${field.label} (name="${field.key}")`).join(', ') +
          '. Puedes insertarlos desde el panel de campos obligatorios.',
      );
      return;
    }

    if (ssoTemplateHasCss(normalizedHtml)) {
      this.error.set(
        'No se permite registrar CSS en las plantillas. Usa únicamente clases de Tailwind: elimina bloques <style>, hojas externas y atributos style.',
      );
      return;
    }

    this.saving.set(true);
    this.error.set('');
    this.message.set('');

    if (this.isNew()) {
      const req = {
        ssoPageId: pageId,
        name: this.name().trim(),
        htmlTemplate: normalizedHtml,
        isDefault: this.isDefault(),
        isActive: this.isActive(),
      };
      this.ssoService.createTemplate(req).subscribe({
        next: (res) => {
          this.saving.set(false);
          if (res.success && res.data) {
            this.message.set('Plantilla creada.');
            this.selectedId.set(res.data.id);
            this.isNew.set(false);
            this.name.set(res.data.name);
            this.html.set(res.data.htmlTemplate);
            this.isActive.set(res.data.isActive);
            this.isDefault.set(res.data.isDefault);
            this.loadTemplates(pageId, false);
          } else {
            this.error.set(res.message || 'No se pudo crear la plantilla.');
          }
        },
        error: (err) => {
          this.saving.set(false);
          this.error.set(err?.error?.message || 'No se pudo crear la plantilla.');
        },
      });
    } else {
      const id = this.selectedId();
      if (!id) {
        this.saving.set(false);
        return;
      }
      const req = {
        name: this.name().trim(),
        htmlTemplate: normalizedHtml,
        isDefault: this.isDefault(),
        isActive: this.isActive(),
      };
      this.ssoService.updateTemplate(id, req).subscribe({
        next: (res) => {
          this.saving.set(false);
          if (res.success) {
            this.message.set('Plantilla guardada.');
            this.html.set(normalizedHtml);
            if (res.data) {
              this.isActive.set(res.data.isActive);
              this.isDefault.set(res.data.isDefault);
            }
            this.loadTemplates(pageId, false);
          } else {
            this.error.set(res.message || 'No se pudo guardar la plantilla.');
          }
        },
        error: (err) => {
          this.saving.set(false);
          this.error.set(err?.error?.message || 'No se pudo guardar la plantilla.');
        },
      });
    }
  }

  restoreDefaultDesign(): void {
    this.html.set(this.defaultHtml());
    this.error.set('');
    this.message.set('Diseño por defecto restaurado. Guarda los cambios para aplicarlo.');
  }

  deleteTemplate(): void {
    const id = this.selectedId();
    if (!id) {
      return;
    }
    if (this.isDefault()) {
      this.error.set(
        'No se puede eliminar la plantilla predeterminada. Marca otra plantilla como predeterminada primero.',
      );
      return;
    }
    if (!confirm('¿Eliminar esta plantilla?')) {
      return;
    }
    const pageId = this.page()?.id;
    this.ssoService.deleteTemplate(id).subscribe({
      next: () => {
        this.message.set('Plantilla eliminada.');
        this.selectedId.set(null);
        if (pageId) {
          this.loadTemplates(pageId, true);
        }
      },
      error: (err) => {
        this.error.set(err?.error?.message || 'No se pudo eliminar la plantilla.');
      },
    });
  }

  private normalizeHtml(raw: string): string {
    let html = (raw ?? '').trim();
    if (!html) {
      return '';
    }

    const bodyMatch = html.match(/<body[^>]*>([\s\S]*?)<\/body>/i);
    if (bodyMatch) {
      html = bodyMatch[1];
    } else {
      html = html
        .replace(/<!DOCTYPE[^>]*>/gi, '')
        .replace(/<head[^>]*>[\s\S]*?<\/head>/gi, '')
        .replace(/<\/?html[^>]*>/gi, '')
        .replace(/<\/?body[^>]*>/gi, '');
    }

    return html.replace(/<\/?head[^>]*>/gi, '').trim();
  }

  private defaultHtml(): string {
    switch ((this.page()?.pageType ?? 'LOGIN').toUpperCase()) {
      case 'FORGOT_PASSWORD':
        return this.authCard(
          'Recupera tu acceso',
          'Ingresa tu correo y te enviaremos un enlace para restablecer tu contraseña',
          `<form class="pl-10 pr-10 text-right">
        <input type="email" name="email" autocomplete="email" placeholder="Correo electrónico" class="m-0 w-full rounded-md border border-neutral-200 bg-white px-4 py-2 ring-1 outline-none" />
        <div class="w-full pb-5 pl-1 pt-2 text-left">
          <a href="#" class="text-sm text-sky-600">Volver al inicio de sesión</a>
        </div>
        <div class="mt-6 flex justify-center">
          <button type="submit" class="h-10 rounded bg-[#0f172a] px-7 text-sm text-white hover:bg-[#15213b] disabled:bg-slate-600">Enviar enlace</button>
        </div>
      </form>`,
          'pb-12',
        );

      case 'RESET_PASSWORD':
        return this.authCard(
          'Restablece tu contraseña',
          'Crea una nueva contraseña para tu cuenta',
          `<form class="pl-10 pr-10 text-right">
        <input type="password" name="password" autocomplete="new-password" placeholder="Nueva contraseña" class="mb-2 w-full rounded-md border border-neutral-200 bg-white px-4 py-2 ring-1 outline-none" />
        <input type="password" name="confirmPassword" autocomplete="new-password" placeholder="Confirmar contraseña" class="m-0 w-full rounded-md border border-neutral-200 bg-white px-4 py-2 ring-1 outline-none" />
        <div class="w-full pb-5 pl-1 pt-2 text-left">
          <a href="#" class="text-sm text-sky-600">Volver al inicio de sesión</a>
        </div>
        <div class="mt-6 flex justify-center">
          <button type="submit" class="h-10 rounded bg-[#0f172a] px-7 text-sm text-white hover:bg-[#15213b] disabled:bg-slate-600">Guardar contraseña</button>
        </div>
      </form>`,
          'pb-12',
        );

      case 'MFA':
        return this.authCard(
          'Verificación en dos pasos',
          'Abre tu app de autenticación y escribe el código de 6 dígitos',
          `<form class="pl-10 pr-10 text-right">
        <input type="text" name="code" inputmode="numeric" maxlength="6" autocomplete="one-time-code" placeholder="000000" class="m-0 w-full rounded-md border border-neutral-200 bg-white px-4 py-2 text-center text-lg tracking-[0.4em] ring-1 outline-none" />
        <div class="w-full pb-5 pl-1 pt-2 text-left">
          <a href="#" class="text-sm text-sky-600">Volver</a>
        </div>
        <div class="mt-6 flex justify-center">
          <button type="submit" class="h-10 rounded bg-[#0f172a] px-7 text-sm text-white hover:bg-[#15213b] disabled:bg-slate-600">Verificar</button>
        </div>
      </form>`,
          'pb-12',
        );

      case 'ACCOUNT_CONFIRMATION':
        return this.authCard(
          'Confirma tu cuenta',
          'Revisa tu correo para activar tu cuenta',
          `<div class="mx-10 mb-6 rounded-md border border-sky-200 bg-sky-50 p-3 text-center text-sm text-sky-700">
        Hemos enviado un enlace de confirmación a tu correo electrónico.
      </div>
      <div class="mt-6 flex justify-center">
        <a href="#" class="flex h-10 items-center rounded bg-[#0f172a] px-7 text-sm text-white no-underline hover:bg-[#15213b] hover:no-underline">Ir a iniciar sesión</a>
      </div>`,
          'pb-12',
        );

      default:
        return this.authCard(
          'Inicia sesión',
          'Si eres miembro ingresa tus datos',
          `<form class="pl-10 pr-10 text-right">
        <input type="text" name="username" autocomplete="username" placeholder="Nombre de usuario o correo" class="m-0 w-full rounded-md border border-neutral-200 bg-white px-4 py-2 ring-1 outline-none" />
        <div class="w-full pb-5 pl-1 pt-2 text-left">
          <a href="#" class="text-sm text-sky-600">¿Has olvidado tu nombre de usuario?</a>
        </div>
        <div class="mt-6 flex flex-wrap items-center justify-center gap-5">
          <a href="#" class="flex h-10 items-center rounded px-7 text-sm font-semibold text-black no-underline hover:bg-blue-100 hover:no-underline">Registrarme</a>
          <button type="submit" class="h-10 rounded bg-[#0f172a] px-7 text-sm text-white hover:bg-[#15213b] disabled:bg-slate-600">Siguiente</button>
        </div>
      </form>`,
          'pb-16',
        );
    }
  }

  private authCard(
    title: string,
    subtitle: string,
    content: string,
    paddingClass = 'pb-16',
  ): string {
    return `<div class="flex min-h-screen flex-col items-center justify-center bg-slate-900 px-4 py-10">
  <div class="w-[462px] max-w-full rounded-[10px] border border-sky-700 bg-blue-50 ${paddingClass}">
    <img class="mx-auto mt-16 block h-14 w-14" src="{{logoUrl}}" alt="Logo" />
    <h1 class="mt-6 text-center text-xl text-black">${title}</h1>
    <h4 class="mb-6 mt-3 text-center text-sm text-black">${subtitle}</h4>
    ${content}
  </div>
</div>`;
  }
}
