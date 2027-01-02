#!/usr/bin/env bash
# Replaces the whole database with a backup. Run it on the server:
#   deploy/restore.sh examer-2027-01-31-030000.dump
set -euo pipefail
cd "$(dirname "$0")/.."

name=$(basename "${1:?Give the name of a file in the backups folder}")

# Without /dev/null, Docker would swallow the answer to the question below.
in_backup() { docker compose exec -T backup "$@" < /dev/null; }

in_backup pg_restore --list "/backups/$name" > /dev/null
read -rp "This replaces the current database with $name. Type yes to continue: " answer
[ "$answer" = yes ] || exit 1

docker compose stop web
trap 'docker compose start web' EXIT

before="before-restore-$(date -u +%Y-%m-%d-%H%M%S).dump"
in_backup bash -c "umask 077 && pg_dump --format=custom --file='/backups/$before'"
echo "The current database is saved as $before."

# Everything or nothing. COMMIT is sent only if the whole backup was read, and psql stops at the first error.
in_backup bash -c "{
  echo 'BEGIN; DROP SCHEMA public CASCADE; CREATE SCHEMA public;' &&
  pg_restore --no-owner --file=- '/backups/$name' &&
  echo 'COMMIT;'
} | psql --quiet --output=/dev/null --set=ON_ERROR_STOP=1"
restored=$(in_backup psql --tuples-only --no-align --command='SELECT count(*) FROM exams')
echo "Done. The database has $restored exams."
