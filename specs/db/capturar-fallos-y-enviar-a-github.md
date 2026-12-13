<!--
Instrucciones:
- Una especificación por cambio pequeño. No mezcles temas.
- Esta spec describe un comportamiento NUEVO. Hoy la app solo escribe
  los errores en el log local. No existe ningún envío a GitHub de fallos.
  Si el comportamiento cambia en la implementación, actualiza esta spec
  en el mismo cambio.
-->

# Capturar fallos de la aplicación y enviarlos a GitHub

- **Área**: db
- **Estado**: Borrador
- **Rama**: main
- **Fecha**: 2026-12-13

## Contexto

Hoy los fallos **sí se detectan y se escriben en el log**, pero nadie los ve fuera del
servidor. No hay nada que los envíe a GitHub para poder verificarlos.

Lo que ya existe:

- `ExceptionHandlingMiddleware`
  (`backend/auth0rize.api/Middleware/ExceptionHandlingMiddleware.cs`): captura toda
  excepción no controlada de la petición, la escribe con `LogError` y responde en JSON.
  - Excepciones de dominio (`ValidationException`, `NotFoundException`,
    `UnauthorizedException`, `ForbiddenException`, `ConflictException`,
    `DomainException` en `backend/auth0rize.Domain/Exceptions/`): se traducen a
    422/404/401/403/409/400 con su código y mensaje.
  - Cualquier otra excepción: `500 INTERNAL_ERROR` con mensaje genérico
    ("An unexpected error occurred.").
- `RequestLoggingMiddleware` y `CorrelationIdMiddleware`: escriben el inicio y el fin de
  cada petición con `X-Correlation-Id`, método, ruta, código de respuesta y duración.
- Serilog (`backend/auth0rize.api/Program.cs`, configuración en
  `backend/auth0rize.api/appsettings.json`): escribe en consola y en archivo
  `logs/sso-.log` (rotación diaria, 30 archivos). El `try/catch` de `Program.cs` captura
  un fallo fatal al arrancar y lo escribe con `Log.Fatal`.
- **Huecos actuales**: ningún error de fondo (trabajos en segundo plano, arranque) llega
  a un sitio visible; la respuesta JSON no incluye el `correlationId`; el frontend no
  tiene un `ErrorHandler` global (solo `console.error` en `frontend/src/main.ts`), así
  que un error de JavaScript/TypeScript en el panel o en el portal **no se detecta ni se
  registra**.

Esta especificación define el comportamiento requerido: detectar el fallo en el momento
en que ocurre, describir **qué falló**, y enviar esa descripción al repositorio de
GitHub para poder verificarla.

## Objetivo

Cuando la aplicación falle —en la API, en un trabajo en segundo plano o en el navegador
(panel y portal)— el sistema:

1. Detecta el fallo en el momento en que ocurre.
2. Lo guarda en el log local como hoy.
3. Lo envía a GitHub como una **issue privada** en el repositorio del proyecto, con una
   descripción suficiente para reproducir y verificar el fallo.
4. No empeora la respuesta al usuario: el fallo de GitHub nunca rompe la petición ni el
   trabajo que ya falló.

## Fuera de alcance

- Corregir automáticamente el fallo.
- Enviar información sensible: contraseñas, tokens, claves de cifrado, datos personales
  de usuarios o el cuerpo de las peticiones. Si hay duda, no se envía.
- Servicios externos de monitoreo (Sentry, Application Insights, etc.). El destino es
  GitHub, como pide el proyecto.
- Cambiar el esquema de la base de datos o crear migraciones nuevas.
- Reemplazar Serilog como registro local. Serilog sigue siendo la fuente de verdad local;
  GitHub recibe una copia resumida para verificar.
- Publicar issues públicas con trazas internas. Las issues se crean con un token de
  servidor y el repositorio debe ser privado para que no se filtren.

## Requisitos

### Detección

1. **API, excepción no controlada**: toda excepción que llegue a
   `ExceptionHandlingMiddleware` (código 500) genera un reporte. Las excepciones de
   dominio ya conocidas (422/404/401/403/409/400) **no** generan reporte por defecto:
   son respuestas normales de negocio, no fallos.
2. **Trabajos en segundo plano**: una excepción no controlada en un trabajo en segundo
   plano (por ejemplo `UpdateAvailabilityWorker`) genera un reporte, y el trabajo
   sigue funcionando en el siguiente ciclo en vez de terminar.
3. **Respuesta 5xx por estado**: si una petición termina con código 5xx sin excepción
   capturada, también genera un reporte (con el código y la ruta).
