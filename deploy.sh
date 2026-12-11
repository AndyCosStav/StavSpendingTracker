#!/usr/bin/env bash
# Deploys the Spending Tracker to the Pi: copies the source over SSH and builds/starts
# the container there with Docker Compose. You'll be asked for the Pi's SSH password once.
#
# First time: cp .env.example .env  and fill in Database__Password.
#
# Override the defaults with:  PI_HOST=user@host REMOTE_DIR=~/somewhere ./deploy.sh
set -euo pipefail

PI_HOST="${PI_HOST:-pi}"                          # 'pi' alias from ~/.ssh/config
REMOTE_DIR="${REMOTE_DIR:-~/stav-spending-tracker}"

cd "$(dirname "$0")"

if [[ ! -f .env ]]; then
  echo "No .env file found. Create one first:"
  echo "  cp .env.example .env   # then set Database__Password"
  exit 1
fi
if grep -qE '^Database__Password=$' .env; then
  echo ".env has an empty Database__Password - fill it in first."
  exit 1
fi

echo "==> Copying source to $PI_HOST:$REMOTE_DIR and building there (first build takes a few minutes)..."
tar czf - \
    --exclude='bin' --exclude='obj' \
    Dockerfile .dockerignore docker-compose.yml .env StavSpendingTracker.slnx src \
  | ssh "$PI_HOST" "
    set -e
    mkdir -p $REMOTE_DIR && cd $REMOTE_DIR
    rm -rf src
    tar xzf -
    chmod 600 .env
    if docker compose version >/dev/null 2>&1; then DC='docker compose'; else DC='docker-compose'; fi
    \$DC up -d --build
    docker image prune -f >/dev/null
    \$DC ps
  "

echo "==> Done. Open http://192.168.0.164:5080"
