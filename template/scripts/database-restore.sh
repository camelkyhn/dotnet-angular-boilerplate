#!/bin/sh
set -eu
if [ $# -ne 1 ] || [ ! -f "$1" ]; then
  echo "Usage: database-restore.sh /backups/<file>.dump" >&2
  exit 1
fi
pg_restore --clean --if-exists --no-owner --single-transaction --dbname="$PGDATABASE" "$1"
echo "$1 was restored into $PGDATABASE."