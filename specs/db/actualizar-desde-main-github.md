<!--
Instrucciones:
- Una especificación por cambio pequeño. No mezcles temas.
- Esta spec documenta el comportamiento YA implementado en el código.
  Si el comportamiento cambia, actualiza esta spec en el mismo cambio.
-->

# Actualizar la aplicación verificando cambios en `main` de GitHub

- **Área**: db
- **Estado**: Borrador
- **Rama**: main
- **Fecha**: 2026-12-13

## Contexto

La aplicación ya tiene una función de actualización completa (API, servicio, trabajo en
segundo plano y aviso en el panel). La función consulta GitHub por **repositorio y rama**,
configurables, no solo por `main`.

Esta especificación fija el comportamiento requerido para el caso concreto: vigilar la
rama `main` del repositorio `leonardoburgosd/auth0rize.api` en GitHub y avisar en el panel
cuando haya una versión nueva publicada.

Lo que ya existe hoy:

- Configuración `Updates` en `backend/auth0rize.api/appsettings.json` (p. ej.
  `"Updates": { "Enabled": true, "Repository": "leonardoburgosd/auth0rize.api", "Branch": "", ... }`)
  y variables de entorno en `backend/docker-compose.yml`
  (`Updates__Enabled`, `Updates__Repository`, `Updates__Branch: main`,
  `Updates__Deployment__Mode: Manual`).
- Cliente de GitHub: `backend/auth0rize.Infrastructure/Updates/UpdateSourceClient.cs`.
- Servicio de estados: `backend/auth0rize.Infrastructure/Updates/SystemUpdateService.cs`.
- Trabajo en segundo plano: `backend/auth0rize.Infrastructure/Updates/UpdateAvailabilityWorker.cs`.
- Controlador: `backend/auth0rize.api/Controllers/UpdateController.cs`.
- Aviso en el panel: `frontend/src/app/core/services/update.service.ts` y
  `frontend/src/app/shared/layout/update-banner/`.
- Documentación de operación: sección "Actualizaciones desde GitHub" de `README.md`.

El trabajo de esta spec es **verificar** que ese comportamiento cumple lo descrito abajo.
Si algo no cumple, se corrige el código y se deja anotado en la sección Resultado.

## Objetivo

La aplicación instalada detecta, sin intervención del usuario, cuando la rama `main` de
GitHub tiene un commit más nuevo que el instalado, y avisa en el panel de administración
con el resumen de los cambios. El propietario del sistema puede descargar la versión nueva
y aplicar la actualización desde el mismo panel, según el modo de despliegue configurado.

## Fuera de alcance

- Vigilar otras ramas (`render-demo`, `develop`) como caso por defecto. La rama es
  configurable, pero el caso requerido es `main`.
- Actualizar automáticamente sin que nadie pulse un botón (sin auto-apply).
- Crear una segunda función de actualización paralela a la existente.
- Cambiar el esquema de la base de datos o crear migraciones nuevas.
- Actualizar el portal (`portal/`). El aviso vive en el panel (`frontend/`).

## Requisitos

1. **Rama vigilada por defecto**: si `Updates:Branch` está vacío, la aplicación usa
   `RENDER_GIT_BRANCH` si existe; si no, usa `main`. En Docker, `backend/docker-compose.yml`
   fija `Updates__Branch: main`.
2. **Repositorio por defecto**: `leonardoburgosd/auth0rize.api`, configurable con
   `Updates:Repository` / `Updates__Repository`.
3. **Comprobación automática**: un trabajo en segundo plano consulta GitHub al arrancar
   (tras 45 segundos) y cada `Updates:PollIntervalMinutes` minutos (por defecto 15, mínimo 5).
   Si la comprobación está deshabilitada, el trabajo no hace nada.
4. **Consulta a GitHub**: el cliente pide el último commit de la rama
   (`GET https://api.github.com/repos/{repository}/commits?sha={branch}&per_page=1`) y compara
   la versión instalada contra la publicada
   (`GET https://api.github.com/repos/{repository}/compare/{base}...{head}`).
   Usa `Updates:GitHubToken` como `Authorization: Bearer <token>` cuando está configurado.
5. **Versión instalada**: se resuelve en este orden: `Updates:CurrentVersion`,
   `RENDER_GIT_COMMIT`, el estado guardado en `updates/state.json`
   (`InstalledCommit`). En la primera comprobación sin ninguna de las tres, se registra
   como instalada la última versión publicada (solo se avisa de cambios posteriores).
