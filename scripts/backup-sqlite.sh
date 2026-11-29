#!/usr/bin/env bash
set -euo pipefail

DB_PATH="${1:-/app/data/foodbudget.db}"
BACKUP_DIR="${2:-/app/backups}"
RETENTION_DAYS="${RETENTION_DAYS:-14}"

mkdir -p "$BACKUP_DIR"

if [ ! -f "$DB_PATH" ]; then
  echo "Database file not found: $DB_PATH" >&2
  exit 1
fi

TIMESTAMP=$(date -u +"%Y%m%dT%H%M%SZ")
TARGET="$BACKUP_DIR/foodbudget-${TIMESTAMP}.db"

if command -v sqlite3 >/dev/null 2>&1; then
  sqlite3 "$DB_PATH" ".backup '$TARGET'"
else
  cp "$DB_PATH" "$TARGET"
fi

gzip -f "$TARGET"
find "$BACKUP_DIR" -name "foodbudget-*.db.gz" -type f -mtime +"$RETENTION_DAYS" -delete

echo "Backup created: ${TARGET}.gz"