4. **Arranque**: un fallo fatal en `Program.cs` (antes de que la API responda) genera un
   reporte si el token está configurado; si no se puede enviar, el fallo queda en el log
   y el proceso termina como hoy.
5. **Frontend (panel y portal)**: cada aplicación Angular registra un `ErrorHandler`
   global y un interceptor de HTTP que detecta:
   - errores de ejecución de JavaScript/TypeScript no capturados;
   - respuestas HTTP 5xx y errores de red (sin conexión) del API.
   El reporte viaja a la API (no directo a GitHub) para que el token de GitHub nunca
   esté en el navegador.

### Contenido del reporte

6. Cada reporte incluye, como mínimo:
   - título corto: tipo de fallo + ruta o componente (ejemplo:
     `[500] POST /api/v1/user — InvalidOperationException`);
   - fecha y hora (UTC) del fallo;
   - origen: `api`, `worker` o `frontend` (con el nombre de la app: panel o portal);
   - versión instalada (commit corto, resoluble como en la spec de actualizaciones) y
     entorno (`Development`/`Production`, sin secretos);
   - ruta y método HTTP, código de respuesta y `X-Correlation-Id`;
   - tipo de excepción, mensaje y pila de llamadas (stack trace) si existe;
   - en frontend: ruta de la página, mensaje del error y, si es HTTP, el código y la
     ruta del API (nunca el cuerpo de la petición ni la respuesta);
   - número de ocurrencias en la ventana de agrupación (ver requisito 8).
7. **Sin datos sensibles**: el reporte nunca incluye contraseñas, tokens (`Authorization`,
   JWT, claves de cifrado), cuerpos de petición/respuesta, correos ni nombres de
   usuarios. El mensaje y la pila se limpian de esas claves conocidas antes de enviar.
8. **Agrupación (anti-spam)**: fallos iguales (mismo tipo de excepción y misma ruta o
   componente) dentro de una ventana de 10 minutos se agrupan en **una** issue. La issue
   se actualiza con un comentario `Ocurrencias: N — última vez: <fecha>` en vez de crear
   issues nuevas. Si la misma issue está cerrada, se crea una nueva.

### Envío a GitHub

9. El envío crea (o actualiza) una **issue** en `leonardoburgosd/auth0rize.api`, en el
   inglés técnico habitual de GitHub, con etiquetas `bug` y `auto-error`:
   - `POST https://api.github.com/repos/{repository}/issues`
     con `title` y `body`;
   - `POST https://api.github.com/repos/{repository}/issues/{number}/comments`
     para ocurrencias posteriores del mismo fallo;
   - cabeceras `Accept: application/vnd.github+json`,
     `X-GitHub-Api-Version: 2022-11-28` y `Authorization: Bearer <token>`, igual que
     `UpdateSourceClient`.
10. **Configuración** (nueva sección `ErrorReporting` en `appsettings.json`, sobrescribible
    por variables de entorno):
    - `ErrorReporting__Enabled` (por defecto `false`): si está en `false`, no se envía
       nada a GitHub; el log local sigue funcionando como hoy.
    - `ErrorReporting__Repository` (por defecto `leonardoburgosd/auth0rize.api`).
    - `ErrorReporting__GitHubToken`: token de servidor con permiso mínimo para crear
      issues. **Nunca** en el repositorio ni en el navegador; solo por variable de
      entorno.
    - `ErrorReporting__Environment`: valor por defecto, el entorno de la aplicación.
    - Sin token configurado, el envío se omite y se escribe un aviso en el log.

### API de recepción (solo frontend)

11. `POST /api/v1/diagnostics/client-error` recibe el reporte del navegador:
    - Permiso: usuario del panel autenticado para el panel; para el portal, la ruta es
      pública pero solo acepta el resumen mínimo (sin datos de usuario) y está sujeta a
      rate limiting por IP, igual que el resto de la API.
    - Request:
      ```json
      {
        "source": "frontend",
        "app": "panel",
        "message": "Cannot read properties of undefined",
        "url": "/users",
        "httpStatus": 500,
        "apiPath": "/api/v1/user"
      }
      ```
    - Response OK `200`: `ApiResponse` con `success: true`. El endpoint **nunca** devuelve
      el detalle interno del fallo al navegador.
    - Si el envío a GitHub falla, el endpoint responde `200` igualmente y el fallo de
      envío queda en el log local (el usuario no ve un segundo error por el primero).

### Robustez