6. **Detección de novedad**: hay actualización cuando el último commit publicado es distinto
   del instalado. La comparación ignora mayúsculas y usa como mínimo los primeros 7 y como
   máximo los primeros 12 caracteres del SHA.
7. **Resumen de cambios**: la comparación devuelve commits pendientes, archivos modificados
   (nombre, tipo de cambio, adiciones y eliminaciones) y migraciones nuevas
   (archivos bajo `sql/migrations/`, salvo eliminaciones). Ese resumen se guarda en
   `updates/state.json` y sobrevive a reinicios.
8. **Estados**: el estado de la actualización es uno de `Idle`, `UpToDate`, `Available`,
   `Downloading`, `Ready`, `Applying`, `Applied`, `Failed`.
9. **Aviso en el panel**: si hay versión nueva, el panel muestra el aviso
   "Nueva versión disponible" con el commit corto, la rama, el mensaje y el autor del
   último commit, el conteo de commits y archivos, la lista de archivos (si se pide verla) y
   un aviso especial cuando la versión incluye migraciones de base de datos.
10. **Omitir el aviso**: el usuario del panel puede ocultar el aviso para esa versión
    concreta (`localStorage`, clave por usuario). El aviso reaparece cuando se publica
    una versión más nueva.
11. **Descarga**: solo el propietario del sistema puede descargar. La descarga trae el paquete
    completo (`https://codeload.github.com/{repository}/tar.gz/{sha}`, máximo 256 MB),
    verifica la firma gzip y que el paquete no esté vacío, lo extrae en
    `updates/releases/{sha}/src/` sin salir de esa carpeta y sin enlaces simbólicos, y deja
    el estado en `Ready` con tamaño y conteo de archivos.
12. **Aplicación**: solo el propietario del sistema puede aplicar, y solo si la versión
    descargada (`Ready`) sigue siendo la última publicada. El resultado depende de
    `Updates:Deployment:Mode`:
    - `Manual` (por defecto): no ejecuta nada; devuelve los comandos para el servidor.
    - `Command`: ejecuta `Updates:Deployment:Command` en
      `Updates:Deployment:WorkingDirectory` (por defecto el directorio de la aplicación),
      con tiempo límite `Updates:Deployment:TimeoutSeconds` (por defecto 900) y marca el
      estado `Applied` si el comando termina bien.
    - `DeployHook`: hace `POST` a `Updates:Deployment:DeployHookUrl` (debe ser URL http/https).
13. **Cancelar**: descarta la descarga pendiente y vuelve el estado a `Available` (el aviso
    sigue visible). Solo el propietario puede hacerlo.
14. **Modo demo**: en modo demo (`Demo:Enabled`), descargar y aplicar devuelven `403`.
    Ver y comprobar sí están permitidos para usuarios del panel.
15. **Errores**: si GitHub no responde, si no hay permisos (401/404) o si se agota el límite
    de peticiones, la comprobación no rompe la aplicación: el estado queda con un mensaje
    de error visible en el panel y el aviso no aparece. Si la versión instalada no está en
    el historial de la rama, no hay comparación posible y el resumen queda vacío.

## Diseño técnico

### API

Controlador: `backend/auth0rize.api/Controllers/UpdateController.cs`
(ruta base `api/v1/Update`). Respuesta uniforme `ApiResponse<T>`.

| Método | Ruta | Permiso | Descripción |
|---|---|---|---|
| GET | `/api/v1/Update/status?refresh=` | `system.updates` (usuario de panel: `panel_access`, propietario o `SUPERADMIN`) | Estado actual. Con `refresh=true` o si el estado está vencido, consulta GitHub antes de responder. |
| POST | `/api/v1/Update/check` | `system.updates` | Consulta GitHub de inmediato y devuelve el nuevo estado. |
| POST | `/api/v1/Update/download` | `system.updates.manage` (solo propietario o `SUPERADMIN`) | Descarga y extrae el paquete de la versión nueva. `403` en modo demo. `422` si no hay versión nueva o la descarga falla. |
| POST | `/api/v1/Update/apply` | `system.updates.manage` (solo propietario o `SUPERADMIN`) | Aplica lo descargado según el modo. `403` en modo demo. `422` si no se descargó antes o hay una versión más nueva. |
| POST | `/api/v1/Update/cancel` | `system.updates.manage` (solo propietario o `SUPERADMIN`) | Descarta la descarga y vuelve a `Available`. |

