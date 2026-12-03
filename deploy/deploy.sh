#!/bin/bash
set -euo pipefail

SITE_DIR="/opt/webserver/sites/salongzodiak.iconcidev.com"
cd "$SITE_DIR"

export IMAGE_TAG="${1:-latest}"
GHCR_USER="${2:-}"

if [ ! -f .env ]; then
  echo "==> ERROR: $SITE_DIR/.env is missing. Create it from .env.example (Stripe keys, DB and admin passwords)."
  exit 1
fi

TMP_DOCKER_CFG=""
cleanup() {
  if [ -n "$TMP_DOCKER_CFG" ]; then
    rm -rf "$TMP_DOCKER_CFG"
  fi
}
trap cleanup EXIT

# The CI job pipes its short-lived GITHUB_TOKEN on stdin, so the private GHCR
# image can be pulled without a permanent docker login on the server.
if [ -n "$GHCR_USER" ]; then
  TMP_DOCKER_CFG="$(mktemp -d)"
  DOCKER_CONFIG="$TMP_DOCKER_CFG" docker login ghcr.io -u "$GHCR_USER" --password-stdin >/dev/null
  export DOCKER_CONFIG="$TMP_DOCKER_CFG"
fi

echo "==> Pulling Salong Zodiak image (tag: $IMAGE_TAG)..."
docker compose -f docker-compose.prod.yml pull web

echo "==> Recreating containers..."
docker compose -f docker-compose.prod.yml up -d --remove-orphans

echo "==> Waiting for health check..."
WEB_PORT="$(grep -E '^WEB_HTTP_PORT=' .env 2>/dev/null | cut -d= -f2 || true)"
WEB_PORT="${WEB_PORT:-8094}"

for i in $(seq 1 45); do
  if curl -fsS "http://127.0.0.1:${WEB_PORT}/health" >/dev/null 2>&1; then
    echo "==> Salong Zodiak passed health check."
    break
  fi
  if [ "$i" -eq 45 ]; then
    echo "==> WARNING: Health check did not report ready within 45s. Container logs:"
    docker compose -f docker-compose.prod.yml ps
    docker compose -f docker-compose.prod.yml logs --tail 50 web
    exit 1
  fi
  sleep 1
done

echo "==> Pruning old images..."
docker image prune -f --filter "label=org.opencontainers.image.source=https://github.com/lugosuryoyo/salongzodiak" >/dev/null 2>&1 || true

echo "==> Deployment completed!"
docker compose -f docker-compose.prod.yml ps