12. El envío requiere las aprobaciones HTTP de Server (todo el destino de GitHub incluido);
    por eso el envío se hace con `HttpClient` del servidor, no desde el navegador.
    Un timeout (30 s, como en `UpdateSourceClient`), un `401/404` o el límite de
    peticiones de GitHub **no** rompen la petición original ni terminan el trabajo en
    segundo plano: el fallo de envío se registra en el log con un aviso (repositorio,
    token o límite) y el reporte se descarta.
13. El envío es **asíncrono y en segundo plano**: nunca bloquea la respuesta al usuario.
    Si hay cola, lo más reciente tiene prioridad y los reportes viejos se descartan
    (máximo 100 en cola) para no crecer sin límite.
14. Sin red o con GitHub caído, el log local conserva el detalle completo: la verificación
    en GitHub es una copia, nunca la única fuente.
15. **Modo demo**: el endpoint de recepción funciona igual, pero el envío a GitHub respeta
    `ErrorReporting__Enabled` y el token configurado en ese despliegue.

## Diseño técnico

### API

| Método | Ruta | Permiso | Descripción |
|---|---|---|---|
| POST | `/api/v1/diagnostics/client-error` | Panel: `system.updates` basta (usuario de panel). Portal: público con rate limit por IP. | Recibe el resumen de un fallo del navegador y lo reenvía a GitHub si `ErrorReporting` está activo. Devuelve siempre `200` si el resumen es válido. |

No hay endpoints nuevos para la API ni para los trabajos en segundo plano: el reporte
nace dentro del servidor.

Archivos que cambian:
- `backend/auth0rize.api/Middleware/ExceptionHandlingMiddleware.cs`: al detectar una
  excepción `500`, además de responder, publica el reporte en la cola de reportes. La
  respuesta JSON gana el campo `correlationId` para poder cruzar panel ↔ log ↔ issue.
- `RequestLoggingMiddleware`: si la respuesta es `5xx`, publica el reporte con código,
  ruta y `correlationId`.
- `backend/auth0rize.api/Program.cs`: el `catch` fatal publica el reporte de arranque.
- Nuevo `backend/auth0rize.Infrastructure/Diagnostics/`: opciones `ErrorReporting`,
  cliente de GitHub (`issues`), servicio de agrupación y cola, y trabajo en segundo
  plano que vacía la cola (mismo patrón que `Updates/`).
- Nuevo controlador `backend/auth0rize.api/Controllers/DiagnosticsController.cs` para la
  ruta de recepción del frontend.
- `backend/auth0rize.api/Configuration/DependencyInjection.cs`: registro del cliente,
  del servicio y del trabajo en segundo plano; política `diagnostics.report` para el
  panel (usuario de panel: `panel_access`, propietario o `SUPERADMIN`, igual que
  `system.updates`).

### Base de datos

- Sin cambios de esquema ni migraciones.
- La agrupación en memoria es suficiente para la ventana de 10 minutos. El contador de
  ocurrencias de una issue se mantiene en memoria; al reiniciar el servicio arranca en
  cero y la próxima ocurrencia crea un comentario nuevo en la issue existente si GitHub
  la encuentra por búsqueda, o una issue nueva si no.
- La búsqueda de la issue existente usa la API de GitHub
  (`GET /repos/{repository}/issues?state=open&labels=auto-error`) filtrando por la
  huella del fallo (tipo + ruta) incluida en el título. Sin token o sin red, no se busca:
  se crea la issue directamente (si el envío funciona) o se descarta con aviso en el log.

### Interfaz

- Panel (`frontend/`): nuevo `ErrorHandler` global en
  `frontend/src/app/core/` registrado en `app.config.ts`, más un interceptor HTTP que
  envía a `POST /api/v1/diagnostics/client-error` ante `5xx` o error de red. El envío se
  agrupa en el cliente (mismo error dentro de 1 minuto no se reenvía) y nunca muestra
  un mensaje al usuario por este fallo.
- Portal (`portal/`): el mismo `ErrorHandler` global en su arranque
  (`portal/src/main.ts`) con el destino público de la ruta. En el portal solo se envía
  el resumen mínimo (mensaje, ruta de la página y código HTTP); sin usuario ni datos.
- Si la API no responde, el navegador no reintenta: el error queda en la consola.

### Configuración

| Variable | Efecto |
|---|---|
| `ErrorReporting__Enabled` | Activa el envío a GitHub. Por defecto `false`. |
| `ErrorReporting__Repository` | Repositorio destino. Por defecto `leonardoburgosd/auth0rize.api`. |
| `ErrorReporting__GitHubToken` | Token de servidor para crear issues. Nunca en el repo ni en el navegador. |
| `ErrorReporting__Environment` | Etiqueta de entorno en el reporte. Por defecto, el entorno de la aplicación. |

