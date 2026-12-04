import { environment } from '../../environments/environment';

export interface SsoDesign {
  clientId: string;
  applicationName: string;
  domainName: string;
  logoUrl: string | null;
  /** HTML predeterminado por tipo de vista (`LOGIN`, `MFA`, ...). */
  pages: Record<string, string>;
}

const CACHE_KEY = 'auth0rize.portal.design';

interface CachedDesign {
  key: string;
  design: SsoDesign;
}

function readCache(): CachedDesign | null {
  const raw = sessionStorage.getItem(CACHE_KEY);
  if (!raw) return null;

  try {
    return JSON.parse(raw) as CachedDesign;
  } catch {
    sessionStorage.removeItem(CACHE_KEY);
    return null;
  }
}

function emptyDesign(clientId: string | null): SsoDesign {
  return {
    clientId: clientId ?? '',
    applicationName: '',
    domainName: '',
    logoUrl: null,
    pages: {}
  };
}

/**
 * Consulta el diseño del SSO para el cliente que abrió el portal. Si la API no
 * responde o el dominio no tiene plantillas, se usan las vistas integradas.
 */
export async function loadDesign(clientId: string | null, domain: string | null): Promise<SsoDesign> {
  const key = `${clientId ?? ''}|${domain ?? ''}`;
  const cached = readCache();
  if (cached?.key === key) return cached.design;

  try {
    const params = new URLSearchParams();
    if (clientId) params.set('clientId', clientId);
    if (domain) params.set('domain', domain);

    const response = await fetch(`${environment.apiBaseUrl}/api/v1/public/sso/config?${params.toString()}`, {
      headers: { Accept: 'application/json' }
    });
    if (!response.ok) return emptyDesign(clientId);

    const body = (await response.json()) as { data?: Record<string, unknown> } | null;
    const data = (body?.data ?? {}) as {
      clientId?: string;
      applicationName?: string;
      domainName?: string;
      logoUrl?: string | null;
      pages?: { pageType?: string; html?: string }[];
    };

    const pages: Record<string, string> = {};
    for (const page of data.pages ?? []) {
      if (!page?.pageType || !page.html) continue;
      pages[page.pageType.toUpperCase()] = page.html;
    }

    const design: SsoDesign = {
      clientId: data.clientId ?? clientId ?? '',
      applicationName: data.applicationName ?? '',
      domainName: data.domainName ?? '',
      logoUrl: data.logoUrl ?? null,
      pages
    };

    sessionStorage.setItem(CACHE_KEY, JSON.stringify({ key, design } satisfies CachedDesign));
    return design;
  } catch {
    return emptyDesign(clientId);
  }
}
