#!/bin/sh
set -eu

printf '{"backendApiUrl": "%s"}' "$API_ORIGIN" > /usr/share/nginx/html/assets/app-config.json