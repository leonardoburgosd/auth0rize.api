#!/bin/sh
# Container entrypoint for the Auth0rize API.
#
# When DATABASE_URL is present (Render, Docker Compose, etc.) the database is
# prepared before the API starts:
#   - Demo__ResetOnStart=true drops the schemas so every start begins clean.
#   - The schema, stored procedures and migrations are applied (idempotent).
#
# The demo users themselves are seeded by the application when Demo__Enabled=true.

set -eu

if [ -n "${DATABASE_URL:-}" ]; then
  echo "Waiting for the database..."
  attempts=0
  until pg_isready -d "$DATABASE_URL" >/dev/null 2>&1; do
    attempts=$((attempts + 1))
    if [ "$attempts" -ge 30 ]; then
      echo "Database is not reachable; aborting." >&2
      exit 1
    fi
    sleep 2
  done

  /bin/sh /app/scripts/init-db.sh
fi

exec "$@"
