-- =============================================================================
-- SSO/Auth System - PostgreSQL Stored Procedures & Functions
-- =============================================================================
-- Schemas: security, organization, application, history
-- =============================================================================

-- =============================================================================
-- 1. sp_get_paged_users
-- Returns paginated users with search, sorting, and domain filtering
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_get_paged_users(
    p_search TEXT DEFAULT NULL,
    p_page INT DEFAULT 1,
    p_page_size INT DEFAULT 20,
    p_sort_by TEXT DEFAULT 'email',
    p_sort_direction TEXT DEFAULT 'asc',
    p_domain_id BIGINT DEFAULT NULL
)
RETURNS TABLE (
    user_id BIGINT,
    user_type_id BIGINT,
    email VARCHAR(255),
    user_name VARCHAR(100),
    first_name VARCHAR(100),
    last_name VARCHAR(100),
    is_system_owner BOOLEAN,
    is_active BOOLEAN,
    created_date TIMESTAMPTZ,
    total_count BIGINT
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_offset INT;
    v_valid_sort_by TEXT;
    v_valid_sort_direction TEXT;
    v_count BIGINT;
BEGIN
    -- Validate and sanitize sort parameters
    v_valid_sort_by := CASE LOWER(p_sort_by)
        WHEN 'email' THEN 'u.email'
        WHEN 'user_name' THEN 'u.user_name'
        WHEN 'first_name' THEN 'u.first_name'
        WHEN 'last_name' THEN 'u.last_name'
        WHEN 'created_date' THEN 'u.created_date'
        WHEN 'is_active' THEN 'u.is_active'
        ELSE 'u.email'
    END;

    v_valid_sort_direction := CASE LOWER(p_sort_direction)
        WHEN 'desc' THEN 'DESC'
        ELSE 'ASC'
    END;

    -- Validate page parameters
    IF p_page < 1 THEN p_page := 1; END IF;
    IF p_page_size < 1 THEN p_page_size := 20; END IF;
    IF p_page_size > 100 THEN p_page_size := 100; END IF;

    v_offset := (p_page - 1) * p_page_size;

    -- Get total count
    SELECT COUNT(DISTINCT u.user_id)
    INTO v_count
    FROM security.user u
    LEFT JOIN security.user_domain ud ON u.user_id = ud.user_id
    WHERE u.is_deleted = FALSE
        AND (p_search IS NULL OR
             u.email ILIKE '%' || p_search || '%' OR
             u.user_name ILIKE '%' || p_search || '%' OR
             u.first_name ILIKE '%' || p_search || '%' OR
             u.last_name ILIKE '%' || p_search || '%')
        AND (p_domain_id IS NULL OR ud.domain_id = p_domain_id);

    -- Return paginated results
    RETURN QUERY
    SELECT DISTINCT ON (u.user_id)
        u.user_id,
        u.user_type_id,
        u.email::VARCHAR(255),
        u.user_name::VARCHAR(100),
        u.first_name::VARCHAR(100),
        u.last_name::VARCHAR(100),
        u.is_system_owner,
        u.is_active,
        u.created_date,
        v_count AS total_count
    FROM security.user u
    LEFT JOIN security.user_domain ud ON u.user_id = ud.user_id
    WHERE u.is_deleted = FALSE
        AND (p_search IS NULL OR
             u.email ILIKE '%' || p_search || '%' OR
             u.user_name ILIKE '%' || p_search || '%' OR
             u.first_name ILIKE '%' || p_search || '%' OR
             u.last_name ILIKE '%' || p_search || '%')
        AND (p_domain_id IS NULL OR ud.domain_id = p_domain_id)
    ORDER BY u.user_id,
        CASE WHEN v_valid_sort_direction = 'ASC' THEN
            CASE v_valid_sort_by
                WHEN 'u.email' THEN u.email
                WHEN 'u.user_name' THEN u.user_name
                WHEN 'u.first_name' THEN u.first_name
                WHEN 'u.last_name' THEN u.last_name
            END
        END ASC NULLS LAST,
        CASE WHEN v_valid_sort_direction = 'DESC' THEN
            CASE v_valid_sort_by
                WHEN 'u.email' THEN u.email
                WHEN 'u.user_name' THEN u.user_name
                WHEN 'u.first_name' THEN u.first_name
                WHEN 'u.last_name' THEN u.last_name
            END
        END DESC NULLS LAST
    LIMIT p_page_size
    OFFSET v_offset;
END;
$$;


-- =============================================================================
-- 2. sp_get_user_with_roles
-- Returns user info with all domain assignments and roles
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_get_user_with_roles(
    p_user_id BIGINT
)
RETURNS TABLE (
    user_id BIGINT,
    user_type_id BIGINT,
    email VARCHAR(255),
    user_name VARCHAR(100),
    first_name VARCHAR(100),
    last_name VARCHAR(100),
    is_system_owner BOOLEAN,
    is_active BOOLEAN,
    domain_id BIGINT,
    domain_name VARCHAR(100),
    role_id BIGINT,
    role_code VARCHAR(50),
    role_name VARCHAR(100),
    assigned_date TIMESTAMPTZ
)
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN QUERY
    SELECT
        u.user_id,
        u.user_type_id,
        u.email::VARCHAR(255),
        u.user_name::VARCHAR(100),
        u.first_name::VARCHAR(100),
        u.last_name::VARCHAR(100),
        u.is_system_owner,
        u.is_active,
        d.domain_id,
        d.domain_name::VARCHAR(100),
        r.role_id,
        r.role_code::VARCHAR(50),
        r.role_name::VARCHAR(100),
        ud.assigned_date
    FROM security.user u
    LEFT JOIN security.user_domain ud ON u.user_id = ud.user_id AND ud.is_active = TRUE
    LEFT JOIN security.domain d ON ud.domain_id = d.domain_id
    LEFT JOIN security.role r ON ud.role_id = r.role_id
    WHERE u.user_id = p_user_id
        AND u.is_deleted = FALSE
    ORDER BY d.domain_name;
END;
$$;


-- =============================================================================
-- 3. sp_create_user
-- Creates a new user with audit fields and constraint handling
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_create_user(
    p_user_type_id BIGINT,
    p_email VARCHAR(255),
    p_user_name VARCHAR(100),
    p_password_hash VARCHAR(500),
    p_first_name VARCHAR(100),
    p_last_name VARCHAR(100),
    p_is_system_owner BOOLEAN DEFAULT FALSE,
    p_created_by BIGINT DEFAULT NULL
)
RETURNS BIGINT
LANGUAGE plpgsql
AS $$
DECLARE
    v_new_user_id BIGINT;
BEGIN
    -- Validate user type exists
    IF NOT EXISTS (
        SELECT 1 FROM security.user_type
        WHERE user_type_id = p_user_type_id AND is_active = TRUE
    ) THEN
        RAISE EXCEPTION 'Invalid user type ID: %', p_user_type_id;
    END IF;

    -- Check for duplicate email
    IF EXISTS (
        SELECT 1 FROM security.user
        WHERE email = p_email AND is_deleted = FALSE
    ) THEN
        RAISE EXCEPTION 'Email already exists: %', p_email;
    END IF;

    -- Check for duplicate username
    IF EXISTS (
        SELECT 1 FROM security.user
        WHERE user_name = p_user_name AND is_deleted = FALSE
    ) THEN
        RAISE EXCEPTION 'Username already exists: %', p_user_name;
    END IF;

    INSERT INTO security.user (
        user_type_id,
        email,
        user_name,
        password_hash,
        first_name,
        last_name,
        is_system_owner,
        is_active,
        is_deleted,
        created_date,
        created_by,
        modified_date,
        modified_by
    ) VALUES (
        p_user_type_id,
        p_email,
        p_user_name,
        p_password_hash,
        p_first_name,
        p_last_name,
        p_is_system_owner,
        TRUE,
        FALSE,
        NOW(),
        p_created_by,
        NOW(),
        p_created_by
    )
    RETURNING user_id INTO v_new_user_id;

    RETURN v_new_user_id;
END;
$$;


-- =============================================================================
-- 4. sp_initialize_system
-- Initializes the system with first admin user, default domain, and application
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_initialize_system(
    p_email VARCHAR(255),
    p_user_name VARCHAR(100),
    p_password_hash VARCHAR(500),
    p_first_name VARCHAR(100),
    p_last_name VARCHAR(100)
)
RETURNS BIGINT
LANGUAGE plpgsql
AS $$
DECLARE
    v_system_owner_id BIGINT;
    v_superadmin_type_id BIGINT;
    v_admin_role_id BIGINT;
    v_domain_id BIGINT;
    v_application_id BIGINT;
    v_config_exists BOOLEAN;
    v_is_initialized BOOLEAN;
BEGIN
    -- Lock SystemConfiguration to prevent race conditions
    SELECT EXISTS(SELECT 1 FROM security.system_configuration)
    INTO v_config_exists;

    IF v_config_exists THEN
        SELECT is_initialized
        INTO v_is_initialized
        FROM security.system_configuration
        FOR UPDATE;

        IF v_is_initialized THEN
            RAISE EXCEPTION 'System is already initialized';
        END IF;
    ELSE
        INSERT INTO security.system_configuration (is_initialized, initialized_date)
        VALUES (FALSE, NULL);
    END IF;

    -- Get required type IDs
    SELECT user_type_id INTO v_superadmin_type_id
    FROM security.user_type
    WHERE type_code = 'SUPERADMIN' AND is_active = TRUE;

    IF v_superadmin_type_id IS NULL THEN
        RAISE EXCEPTION 'SUPERADMIN user type not found';
    END IF;

    -- Get admin role ID
    SELECT role_id INTO v_admin_role_id
    FROM security.role
    WHERE role_code = 'SUPERADMIN' AND is_active = TRUE;

    IF v_admin_role_id IS NULL THEN
        RAISE EXCEPTION 'SUPERADMIN role not found';
    END IF;

    -- Create system owner user
    INSERT INTO security.user (
        user_type_id, email, user_name, password_hash,
        first_name, last_name, is_system_owner,
        is_active, is_deleted, created_date, created_by, modified_date, modified_by
    ) VALUES (
        v_superadmin_type_id, p_email, p_user_name, p_password_hash,
        p_first_name, p_last_name, TRUE,
        TRUE, FALSE, NOW(), NULL, NOW(), NULL
    )
    RETURNING user_id INTO v_system_owner_id;

    -- Create default domain
    INSERT INTO security.domain (
        domain_name, description, is_active, is_deleted,
        created_date, created_by, modified_date, modified_by
    ) VALUES (
        'Default Domain', 'System default domain', TRUE, FALSE,
        NOW(), v_system_owner_id, NOW(), v_system_owner_id
    )
    RETURNING domain_id INTO v_domain_id;

    -- Create default application
    INSERT INTO application.application (
        application_name, description, is_active, is_deleted,
        created_date, created_by, modified_date, modified_by
    ) VALUES (
        'Default Application', 'System default application', TRUE, FALSE,
        NOW(), v_system_owner_id, NOW(), v_system_owner_id
    )
    RETURNING application_id INTO v_application_id;

    -- Create domain-application mapping
    INSERT INTO application.application_domain (
        application_id, domain_id, is_active, is_deleted,
        created_date, created_by, modified_date, modified_by
    ) VALUES (
        v_application_id, v_domain_id, TRUE, FALSE,
        NOW(), v_system_owner_id, NOW(), v_system_owner_id
    );

    -- Assign system owner to default domain with SUPERADMIN role
    INSERT INTO security.user_domain (
        user_id, domain_id, role_id, is_active, is_deleted,
        assigned_date, assigned_by, created_date, created_by, modified_date, modified_by
    ) VALUES (
        v_system_owner_id, v_domain_id, v_admin_role_id, TRUE, FALSE,
        NOW(), v_system_owner_id, NOW(), v_system_owner_id, NOW(), v_system_owner_id
    );

    -- Mark system as initialized
    UPDATE security.system_configuration
    SET is_initialized = TRUE,
        initialized_date = NOW(),
        modified_date = NOW(),
        modified_by = v_system_owner_id;

    RETURN v_system_owner_id;
END;
$$;


-- =============================================================================
-- 5. sp_create_administrator
-- Creates an administrator user and assigns to a domain
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_create_administrator(
    p_current_user_id BIGINT,
    p_email VARCHAR(255),
    p_user_name VARCHAR(100),
    p_password_hash VARCHAR(500),
    p_first_name VARCHAR(100),
    p_last_name VARCHAR(100),
    p_domain_id BIGINT
)
RETURNS BIGINT
LANGUAGE plpgsql
AS $$
DECLARE
    v_new_user_id BIGINT;
    v_admin_type_id BIGINT;
    v_admin_role_id BIGINT;
    v_has_permission BOOLEAN;
BEGIN
    -- Validate current user is system owner or has admin creation permission
    SELECT is_system_owner INTO v_has_permission
    FROM security.user
    WHERE user_id = p_current_user_id AND is_deleted = FALSE;

    IF NOT COALESCE(v_has_permission, FALSE) THEN
        RAISE EXCEPTION 'User does not have permission to create administrators';
    END IF;

    -- Validate domain exists
    IF NOT EXISTS (
        SELECT 1 FROM security.domain
        WHERE domain_id = p_domain_id AND is_active = TRUE AND is_deleted = FALSE
    ) THEN
        RAISE EXCEPTION 'Invalid domain ID: %', p_domain_id;
    END IF;

    -- Get admin user type
    SELECT user_type_id INTO v_admin_type_id
    FROM security.user_type
    WHERE type_code = 'ADMIN' AND is_active = TRUE;

    IF v_admin_type_id IS NULL THEN
        RAISE EXCEPTION 'ADMIN user type not found';
    END IF;

    -- Get admin role
    SELECT role_id INTO v_admin_role_id
    FROM security.role
    WHERE role_code = 'ADMIN' AND is_active = TRUE;

    IF v_admin_role_id IS NULL THEN
        RAISE EXCEPTION 'ADMIN role not found';
    END IF;

    -- Create the admin user
    v_new_user_id := security.sp_create_user(
        v_admin_type_id, p_email, p_user_name, p_password_hash,
        p_first_name, p_last_name, FALSE, p_current_user_id
    );

    -- Assign to domain
    INSERT INTO security.user_domain (
        user_id, domain_id, role_id, is_active, is_deleted,
        assigned_date, assigned_by, created_date, created_by, modified_date, modified_by
    ) VALUES (
        v_new_user_id, p_domain_id, v_admin_role_id, TRUE, FALSE,
        NOW(), p_current_user_id, NOW(), p_current_user_id, NOW(), p_current_user_id
    );

    RETURN v_new_user_id;
END;
$$;


-- =============================================================================
-- 6. sp_transfer_system_owner
-- Initiates a system ownership transfer
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_transfer_system_owner(
    p_from_user_id BIGINT,
    p_to_user_id BIGINT,
    p_reason TEXT DEFAULT NULL
)
RETURNS UUID
LANGUAGE plpgsql
AS $$
DECLARE
    v_transfer_id UUID;
    v_from_is_owner BOOLEAN;
    v_to_exists BOOLEAN;
    v_pending_exists BOOLEAN;
BEGIN
    -- Validate from_user is system owner
    SELECT is_system_owner INTO v_from_is_owner
    FROM security.user
    WHERE user_id = p_from_user_id AND is_deleted = FALSE;

    IF NOT COALESCE(v_from_is_owner, FALSE) THEN
        RAISE EXCEPTION 'Source user is not a system owner';
    END IF;

    -- Validate to_user exists
    SELECT EXISTS(
        SELECT 1 FROM security.user
        WHERE user_id = p_to_user_id AND is_deleted = FALSE
    ) INTO v_to_exists;

    IF NOT v_to_exists THEN
        RAISE EXCEPTION 'Target user does not exist';
    END IF;

    -- Validate no pending transfer exists
    SELECT EXISTS(
        SELECT 1 FROM security.administrator_transfer
        WHERE completed_date IS NULL
    ) INTO v_pending_exists;

    IF v_pending_exists THEN
        RAISE EXCEPTION 'A pending transfer already exists';
    END IF;

    -- Create transfer record
    INSERT INTO security.administrator_transfer (
        from_user_id, to_user_id, reason,
        requested_date, requested_by,
        from_confirmed_date, to_confirmed_date,
        completed_date, is_deleted
    ) VALUES (
        p_from_user_id, p_to_user_id, p_reason,
        NOW(), p_from_user_id,
        NULL, NULL,
        NULL, FALSE
    )
    RETURNING transfer_id INTO v_transfer_id;

    RETURN v_transfer_id;
END;
$$;


-- =============================================================================
-- 7. sp_complete_transfer
-- Confirms and completes an ownership transfer
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_complete_transfer(
    p_transfer_id UUID,
    p_confirmed_by_user_id BIGINT,
    p_is_from_user BOOLEAN
)
RETURNS VOID
LANGUAGE plpgsql
AS $$
DECLARE
    v_transfer RECORD;
    v_from_user_id BIGINT;
    v_to_user_id BIGINT;
BEGIN
    -- Lock the transfer record
    SELECT *
    INTO v_transfer
    FROM security.administrator_transfer
    WHERE transfer_id = p_transfer_id
        AND is_deleted = FALSE
    FOR UPDATE;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Transfer not found';
    END IF;

    IF v_transfer.completed_date IS NOT NULL THEN
        RAISE EXCEPTION 'Transfer already completed';
    END IF;

    -- Update confirmation based on who is confirming
    IF p_is_from_user THEN
        IF v_transfer.from_user_id != p_confirmed_by_user_id THEN
            RAISE EXCEPTION 'User is not the transfer initiator';
        END IF;

        UPDATE security.administrator_transfer
        SET from_confirmed_date = NOW()
        WHERE transfer_id = p_transfer_id;
    ELSE
        IF v_transfer.to_user_id != p_confirmed_by_user_id THEN
            RAISE EXCEPTION 'User is not the transfer recipient';
        END IF;

        UPDATE security.administrator_transfer
        SET to_confirmed_date = NOW()
        WHERE transfer_id = p_transfer_id;
    END IF;

    -- Refresh the record
    SELECT * INTO v_transfer
    FROM security.administrator_transfer
    WHERE transfer_id = p_transfer_id
    FOR UPDATE;

    -- Check if both parties have confirmed
    IF v_transfer.from_confirmed_date IS NOT NULL
       AND v_transfer.to_confirmed_date IS NOT NULL THEN

        v_from_user_id := v_transfer.from_user_id;
        v_to_user_id := v_transfer.to_user_id;

        -- Transfer ownership
        UPDATE security.user
        SET is_system_owner = FALSE,
            modified_date = NOW(),
            modified_by = v_from_user_id
        WHERE user_id = v_from_user_id;

        UPDATE security.user
        SET is_system_owner = TRUE,
            modified_date = NOW(),
            modified_by = v_from_user_id
        WHERE user_id = v_to_user_id;

        -- Update system configuration
        UPDATE security.system_configuration
        SET modified_date = NOW(),
            modified_by = v_from_user_id;

        -- Mark transfer as completed
        UPDATE security.administrator_transfer
        SET completed_date = NOW()
        WHERE transfer_id = p_transfer_id;
    END IF;
END;
$$;


-- =============================================================================
-- 8. sp_validate_domain_access
-- Checks if a user has active access to a domain
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_validate_domain_access(
    p_user_id BIGINT,
    p_domain_id BIGINT
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
DECLARE
    v_has_access BOOLEAN;
BEGIN
    -- System owners have access to all domains
    SELECT is_system_owner INTO v_has_access
    FROM security.user
    WHERE user_id = p_user_id AND is_deleted = FALSE;

    IF COALESCE(v_has_access, FALSE) THEN
        RETURN TRUE;
    END IF;

    -- Check direct domain assignment
    SELECT EXISTS(
        SELECT 1
        FROM security.user_domain ud
        WHERE ud.user_id = p_user_id
            AND ud.domain_id = p_domain_id
            AND ud.is_active = TRUE
            AND ud.is_deleted = FALSE
    ) INTO v_has_access;

    RETURN v_has_access;
END;
$$;


-- =============================================================================
-- 9. sp_validate_company_access
-- Checks user-company assignment with access level
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_validate_company_access(
    p_user_id BIGINT,
    p_company_id BIGINT
)
RETURNS TABLE (
    access_level VARCHAR(50),
    role_code VARCHAR(50)
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- System owners have full access
    IF EXISTS (
        SELECT 1 FROM security.user
        WHERE user_id = p_user_id AND is_system_owner = TRUE AND is_deleted = FALSE
    ) THEN
        access_level := 'FULL';
        role_code := 'SUPERADMIN';
        RETURN NEXT;
        RETURN;
    END IF;

    -- Check company assignment through domain chain
    RETURN QUERY
    SELECT
        uc.access_level::VARCHAR(50),
        r.role_code::VARCHAR(50)
    FROM security.user_domain ud
    INNER JOIN security.domain d ON ud.domain_id = d.domain_id
    INNER JOIN organization.company c ON d.domain_id = c.domain_id
    INNER JOIN security.user_company uc ON c.company_id = uc.company_id
        AND uc.user_id = p_user_id
        AND uc.is_active = TRUE
        AND uc.is_deleted = FALSE
    INNER JOIN security.role r ON ud.role_id = r.role_id
    WHERE ud.user_id = p_user_id
        AND c.company_id = p_company_id
        AND ud.is_active = TRUE
        AND ud.is_deleted = FALSE
        AND d.is_active = TRUE
        AND d.is_deleted = FALSE
    LIMIT 1;
END;
$$;


-- =============================================================================
-- 10. sp_validate_application_access
-- Checks if user has access to an application via direct or domain chain
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_validate_application_access(
    p_user_id BIGINT,
    p_application_id BIGINT
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
DECLARE
    v_has_access BOOLEAN;
BEGIN
    -- System owners have access to all applications
    SELECT is_system_owner INTO v_has_access
    FROM security.user
    WHERE user_id = p_user_id AND is_deleted = FALSE;

    IF COALESCE(v_has_access, FALSE) THEN
        RETURN TRUE;
    END IF;

    -- Check direct user-application assignment
    SELECT EXISTS(
        SELECT 1
        FROM security.user_application ua
        WHERE ua.user_id = p_user_id
            AND ua.application_id = p_application_id
            AND ua.is_active = TRUE
            AND ua.is_deleted = FALSE
    ) INTO v_has_access;

    IF v_has_access THEN
        RETURN TRUE;
    END IF;

    -- Check via domain chain: UserDomain -> ApplicationDomain -> Application
    SELECT EXISTS(
        SELECT 1
        FROM security.user_domain ud
        INNER JOIN application.application_domain ad ON ud.domain_id = ad.domain_id
        WHERE ud.user_id = p_user_id
            AND ad.application_id = p_application_id
            AND ud.is_active = TRUE
            AND ud.is_deleted = FALSE
            AND ad.is_active = TRUE
            AND ad.is_deleted = FALSE
    ) INTO v_has_access;

    RETURN v_has_access;
END;
$$;


-- =============================================================================
-- 11. sp_get_user_permissions
-- Returns all permission codes for a user in a specific domain or globally
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_get_user_permissions(
    p_user_id BIGINT,
    p_domain_id BIGINT DEFAULT NULL
)
RETURNS TABLE (
    permission_code VARCHAR(100),
    permission_name VARCHAR(200),
    source VARCHAR(50)
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- System owners get all permissions
    IF EXISTS (
        SELECT 1 FROM security.user
        WHERE user_id = p_user_id AND is_system_owner = TRUE AND is_deleted = FALSE
    ) THEN
        RETURN QUERY
        SELECT
            p.permission_code::VARCHAR(100),
            p.permission_name::VARCHAR(200),
            'SYSTEM_OWNER'::VARCHAR(50) AS source
        FROM security.permission p
        WHERE p.is_active = TRUE;
        RETURN;
    END IF;

    -- Get permissions from user's role in the specified domain
    IF p_domain_id IS NOT NULL THEN
        RETURN QUERY
        SELECT DISTINCT
            p.permission_code::VARCHAR(100),
            p.permission_name::VARCHAR(200),
            'DOMAIN_ROLE'::VARCHAR(50) AS source
        FROM security.user_domain ud
        INNER JOIN security.role_permission rp ON ud.role_id = rp.role_id
        INNER JOIN security.permission p ON rp.permission_id = p.permission_id
        WHERE ud.user_id = p_user_id
            AND ud.domain_id = p_domain_id
            AND ud.is_active = TRUE
            AND ud.is_deleted = FALSE
            AND p.is_active = TRUE;
    ELSE
        -- Get all permissions across all domains
        RETURN QUERY
        SELECT DISTINCT
            p.permission_code::VARCHAR(100),
            p.permission_name::VARCHAR(200),
            'GLOBAL_ROLE'::VARCHAR(50) AS source
        FROM security.user_domain ud
        INNER JOIN security.role_permission rp ON ud.role_id = rp.role_id
        INNER JOIN security.permission p ON rp.permission_id = p.permission_id
        WHERE ud.user_id = p_user_id
            AND ud.is_active = TRUE
            AND ud.is_deleted = FALSE
            AND p.is_active = TRUE;
    END IF;
END;
$$;


-- =============================================================================
-- 12. sp_exchange_authorization_code
-- Validates and exchanges an authorization code for user info
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_exchange_authorization_code(
    p_code_hash VARCHAR(500),
    p_application_id BIGINT,
    p_redirect_uri VARCHAR(500)
)
RETURNS TABLE (
    user_id BIGINT,
    email VARCHAR(255),
    user_name VARCHAR(100),
    first_name VARCHAR(100),
    last_name VARCHAR(100),
    user_type_id BIGINT,
    scope TEXT
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_code RECORD;
BEGIN
    -- Find and lock the authorization code
    SELECT *
    INTO v_code
    FROM security.authorization_code
    WHERE code_hash = p_code_hash
        AND is_deleted = FALSE
    FOR UPDATE;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Invalid authorization code';
    END IF;

    -- Validate not expired
    IF v_code.expires_at < NOW() THEN
        RAISE EXCEPTION 'Authorization code has expired';
    END IF;

    -- Validate not already used
    IF v_code.used_date IS NOT NULL THEN
        RAISE EXCEPTION 'Authorization code has already been used';
    END IF;

    -- Validate application matches
    IF v_code.application_id != p_application_id THEN
        RAISE EXCEPTION 'Application mismatch';
    END IF;

    -- Validate redirect URI matches
    IF v_code.redirect_uri != p_redirect_uri THEN
        RAISE EXCEPTION 'Redirect URI mismatch';
    END IF;

    -- Mark code as used
    UPDATE security.authorization_code
    SET used_date = NOW(),
        modified_date = NOW()
    WHERE code_id = v_code.code_id;

    -- Return user info
    RETURN QUERY
    SELECT
        u.user_id,
        u.email::VARCHAR(255),
        u.user_name::VARCHAR(100),
        u.first_name::VARCHAR(100),
        u.last_name::VARCHAR(100),
        u.user_type_id,
        v_code.scope
    FROM security.user u
    WHERE u.user_id = v_code.user_id
        AND u.is_active = TRUE
        AND u.is_deleted = FALSE;
END;
$$;


-- =============================================================================
-- 13. sp_rotate_refresh_token
-- Rotates a refresh token, detecting token reuse attacks
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_rotate_refresh_token(
    p_token_hash VARCHAR(500),
    p_new_token_hash VARCHAR(500),
    p_new_expiration TIMESTAMPTZ
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
DECLARE
    v_old_token RECORD;
    v_family_id UUID;
    v_new_token_id BIGINT;
BEGIN
    -- Find and lock the old token
    SELECT *
    INTO v_old_token
    FROM security.refresh_token
    WHERE token_hash = p_token_hash
        AND is_deleted = FALSE
    FOR UPDATE;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Invalid refresh token';
    END IF;

    -- Check if token was already revoked (potential reuse attack)
    IF v_old_token.is_revoked = TRUE THEN
        -- Revoke entire token family
        UPDATE security.refresh_token
        SET is_revoked = TRUE,
            revoked_date = NOW(),
            modified_date = NOW()
        WHERE token_family = v_old_token.token_family
            AND is_deleted = FALSE;

        RETURN FALSE;
    END IF;

    v_family_id := v_old_token.token_family;

    -- Create new token
    INSERT INTO security.refresh_token (
        user_id, application_id, token_hash,
        expires_at, is_revoked, revoked_date,
        replaced_by_token_id, token_family,
        is_deleted, created_date, modified_date
    ) VALUES (
        v_old_token.user_id, v_old_token.application_id, p_new_token_hash,
        p_new_expiration, FALSE, NULL,
        NULL, v_family_id,
        FALSE, NOW(), NOW()
    )
    RETURNING refresh_token_id INTO v_new_token_id;

    -- Update old token to point to new one and revoke
    UPDATE security.refresh_token
    SET is_revoked = TRUE,
        revoked_date = NOW(),
        replaced_by_token_id = v_new_token_id,
        modified_date = NOW()
    WHERE refresh_token_id = v_old_token.refresh_token_id;

    RETURN TRUE;
END;
$$;


-- =============================================================================
-- 14. sp_create_mfa_challenge
-- Creates an MFA challenge with rate limiting
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_create_mfa_challenge(
    p_user_id BIGINT,
    p_user_mfa_id BIGINT
)
RETURNS UUID
LANGUAGE plpgsql
AS $$
DECLARE
    v_challenge_id UUID;
    v_existing_challenge RECORD;
BEGIN
    -- Check for existing active challenge (within last 5 minutes)
    SELECT challenge_id, created_date
    INTO v_existing_challenge
    FROM security.mfa_challenge
    WHERE user_id = p_user_id
        AND user_mfa_id = p_user_mfa_id
        AND used_date IS NULL
        AND expires_at > NOW()
    ORDER BY created_date DESC
    LIMIT 1;

    -- If active challenge exists and is less than 5 minutes old, reuse it
    IF FOUND THEN
        IF (NOW() - v_existing_challenge.created_date) < INTERVAL '5 minutes' THEN
            RETURN v_existing_challenge.challenge_id;
        END IF;
    END IF;

    -- Create new challenge
    INSERT INTO security.mfa_challenge (
        user_id, user_mfa_id, expires_at,
        attempts, max_attempts,
        is_deleted, created_date
    ) VALUES (
        p_user_id, p_user_mfa_id,
        NOW() + INTERVAL '5 minutes',
        0, 3,
        FALSE, NOW()
    )
    RETURNING challenge_id INTO v_challenge_id;

    RETURN v_challenge_id;
END;
$$;


-- =============================================================================
-- 15. sp_validate_mfa_challenge
-- Validates an MFA challenge code with attempt tracking
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_validate_mfa_challenge(
    p_challenge_id UUID,
    p_code_hash VARCHAR(500)
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
DECLARE
    v_challenge RECORD;
BEGIN
    -- Find and lock the challenge
    SELECT *
    INTO v_challenge
    FROM security.mfa_challenge
    WHERE challenge_id = p_challenge_id
        AND is_deleted = FALSE
    FOR UPDATE;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'MFA challenge not found';
    END IF;

    -- Validate not expired
    IF v_challenge.expires_at < NOW() THEN
        RAISE EXCEPTION 'MFA challenge has expired';
    END IF;

    -- Validate not already used
    IF v_challenge.used_date IS NOT NULL THEN
        RAISE EXCEPTION 'MFA challenge has already been used';
    END IF;

    -- Increment attempts
    UPDATE security.mfa_challenge
    SET attempts = v_challenge.attempts + 1
    WHERE challenge_id = p_challenge_id;

    -- Check for lockout (max attempts reached)
    IF (v_challenge.attempts + 1) >= v_challenge.max_attempts THEN
        UPDATE security.mfa_challenge
        SET used_date = NOW()
        WHERE challenge_id = p_challenge_id;

        RETURN FALSE;
    END IF;

    -- Validate code
    IF v_challenge.code_hash = p_code_hash THEN
        -- Mark as used on success
        UPDATE security.mfa_challenge
        SET used_date = NOW()
        WHERE challenge_id = p_challenge_id;

        RETURN TRUE;
    END IF;

    RETURN FALSE;
END;
$$;


-- =============================================================================
-- 16. sp_revoke_user_sessions
-- Revokes all active sessions for a user
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_revoke_user_sessions(
    p_user_id BIGINT
)
RETURNS VOID
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE security.user_session
    SET is_active = FALSE,
        revoked_date = NOW(),
        modified_date = NOW()
    WHERE user_id = p_user_id
        AND is_active = TRUE;
END;
$$;


-- =============================================================================
-- 17. sp_log_authentication_event
-- Logs an authentication event to history schema
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_log_authentication_event(
    p_user_id BIGINT,
    p_application_id BIGINT,
    p_domain_id BIGINT,
    p_company_id BIGINT,
    p_event_type VARCHAR(50),
    p_success BOOLEAN,
    p_ip_address VARCHAR(45),
    p_user_agent TEXT,
    p_failure_reason TEXT DEFAULT NULL
)
RETURNS BIGINT
LANGUAGE plpgsql
AS $$
DECLARE
    v_event_id BIGINT;
BEGIN
    INSERT INTO history.authentication_event (
        user_id, application_id, domain_id, company_id,
        event_type, success, ip_address, user_agent,
        failure_reason, event_date
    ) VALUES (
        p_user_id, p_application_id, p_domain_id, p_company_id,
        p_event_type, p_success, p_ip_address, p_user_agent,
        p_failure_reason, NOW()
    )
    RETURNING event_id INTO v_event_id;

    RETURN v_event_id;
END;
$$;


-- =============================================================================
-- 18. sp_log_administrative_event
-- Logs an administrative event to history schema
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_log_administrative_event(
    p_user_id BIGINT,
    p_domain_id BIGINT,
    p_company_id BIGINT,
    p_application_id BIGINT,
    p_target_user_id BIGINT,
    p_event_type VARCHAR(50),
    p_entity_type VARCHAR(50),
    p_entity_id VARCHAR(100),
    p_description TEXT,
    p_ip_address VARCHAR(45),
    p_user_agent TEXT
)
RETURNS BIGINT
LANGUAGE plpgsql
AS $$
DECLARE
    v_event_id BIGINT;
BEGIN
    INSERT INTO history.administrative_event (
        user_id, domain_id, company_id, application_id,
        target_user_id, event_type, entity_type, entity_id,
        description, ip_address, user_agent, event_date
    ) VALUES (
        p_user_id, p_domain_id, p_company_id, p_application_id,
        p_target_user_id, p_event_type, p_entity_type, p_entity_id,
        p_description, p_ip_address, p_user_agent, NOW()
    )
    RETURNING event_id INTO v_event_id;

    RETURN v_event_id;
END;
$$;


-- =============================================================================
-- 19. sp_get_user_accessible_applications
-- Returns all applications accessible by a user through domain chain
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_get_user_accessible_applications(
    p_user_id BIGINT
)
RETURNS TABLE (
    application_id BIGINT,
    application_name VARCHAR(100),
    description TEXT,
    access_level VARCHAR(50),
    source_domain_id BIGINT,
    source_domain_name VARCHAR(100)
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- System owners get all applications
    IF EXISTS (
        SELECT 1 FROM security.user
        WHERE user_id = p_user_id AND is_system_owner = TRUE AND is_deleted = FALSE
    ) THEN
        RETURN QUERY
        SELECT
            a.application_id,
            a.application_name::VARCHAR(100),
            a.description,
            'FULL'::VARCHAR(50) AS access_level,
            NULL::BIGINT AS source_domain_id,
            NULL::VARCHAR(100) AS source_domain_name
        FROM application.application a
        WHERE a.is_active = TRUE AND a.is_deleted = FALSE;
        RETURN;
    END IF;

    -- Get applications through domain chain with access level overrides
    RETURN QUERY
    SELECT DISTINCT ON (a.application_id)
        a.application_id,
        a.application_name::VARCHAR(100),
        a.description,
        COALESCE(ua.access_level, 'READ')::VARCHAR(50) AS access_level,
        d.domain_id AS source_domain_id,
        d.domain_name::VARCHAR(100) AS source_domain_name
    FROM security.user_domain ud
    INNER JOIN security.domain d ON ud.domain_id = d.domain_id
    INNER JOIN application.application_domain ad ON d.domain_id = ad.domain_id
    INNER JOIN application.application a ON ad.application_id = a.application_id
    LEFT JOIN security.user_application ua ON a.application_id = ua.application_id
        AND ua.user_id = p_user_id
        AND ua.is_active = TRUE
        AND ua.is_deleted = FALSE
    WHERE ud.user_id = p_user_id
        AND ud.is_active = TRUE
        AND ud.is_deleted = FALSE
        AND d.is_active = TRUE
        AND d.is_deleted = FALSE
        AND ad.is_active = TRUE
        AND ad.is_deleted = FALSE
        AND a.is_active = TRUE
        AND a.is_deleted = FALSE
    ORDER BY a.application_id;
END;
$$;


-- =============================================================================
-- 20. sp_cleanup_expired_tokens
-- Deletes expired authorization codes and old revoked refresh tokens
-- =============================================================================
CREATE OR REPLACE FUNCTION security.sp_cleanup_expired_tokens()
RETURNS TABLE (
    authorization_codes_deleted BIGINT,
    refresh_tokens_deleted BIGINT
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_auth_deleted BIGINT;
    v_refresh_deleted BIGINT;
BEGIN
    -- Delete expired authorization codes
    DELETE FROM security.authorization_code
    WHERE expires_at < NOW()
        OR used_date IS NOT NULL;

    GET DIAGNOSTICS v_auth_deleted = ROW_COUNT;

    -- Delete revoked refresh tokens older than 30 days
    DELETE FROM security.refresh_token
    WHERE (is_revoked = TRUE AND revoked_date < NOW() - INTERVAL '30 days')
        OR (expires_at < NOW() - INTERVAL '30 days');

    GET DIAGNOSTICS v_refresh_deleted = ROW_COUNT;

    authorization_codes_deleted := v_auth_deleted;
    refresh_tokens_deleted := v_refresh_deleted;
    RETURN NEXT;
END;
$$;
