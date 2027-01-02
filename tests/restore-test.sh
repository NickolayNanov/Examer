#!/usr/bin/env bash
# Checks deploy/restore.sh: a damaged backup must fail and change nothing, and a good one must bring the data back.
# It changes the database of the running containers, so it is only for the build check and for test databases.
set -euo pipefail
cd "$(dirname "$0")/.."

sql() { docker compose exec -T db psql -U examer --no-align --tuples-only --command="$1" < /dev/null; }
fail() { echo "FAILED: $1" >&2; exit 1; }

good=$(ls -1 backups | grep '^examer-.*\.dump$' | tail -1)
size=$(stat --format=%s "backups/$good")
before=$(sql 'SELECT count(*) FROM questions')
[ "$before" -gt 0 ] || fail "There is nothing in the database to test with."

# The mark is newer than the backup. It is there as long as nothing was restored.
sql 'CREATE TABLE restore_mark ()' > /dev/null

# The list of contents is at the start, so these still have it. The first is cut inside the rows of a table. The second
# lacks only the last byte, where the SQL up to that point is valid, so psql sees no mistake.
for kept in $((size / 2)) $((size - 1)); do
  head --bytes="$kept" "backups/$good" > backups/damaged.dump
  docker compose exec -T backup pg_restore --list /backups/damaged.dump < /dev/null > /dev/null || fail "The test file has no list."
  if echo yes | deploy/restore.sh damaged.dump; then
    fail "A backup with $kept of $size bytes was reported as restored."
  fi
  [ -n "$(sql "SELECT to_regclass('restore_mark')")" ] || fail "A backup with $kept of $size bytes changed the database."
done

echo yes | deploy/restore.sh "$good"
[ -z "$(sql "SELECT to_regclass('restore_mark')")" ] || fail "The good backup was not restored."
[ "$(sql 'SELECT count(*) FROM questions')" = "$before" ] || fail "The restored database has other questions."
echo "The restore works."
