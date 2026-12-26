#!/usr/bin/env bash

set -euo pipefail

if [[ ${EUID} -ne 0 ]]; then
    exec sudo "$0" "$@"
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_DIR="$(cd "${SCRIPT_DIR}/.." && pwd)"
cd "${REPO_DIR}"

if [[ ! -f .env ]]; then
    echo "Brak .env. Utworz go obok docker-compose.yml." >&2
    exit 1
fi

if command -v docker >/dev/null 2>&1 && docker compose version >/dev/null 2>&1; then
    COMPOSE=(docker compose)
elif command -v docker-compose >/dev/null 2>&1; then
    COMPOSE=(docker-compose)
else
    echo "Docker Compose nie jest zainstalowany." >&2
    exit 1
fi

# Avoid Compose Bake when the host does not have Buildx installed.
export COMPOSE_BAKE=0

if [[ ${1:-} == "--install-systemd" ]]; then
    systemctl enable --now docker >/dev/null
    systemctl enable --now tailscaled >/dev/null

    cat > /etc/systemd/system/mindduck.service <<EOF
[Unit]
Description=MindDuck Docker and Tailscale Funnel startup
Wants=network-online.target
After=network-online.target docker.service tailscaled.service
Requires=docker.service tailscaled.service

[Service]
Type=oneshot
RemainAfterExit=yes
ExecStart=${SCRIPT_DIR}/deploy.sh --boot
TimeoutStartSec=900

[Install]
WantedBy=multi-user.target
EOF

    chmod 0644 /etc/systemd/system/mindduck.service
    systemctl daemon-reload
    systemctl enable --now mindduck.service
    exit 0
fi

systemctl is-active --quiet docker || systemctl start docker

for _ in $(seq 1 30); do
    if systemctl is-active --quiet tailscaled && tailscale status >/dev/null 2>&1; then
        break
    fi
    sleep 1
done

"${COMPOSE[@]}" up -d --build

for _ in $(seq 1 60); do
    if curl --fail --silent --show-error http://127.0.0.1:5000/health/db >/dev/null 2>&1; then
        break
    fi
    sleep 1
done

if ! curl --fail --silent --show-error http://127.0.0.1:5000/health/db >/dev/null; then
    echo "Serwer MindDuck nie odpowiada na http://127.0.0.1:5000/health/db." >&2
    "${COMPOSE[@]}" logs --tail=100 server >&2 || true
    exit 1
fi

if ! command -v tailscale >/dev/null 2>&1; then
    echo "Tailscale CLI nie jest zainstalowane." >&2
    exit 1
fi

tailscale_status="$(tailscale status --json)"
dns_name="$(printf '%s' "${tailscale_status}" | python3 -c 'import json,sys; data=json.load(sys.stdin); print((data.get("Self", {}).get("DNSName") or "").rstrip("."))')"
if [[ -z "${dns_name}" ]]; then
    echo "Nie odczytano nazwy DNS Tailscale." >&2
    exit 1
fi

export FUNNEL_ORIGIN="https://${dns_name}"
"${COMPOSE[@]}" up -d server

tailscale funnel --bg --yes http://127.0.0.1:5000

echo "MindDuck działa."
echo "URL Funnel: https://${dns_name}"
echo "Lokalne zdrowie: http://127.0.0.1:5000/health/db"
