#!/bin/sh
set -eu
file="/backups/${PGDATABASE}-$(date -u +%Y%m%d-%H%M%S).dump"
pg_dump --format=custom --file="$file.partial"
mv "$file.partial" "$file"
find /backups -name "*.dump" -mmin +$((BACKUP_RETENTION_DAYS * 1440)) -delete
echo "$file was written."