Response OK de `status`/`check`/`download`/`cancel` (`ApiResponse<SystemUpdateStatusResponse>`):

```json
{
  "success": true,
  "message": null,
  "data": {
    "enabled": true,
    "repository": "leonardoburgosd/auth0rize.api",
    "branch": "main",
    "currentVersion": "a1b2c3d",
    "latestVersion": "e5f6a7b",
    "updateAvailable": true,
    "stage": "Available",
    "latestCommit": {
      "sha": "e5f6a7b00000000000000000000000000000000",
      "shortSha": "e5f6a7b",
      "message": "Fix de ejemplo",
      "authorName": "Leonardo",
      "committedAt": "2026-12-13T10:00:00Z"
    },
    "pendingCommits": 3,
    "pendingFiles": 12,
    "files": [
      { "fileName": "backend/...", "changeType": "modified", "additions": 10, "deletions": 2 }
    ],
    "commits": [],
    "migrationsPending": false,
    "migrations": [],
    "stagedSizeBytes": null,
    "stagedFileCount": 0,
    "stagedPath": null,
    "deploymentMode": "Manual",
    "instructions": "git fetch origin main\ngit merge --ff-only origin/main\n...",
    "error": null,
    "checkedAt": "2026-12-13T10:05:00Z",
    "appliedAt": null,
    "canDownload": true,
    "canApply": false
  }
}
```

### Base de datos

- No hay cambios de esquema ni migraciones nuevas.
- El estado vive en archivos: `updates/state.json` y `updates/releases/{sha}/` bajo
  `Updates:StoragePath` (por defecto `updates/`). En Docker, el volumen
  `auth0rize-updates` de `backend/docker-compose.yml` persiste esa carpeta.
- La única relación con la base de datos es informativa: el resumen marca las migraciones
  nuevas en `backend/sql/migrations/` para que se apliquen tras el despliegue.

### Interfaz

- Componente: `frontend/src/app/shared/layout/update-banner/`
  (insertado en `frontend/src/app/shared/layout/layout.component.ts`).
- Servicio: `frontend/src/app/core/services/update.service.ts`. Solo actúa si hay sesión de
  un usuario de panel (`authService.isPanelUser()`). Al iniciar, lee el estado guardado y
  lo refresca cada 5 minutos; si el API no responde, el aviso no aparece y el panel sigue.
- Sin aviso (sin sesión de panel, sin actualización o aviso omitido): no se muestra nada.
- Con aviso: título "Nueva versión disponible", commit corto en una pastilla, rama,
  mensaje y autor, resumen `N commits · M archivos · autor`.
- Botones: **Descargar actualización** (si `canDownload`), **Iniciar actualización**
  (si `canApply`), **Ver cambios** (lista de archivos con `+adiciones/-eliminaciones`) y
  **Ocultar** (solo para esa versión). Durante la acción, el botón se deshabilita y muestra
  el proceso ("Descargando…", "Iniciando…").
- Avisos especiales:
  - Migraciones: franja ámbar "Incluye N migración(es) de base de datos."
  - Descarga lista: "Descargada en el servidor (tamaño, N archivos). Lista para aplicar."
  - Modo manual al aplicar: bloque de comandos con botón "Copiar comandos".
  - Error: línea roja con el mensaje del API o del estado.
- Acciones del menú: "Buscar actualizaciones" / "Descargar actualización" /
  "Iniciar actualización" en el layout consumen el mismo servicio.

### Configuración

| Variable | Efecto |
|---|---|
| `Updates__Enabled` | Activa el aviso y la comprobación automática. |
| `Updates__Repository` | Repositorio `propietario/repositorio`. Por defecto `leonardoburgosd/auth0rize.api`. |
| `Updates__Branch` | Rama vigilada. Vacío = `RENDER_GIT_BRANCH` o `main`. |
| `Updates__CurrentVersion` | Commit instalado forzado. |
| `Updates__PollIntervalMinutes` | Minutos entre comprobaciones (mínimo 5). Por defecto 15. |
| `Updates__GitHubToken` | Token de GitHub para repositorios privados o más límite de peticiones. |
| `Updates__StoragePath` | Carpeta de estado y descargas. Por defecto `updates`. |
| `Updates__Deployment__Mode` | `Manual`, `Command` o `DeployHook`. |
| `Updates__Deployment__Command` / `Updates__Deployment__WorkingDirectory` | Comando y carpeta del modo `Command`. |
| `Updates__Deployment__DeployHookUrl` | URL del Deploy Hook del alojamiento (modo `DeployHook`). |
| `Updates__Deployment__TimeoutSeconds` | Tiempo máximo del comando. Por defecto 900. |