## Criterios de aceptación

- [ ] Una excepción no controlada en la API (500) crea **una** issue en GitHub con tipo
      de excepción, mensaje, pila, ruta, método, `correlationId`, versión instalada y
      entorno, y la respuesta al usuario sigue siendo el JSON actual (con el campo
      `correlationId` nuevo).
- [ ] Las respuestas normales de negocio (400/401/403/404/409/422) **no** crean issues.
- [ ] Una excepción en un trabajo en segundo plano crea su issue y el trabajo sigue en
      el ciclo siguiente.
- [ ] Dos fallos iguales dentro de 10 minutos producen **una** issue, con un comentario
      `Ocurrencias: 2` en la segunda ocurrencia; un fallo distinto crea su propia issue.
- [ ] Un error de JavaScript en el panel y una respuesta 500 del API vista desde el
      panel llegan a GitHub como issues con origen `frontend`/`panel`; lo mismo para el
      portal, con origen `frontend`/`portal` y sin datos de usuario.
- [ ] Ningún reporte contiene contraseñas, tokens, claves, cuerpos de petición o datos
      personales.
- [ ] Con `ErrorReporting__Enabled=false` o sin token, no se crea ninguna issue y la
      aplicación responde igual que hoy.
- [ ] Si GitHub no responde, devuelve `401`, o se agota el límite, la petición original
      y el trabajo en segundo plano no se rompen: el aviso queda en el log local.
- [ ] En modo demo, un fallo del panel llega como issue solo si el despliegue demo tiene
      `ErrorReporting__Enabled=true` y su propio token.
- [ ] El detalle completo del fallo queda siempre en `logs/sso-.log`, aunque GitHub falle.

## Verificación

> Nota: `auth0rize.Tests` no compila hoy por un error previo y ajeno
> (`OAuthApplicationServiceTests.cs(17,20): error CS7036`, falta el parámetro
> `applicationAccess`). Por eso, hasta corregirlo, la verificación de esta función se
> hace con `dotnet build` de la API, `pnpm build` del panel y pasos manuales. Al
> corregirlo, se debe agregar una prueba del servicio de agrupación y del cliente de
> GitHub (cliente falso) y quitar esta nota.

1. Compilar la API: `dotnet build backend/auth0rize.api/auth0rize.api.csproj --nologo`
   (requiere el SDK de .NET 10).
2. Compilar el panel: `pnpm --dir frontend build`.
3. Levantar la pila: `docker compose -f backend/docker-compose.yml up -d --build`
   con `ErrorReporting__Enabled=true` y un token de servidor con permiso de issues del
   repositorio privado. La API queda en `http://localhost:5000`.
4. Fallo de API: provocar una excepción no controlada (por ejemplo, pedir un endpoint
   con el commit instalado fuera del historial). Confirmar:
   - la respuesta es el JSON actual con `correlationId`;
   - existe una issue nueva en GitHub con ese `correlationId`, la pila y la ruta;
   - el detalle está en `logs/sso-.log`.
5. No-fallo: pedir una ruta inexistente (404) y confirmar que **no** se crea issue.
6. Agrupación: repetir el paso 4 dos veces seguidas. Confirmar una sola issue con el
   comentario `Ocurrencias: 2`.
7. Trabajo en segundo plano: detener GitHub (sin red) y dejar que el trabajo de
   actualizaciones falle; al volver la red, confirmar su issue y que el trabajo sigue.
8. Frontend: abrir el panel, forzar una respuesta 500 (detener la API) y un error de
   consola; confirmar la issue con origen `frontend`/`panel` y sin datos de usuario.
   Repetir en el portal (`http://localhost:8080`).
9. Seguridad: revisar la issue creada y confirmar que no contiene contraseñas, tokens
   ni cuerpos de petición.
10. Apagado: reiniciar con `ErrorReporting__Enabled=false`; repetir el paso 4 y confirmar
    que no se crea ninguna issue y que la respuesta no cambia.
11. GitHub caído: repetir el paso 4 con la red cortada; confirmar que la respuesta al
    usuario no cambia, que el aviso de envío queda en el log y que el detalle completo
    sigue en `logs/sso-.log`.

## Resultado

<Completar al implementar o verificar: qué se compiló, qué issues se crearon en la
prueba (números), qué no se pudo probar (por ejemplo, `auth0rize.Tests` por el error
previo anotado arriba) y cualquier ajuste hecho a esta especificación.>
