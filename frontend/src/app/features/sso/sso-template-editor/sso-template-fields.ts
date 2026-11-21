import { CodeCompletion, CodeSnippet } from '../../../shared/components/code-editor/code-editor.component';

export interface SsoFieldRequirement {
  key: string;
  label: string;
  aliases: string[];
  snippet: string;
}

const INPUT_CLASS =
  'm-0 w-full rounded-md border border-neutral-200 bg-white px-4 py-2 ring-1 outline-none';
const CODE_CLASS =
  'm-0 w-full rounded-md border border-neutral-200 bg-white px-4 py-2 text-center text-lg tracking-[0.4em] ring-1 outline-none';

const FIELD_SNIPPETS: Record<string, string> = {
  username: `<input type="text" name="username" autocomplete="username" placeholder="Nombre de usuario o correo" class="${INPUT_CLASS}" />`,
  email: `<input type="email" name="email" autocomplete="email" placeholder="Correo electrónico" class="${INPUT_CLASS}" />`,
  password: `<input type="password" name="password" autocomplete="new-password" placeholder="Nueva contraseña" class="${INPUT_CLASS}" />`,
  confirmPassword: `<input type="password" name="confirmPassword" autocomplete="new-password" placeholder="Confirmar contraseña" class="${INPUT_CLASS}" />`,
  code: `<input type="text" name="code" inputmode="numeric" maxlength="6" autocomplete="one-time-code" placeholder="000000" class="${CODE_CLASS}" />`
};

const REQUIRED_FIELDS: Record<string, SsoFieldRequirement[]> = {
  LOGIN: [
    {
      key: 'username',
      label: 'Nombre de usuario o correo',
      aliases: ['username', 'email', 'user', 'identifier'],
      snippet: FIELD_SNIPPETS['username']
    }
  ],
  FORGOT_PASSWORD: [
    {
      key: 'email',
      label: 'Correo electrónico',
      aliases: ['email', 'username'],
      snippet: FIELD_SNIPPETS['email']
    }
  ],
  RESET_PASSWORD: [
    {
      key: 'password',
      label: 'Nueva contraseña',
      aliases: ['password', 'newpassword', 'password1'],
      snippet: FIELD_SNIPPETS['password']
    },
    {
      key: 'confirmPassword',
      label: 'Confirmar contraseña',
      aliases: ['confirmpassword', 'passwordconfirm', 'password2', 'confirm'],
      snippet: FIELD_SNIPPETS['confirmPassword']
    }
  ],
  MFA: [
    {
      key: 'code',
      label: 'Código de verificación',
      aliases: ['code', 'otp', 'totp', 'token', 'mfacode'],
      snippet: FIELD_SNIPPETS['code']
    }
  ],
  ACCOUNT_CONFIRMATION: []
};

const PAGE_TYPE_LABELS: Record<string, string> = {
  LOGIN: 'Inicio de sesión',
  FORGOT_PASSWORD: 'Recuperar contraseña',
  RESET_PASSWORD: 'Restablecer contraseña',
  MFA: 'Verificación en dos pasos',
  ACCOUNT_CONFIRMATION: 'Confirmación de cuenta'
};

const LOGO_SNIPPET =
  '<img class="mx-auto mt-16 block h-14 w-14" src="{{logoUrl}}" alt="Logo" />';

const BRANDING_SNIPPETS: CodeSnippet[] = [
  {
    label: 'Logo del dominio',
    insertText: LOGO_SNIPPET,
    detail: 'Se reemplaza por el logo configurado en el dominio'
  }
];

const BRANDING_COMPLETIONS: CodeCompletion[] = [
  {
    label: 'logo del dominio',
    detail: 'Logo configurado en el dominio',
    kind: 'snippet',
    insertText: LOGO_SNIPPET
  }
];

const GENERIC_SNIPPETS: CodeSnippet[] = [
  {
    label: 'Formulario',
    insertText: '<form class="pl-10 pr-10 text-right">\n  $$cursor$$\n</form>',
    detail: 'Contenedor de formulario'
  },
  {
    label: 'Botón de envío',
    insertText:
      '<button type="submit" class="h-10 rounded bg-[#0f172a] px-7 text-sm text-white hover:bg-[#15213b] disabled:bg-slate-600">Continuar</button>',
    detail: 'Botón submit'
  },
  {
    label: 'Enlace',
    insertText: '<a href="#" class="text-sm text-sky-600">Enlace</a>',
    detail: 'Enlace con estilo'
  },
  {
    label: 'Mensaje de ayuda',
    insertText:
      '<p class="mt-2 text-center text-sm text-gray-500">$$cursor$$</p>',
    detail: 'Texto secundario'
  }
];

export function normalizeFieldName(value: string): string {
  return (value || '').toLowerCase().replace(/[^a-z0-9]/g, '');
}

const FORBIDDEN_CSS_PATTERN = /(?:<style[\s>])|(?:<link[^>]*rel\s*=\s*["']?stylesheet)|(?:\sstyle\s*=)/i;

export function ssoTemplateHasCss(html: string): boolean {
  return FORBIDDEN_CSS_PATTERN.test(html ?? '');
}

export function ssoPageTypeLabel(pageType: string | null | undefined): string {
  const key = (pageType || 'LOGIN').toUpperCase();
  return PAGE_TYPE_LABELS[key] ?? key;
}

export function ssoFieldRequirements(pageType: string | null | undefined): SsoFieldRequirement[] {
  const key = (pageType || 'LOGIN').toUpperCase();
  return REQUIRED_FIELDS[key] ?? [];
}

export function findSsoTemplateInputNames(html: string): string[] {
  const names: string[] = [];
  const attributePattern = /(?:^|[\s"'<])(?:name|id)\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'>`]+))/gi;
  let match: RegExpExecArray | null;

  while ((match = attributePattern.exec(html ?? '')) !== null) {
    const value = match[1] ?? match[2] ?? match[3] ?? '';
    if (value.trim()) {
      names.push(normalizeFieldName(value));
    }
  }

  return names;
}

export function findMissingSsoFields(
  pageType: string | null | undefined,
  html: string
): SsoFieldRequirement[] {
  const requirements = ssoFieldRequirements(pageType);
  if (requirements.length === 0) {
    return [];
  }

  const names = new Set(findSsoTemplateInputNames(html));
  return requirements.filter(requirement =>
    !requirement.aliases.some(alias => names.has(normalizeFieldName(alias)))
  );
}

export function ssoFieldCompletions(pageType: string | null | undefined): CodeCompletion[] {
  const fieldCompletions: CodeCompletion[] = ssoFieldRequirements(pageType).flatMap(requirement =>
    requirement.aliases.map(alias => ({
      label: alias,
      detail: `Campo: ${requirement.label}`,
      kind: 'field' as const,
      insertText: alias
    }))
  );

  return [...fieldCompletions, ...BRANDING_COMPLETIONS];
}

export function ssoTemplateSnippets(pageType: string | null | undefined): CodeSnippet[] {
  const fieldSnippets = ssoFieldRequirements(pageType).map(requirement => ({
    label: `Campo: ${requirement.label}`,
    insertText: requirement.snippet,
    detail: `name="${requirement.key}"`
  }));

  return [...fieldSnippets, ...BRANDING_SNIPPETS, ...GENERIC_SNIPPETS];
}
