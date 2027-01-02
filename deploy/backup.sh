#!/usr/bin/env bash
# Runs in the backup container: saves the database when it starts and then every day, and deletes old backups.
set -u
umask 077

while true; do
  file="/backups/examer-$(date -u +%Y-%m-%d-%H%M%S).dump"

  # Under another name until it is complete, so that a broken backup never looks like a good one.
  if pg_dump --format=custom --file="$file.part" && mv "$file.part" "$file"; then
    echo "Saved $file"
    # Also the copies from before a restore, because the privacy page promises it.
    # Only files that these scripts made, because the folder can have others too.
    find /backups -maxdepth 1 -type f \( -name 'examer-*.dump' -o -name 'before-restore-*.dump' \) \
      -mtime "+$((KEEP_DAYS - 1))" -print -delete
    sleep 1d
  else
    echo "The backup failed. Trying again in 10 minutes." >&2
    rm -f "$file.part"
    sleep 10m
  fi
done
