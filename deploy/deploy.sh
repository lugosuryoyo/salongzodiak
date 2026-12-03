#!/usr/bin/env bash
set -euo pipefail

SITE_DIR="/opt/webserver/sites/salongzodiak.iconcidev.com"
cd "$SITE_DIR"

mkdir -p "$SITE_DIR/data/images"

docker compose -f docker-compose.prod.yml pull web
docker compose -f docker-compose.prod.yml up -d --remove-orphans
docker image prune -f
