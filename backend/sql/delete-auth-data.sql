-- =========================================================
-- Elimina la cuenta y sus datos de autenticación
-- ---------------------------------------------------------
-- Borra: usuarios, contraseñas (hash bcrypt), factores MFA,
--         desafíos MFA, sesiones, tokens, códigos OAuth,
--         refresh tokens, transferencias y vínculos
--         usuario<->dominio/negocio/aplicación.
-- Conserva: roles, permisos, dominios, negocios, aplicaciones,
--           configuración de correo e IA.
-- El historial (auditoría) se mantiene, pero sin vínculo al usuario.
-- Deja el sistema sin inicializar para poder registrar un nuevo
-- superadministrador desde /setup.
-- =========================================================

BEGIN;

-- 1. Desvincular el System Owner y permitir un nuevo registro
UPDATE security.systemconfiguration
   SET systemownerid = NULL,
       isinitialized = FALSE,
       initializationdate = NULL,
       dateupdate = NOW()
 WHERE id = 1;

-- 2. Historial: se conserva, sin referencia a la cuenta eliminada
UPDATE history.authenticationevent
   SET userid = NULL
 WHERE userid IS NOT NULL;

UPDATE history.administrativeevent
   SET userid = NULL,
       targetuserid = NULL
 WHERE userid IS NOT NULL
    OR targetuserid IS NOT NULL;

-- 3. Tokens y sesiones (hijos primero)
DELETE FROM application.refreshtoken;
DELETE FROM security.usersession;
DELETE FROM application.authorizationcode;
DELETE FROM security.mfachallenge;
DELETE FROM security.usermfa;
DELETE FROM security.securitytoken;
DELETE FROM security.administratortransfer;

-- 4. Vínculos del usuario
DELETE FROM security.userdomain;
DELETE FROM security.usercompany;
DELETE FROM security.userapplication;

-- 5. Cuentas (incluye PasswordHash y flags de MFA)
DELETE FROM security."user";

COMMIT;

-- Verificación
SELECT (SELECT COUNT(*) FROM security."user")        AS usuarios,
       (SELECT COUNT(*) FROM security.usermfa)       AS factores_mfa,
       (SELECT COUNT(*) FROM security.usersession)   AS sesiones,
       (SELECT COUNT(*) FROM security.securitytoken) AS tokens,
       (SELECT COUNT(*) FROM application.refreshtoken) AS refresh_tokens,
       (SELECT isinitialized FROM security.systemconfiguration WHERE id = 1) AS isinitialized,
       (SELECT provider FROM security.emailconfiguration) AS correo,
       (SELECT provider FROM security.aiconfiguration)   AS ia;
