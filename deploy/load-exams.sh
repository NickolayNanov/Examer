#!/usr/bin/env bash
# Loads the past exams into the database. The image doesn't have them, so give the folder with the Excel files:
#   deploy/load-exams.sh ~/exams
set -euo pipefail

folder=$(cd "${1:?Give the folder with the Excel files}" && pwd)
cd "$(dirname "$0")/.."
docker compose run --rm --volume "$folder:/exams:ro" --env ExamFiles__Path=/exams web --load-exams
