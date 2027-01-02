#!/usr/bin/env bash
# Loads the past exams from this computer into a database somewhere else, such as on shared hosting:
#   deploy/load-exams-to.sh
# It asks for the connection string, so that the password is not saved in the history of the terminal.
set -euo pipefail
cd "$(dirname "$0")/.."

read -rsp "Connection string of the database (it stays hidden): " ConnectionStrings__DefaultConnection
echo
export ConnectionStrings__DefaultConnection
docker compose build web
# Without the admin from .env, so that this can never create an admin with the password of this computer there.
docker compose run --rm --no-deps --env ConnectionStrings__DefaultConnection --env Admin__Password= web --load-exams
echo "Done. The exams are in the database."
