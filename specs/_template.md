<!--
Instrucciones:
- Copia este archivo a specs/<area>/<cambio>.md
- Cambia el título y el estado.
- Borra esta nota y las guías entre <...> que no uses.
- Una especificación por cambio pequeño. No mezcles temas.
-->

# <Título del cambio>

- **Área**: <auth | users | applications | sso | db>
- **Estado**: Borrador | Aprobada | Implementada
- **Rama**: <rama, si aplica>
- **Fecha**: <YYYY-MM-DD>

## Contexto

<Qué problema existe hoy. Hechos, no soluciones.>

## Objetivo

<Qué debe quedar funcionando al terminar este cambio.>

## Fuera de alcance

<Qué no se hará en este cambio.>

## Requisitos

1. <Comportamiento concreto y comprobable.>
2. <...>

## Diseño técnico

### API (si aplica)

- Ruta y método: `<METHOD> /api/v1/...`
- Permiso: <quién puede usarlo>
- Request: <ejemplo mínimo>
- Response OK: <ejemplo mínimo>
- Response de error principal: <código y ejemplo>

### Base de datos (si aplica)

- Tabla/columna/procedimiento: <...>
- Migración: `backend/sql/migrations/<NNN_nombre>.sql`

### Interfaz (si aplica)

- Pantalla: <ruta o componente en `frontend/` o `portal/`>
- Campos: <...>
- Estados: carga / error / vacío = <cómo se ven>

## Criterios de aceptación

- [ ] <Caso comprobable 1.>
- [ ] <Caso comprobable 2.>

## Verificación

- <Comando o paso manual para cada criterio. Ej.: `dotnet build backend/auth0rize.api/auth0rize.api.csproj`, `dotnet test backend/auth0rize.Tests`, `pnpm --dir frontend build`, o paso manual en la UI.>

## Resultado

<Al cerrar: qué se verificó, qué no se pudo verificar y por qué.>
