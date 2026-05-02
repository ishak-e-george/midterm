#!/bin/sh
set -eu

echo "Waiting for PostgreSQL at ${PGHOST}:${PGPORT}/${PGDATABASE}..."
until pg_isready -h "${PGHOST}" -p "${PGPORT}" -U "${PGUSER}" -d "${PGDATABASE}" >/dev/null 2>&1; do
  sleep 2
done

echo "Ensuring migration ledger exists..."
psql -v ON_ERROR_STOP=1 <<'SQL'
CREATE TABLE IF NOT EXISTS schema_migrations (
    version varchar(64) PRIMARY KEY,
    description varchar(255) NOT NULL,
    applied_at timestamptz NOT NULL DEFAULT now()
);
SQL

for file in /workspace-postgres/migrations/V*.sql; do
  if [ ! -f "$file" ]; then
    continue
  fi

  base="$(basename "$file")"
  version="${base%%__*}"
  description_part="${base#*__}"
  description="${description_part%.sql}"

  applied_count="$(psql -At -v ON_ERROR_STOP=1 -c "SELECT count(*) FROM schema_migrations WHERE version = '$version'")"
  if [ "$applied_count" != "0" ]; then
    echo "Skipping already applied migration $base"
    continue
  fi

  echo "Applying migration $base"
  psql -v ON_ERROR_STOP=1 -f "$file"
  psql -v ON_ERROR_STOP=1 -c "INSERT INTO schema_migrations (version, description) VALUES ('$version', '$description')"
done

echo "Migration run complete."

