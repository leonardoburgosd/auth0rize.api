#!/bin/sh
# Initializes the Postgres database using the SQL files bundled in the image
# (db.sql, sql/stored_procedures.sql, sql/migrations/*.sql).
#
# The script is safe to re-run: the base schema is only applied when it is
# missing (db.sql is not idempotent), while the stored procedures and the
# migrations use CREATE OR REPLACE / IF NOT EXISTS.
#
# When Demo__ResetOnStart=true the schemas are dropped first, so a demo
# deployment always starts from an empty database.

set -eu

if [ -z "${DATABASE_URL:-}" ]; then
  echo "DATABASE_URL is not set; skipping database initialization." >&2
  exit 1
fi

# -w never prompts for a password: fail fast instead of hanging the deploy.
psql_run() {
  psql -w "$DATABASE_URL" -v ON_ERROR_STOP=1 "$@"
}

if [ "${Demo__ResetOnStart:-false}" = "true" ]; then
  echo "Demo mode: dropping existing schemas for a clean start..."
  psql_run -c \
    "DROP SCHEMA IF EXISTS history CASCADE; DROP SCHEMA IF EXISTS application CASCADE; DROP SCHEMA IF EXISTS organization CASCADE; DROP SCHEMA IF EXISTS security CASCADE;"
fi

schema_present="$(psql -w "$DATABASE_URL" -tAc \
  "SELECT 1 FROM information_schema.tables WHERE table_schema = 'security' AND lower(table_name) = 'role'")"

if [ "$schema_present" = "1" ]; then
  echo "Base schema already present, skipping db.sql."
else
  echo "Applying base schema (db.sql)..."
  psql_run -f /app/db.sql
fi

echo "Applying stored procedures..."
psql_run -f /app/sql/stored_procedures.sql

echo "Applying migrations..."
for migration in /app/sql/migrations/*.sql; do
  echo " - $migration"
  psql_run -f "$migration"
done

echo "Database initialization finished."
