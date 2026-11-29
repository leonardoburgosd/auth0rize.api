-- =============================================================================
-- Fase 1: alcance por aplicación
-- -----------------------------------------------------------------------------
-- Agrega el rol (opcional) a security.UserApplication. Una fila indica que el
-- usuario puede autenticarse en esa aplicación. Si RoleId = APPLICATION_ADMIN,
-- además puede administrar los usuarios de esa aplicación.
--
-- Idempotente: se puede ejecutar varias veces sobre la misma base.
-- =============================================================================

ALTER TABLE security.UserApplication
    ADD COLUMN IF NOT EXISTS RoleId SMALLINT NULL;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint c
        JOIN pg_class t ON t.oid = c.conrelid
        JOIN pg_namespace n ON n.oid = t.relnamespace
        WHERE n.nspname = 'security'
          AND lower(t.relname) = 'userapplication'
          AND c.contype = 'f'
          AND c.confrelid = 'security.role'::regclass
    ) THEN
        ALTER TABLE security.UserApplication
            ADD CONSTRAINT FK_UserApplication_Role
            FOREIGN KEY (RoleId)
            REFERENCES security.Role(Id);
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS IX_UserApplication_User_Role
    ON security.UserApplication (UserId, RoleId);

-- =============================================================================
-- El administrador de aplicación puede gestionar usuarios de su alcance.
-- El alcance real (qué usuarios y qué aplicaciones) se valida en el servicio.
-- =============================================================================

INSERT INTO security.RolePermission (RoleId, PermissionId)
SELECT r.Id, p.Id
FROM security.Role r
JOIN security.Permission p
    ON p.Code IN (
        'USER_READ',
        'USER_CREATE',
        'USER_UPDATE',
        'USER_DELETE',
        'APPLICATION_ACCESS_READ',
        'APPLICATION_ACCESS_GRANT',
        'APPLICATION_ACCESS_REVOKE'
    )
WHERE r.Code = 'APPLICATION_ADMIN'
ON CONFLICT DO NOTHING;

-- =============================================================================
-- Backfill de compatibilidad:
--   * Solo administradores y superadministradores reciben acceso al dashboard.
--   * Ningún usuario estándar (USER) recibe acceso al panel.
--   * El rol administrador de aplicación NO se otorga automáticamente: debe
--     asignarlo explícitamente un superadministrador.
-- =============================================================================

INSERT INTO security.UserApplication
    (UserId, ApplicationId, IsActive, AccessLevel, RoleId)
SELECT u.Id, a.Id, TRUE, 'FULL', NULL
FROM security."user" u
JOIN security.UserType ut ON ut.Id = u.UserTypeId
CROSS JOIN application.Application a
WHERE a.ClientId = 'auth0rize-dashboard'
  AND a.IsDeleted = FALSE
  AND u.IsDeleted = FALSE
  AND ut.Code IN ('ADMIN', 'SUPERADMIN')
ON CONFLICT (UserId, ApplicationId)
DO UPDATE SET
    IsActive = TRUE,
    IsDeleted = FALSE;
