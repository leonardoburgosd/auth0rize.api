# SDD en Auth0rize — reglas de trabajo

SDD significa *Spec-Driven Development* (desarrollo guiado por especificación).

## Idea
1. Escribes una especificación corta y clara.
2. Implementas solo lo que la especificación pide.
3. Verificas el resultado contra la especificación.

La especificación es la fuente de verdad del cambio. Si una idea nueva aparece durante la implementación, vuelve a la especificación: actualízala o crea otra.

## Estructura

```text
specs/
  README.md            # este archivo
  _template.md         # plantilla para copiar
  auth/                # login, MFA, sesiones, refresh token
  users/               # usuarios, roles, dominios, compañías
  applications/        # aplicaciones, redirect URIs, scopes
  sso/                 # SSO, portal, páginas y plantillas
  db/                  # cambios de base de datos o migraciones
```

Reglas de estructura:
- Una especificación por cambio pequeño.
- No mezcles varios temas en un solo archivo.
- Si un cambio toca varias áreas (por ejemplo SSO + API), pon la especificación en el área principal y referencia las otras en el diseño técnico.

## Flujo por cambio

1. **Definir**: crea `specs/<area>/<cambio>.md` copiando `_template.md`.
2. **Aprobar**: revisa la especificación antes de tocar código. Estado: `Aprobada`.
3. **Implementar** en este orden:
   - Dominio y contratos (`backend/auth0rize.Domain`, DTOs de `backend/auth0rize.Application`).
   - Lógica de negocio (`backend/auth0rize.Application`).
   - Datos (`backend/auth0rize.Infrastructure`; SQL en `backend/sql/migrations/` si hace falta).
   - Endpoint (`backend/auth0rize.api`).
   - Interfaz (`frontend/` o `portal/`).
   - Pruebas (`backend/auth0rize.Tests`, o prueba manual definida en la especificación).
4. **Verificar**: ejecuta solo las pruebas o comprobaciones que cubren este cambio.
5. **Cerrar**: marca la especificación como `Implementada` y anota qué se verificó y cómo.

## Reglas prácticas

- No empieces código sin una especificación aprobada.
- Si el cambio toca la base de datos, la especificación debe nombrar la migración nueva en `backend/sql/migrations/` (número y nombre de archivo).
- Si el cambio toca un endpoint, la especificación debe incluir: ruta, método, permiso necesario, ejemplo de request y ejemplo de response (incluido el error principal).
- Si el cambio toca login o SSO, la especificación debe cubrir `frontend/`, `portal/` y la API cuando aplique.
- Un cambio está **listo** solo cuando todos los criterios de aceptación pasan.

## Estados de una especificación

| Estado | Significado |
|---|---|
| `Borrador` | En revisión. No se implementa todavía. |
| `Aprobada` | Lista para implementar. |
| `Implementada` | Código hecho y criterios de aceptación verificados. |

## Primer uso (piloto)

Elige un cambio real y pequeño (un ajuste de un endpoint o una pantalla), escribe su especificación con la plantilla e impleméntalo siguiendo el flujo. Usa ese resultado para ajustar la plantilla antes de aplicar SDD a cambios grandes.