## Criterios de aceptación

- [ ] Con `Updates__Enabled=true` y rama `main`, la API consulta automáticamente la rama
      `main` de `leonardoburgosd/auth0rize.api` al arrancar y cada 15 minutos, sin que
      nadie abra el panel.
- [ ] El panel muestra el aviso "Nueva versión disponible" con commit corto, rama, mensaje,
      autor, conteo de commits y archivos, y la lista de cambios, cuando el último commit
      de `main` es más nuevo que el instalado.
- [ ] Si la versión incluye archivos en `backend/sql/migrations/`, el aviso lo indica.
- [ ] "Descargar actualización" trae el paquete completo al servidor
      (`updates/releases/{sha}/`) y el estado pasa a `Ready`; solo puede hacerlo el
      propietario del sistema.
- [ ] "Iniciar actualización" actúa según `Updates__Deployment__Mode`: en `Manual` muestra
      los comandos sin ejecutar nada; en `Command` ejecuta el comando configurado; en
      `DeployHook` llama a la URL configurada. Solo puede hacerlo el propietario.
- [ ] Un usuario de panel que no es propietario no puede descargar ni aplicar (el API
      responde `403` y los botones no aparecen).
- [ ] En modo demo, descargar y aplicar devuelven `403`.
- [ ] Al ocultar el aviso, este no reaparece para esa misma versión, y sí reaparece
      cuando se publica un commit más nuevo.
- [ ] Si GitHub no responde o se agota el límite, el panel no se rompe: el estado muestra
      el error y no aparece ningún aviso falso de actualización.
- [ ] El estado (`updates/state.json`) y la descarga sobreviven a un reinicio del servicio.

## Verificación

> Nota: `auth0rize.Tests` no compila hoy por un error previo y ajeno a esta función
> (`OAuthApplicationServiceTests.cs(17,20): error CS7036`, falta el parámetro
> `applicationAccess`). Por eso la verificación unitaria de esta función se hace con
> `dotnet build` de la API y pasos manuales. Cuando ese error se corrija, se debe agregar
> una prueba del servicio de actualizaciones y quitar esta nota.

1. Compilar la API:
   `dotnet build backend/auth0rize.api/auth0rize.api.csproj --nologo`
   (requiere el SDK de .NET 10; ver el resultado en la sección Resultado).
2. Levantar la pila: `docker compose -f backend/docker-compose.yml up -d --build`
   (la API queda en `http://localhost:5000` con `Updates__Branch: main`).
3. Sin sesión: `curl http://localhost:5000/api/v1/update/status` responde `401`.
4. Con sesión de usuario de panel:
   `curl -H "Authorization: Bearer <token>" http://localhost:5000/api/v1/update/status`
   responde `200` con `"branch": "main"`, `"repository": "leonardoburgosd/auth0rize.api"`
   y `checkedAt` reciente.
5. Forzar comprobación: `POST /api/v1/update/check` con el token devuelve el estado
   actualizado tras consultar GitHub.
6. En el panel (navegador, `http://localhost:5000` o `http://localhost:4200`), entrar con un
   usuario de panel y confirmar el aviso de nueva versión o la ausencia de aviso si
   `latestVersion` coincide con `currentVersion`.
7. Con un usuario de panel que no es propietario, **Descargar actualización** e
   **Iniciar actualización** no aparecen y `POST /api/v1/update/download` responde `403`.
8. Con el propietario: pulsar **Descargar actualización**, confirmar el aviso de descarga
   lista y luego **Iniciar actualización**; en modo `Manual` deben aparecer los comandos
   (`git fetch origin main`, `git merge --ff-only origin/main`, ...).
9. En modo demo (`Demo__Enabled=true`), repetir el punto 8 y confirmar `403`.
10. Pulsar **Ocultar**: el aviso desaparece. Cargar de nuevo el panel: sigue oculto. Publicar
    un commit nuevo en `main` y comprobar que el aviso reaparece.
11. Reiniciar el servicio (`docker compose -f backend/docker-compose.yml restart api`) y
    confirmar que el estado no se pierde (el aviso y, si aplica, la descarga lista siguen).

## Resultado

<Completar al implementar o verificar: qué se compiló, qué se probó en el panel y qué no
se pudo probar (por ejemplo, `auth0rize.Tests` por el error previo anotado arriba).>
