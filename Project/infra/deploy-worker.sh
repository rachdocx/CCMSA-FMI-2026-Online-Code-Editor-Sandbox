#!/bin/bash
# Azure Run Command can invoke Linux scripts through sh.
if [ -z "${BASH_VERSION:-}" ]; then exec /bin/bash "$0" "$@"; fi
set -euo pipefail
revision=$1
storage=$2
checksum=$3
[[ $revision =~ ^[0-9a-f]{40}$ && $storage =~ ^[a-z0-9]+$ && $checksum =~ ^[0-9a-f]{64}$ ]]

# The ARM template supplies the VM identity, registry and application settings.
cloud-init status --wait >/dev/null || test -s /etc/editor.env
if ! command -v docker >/dev/null || ! command -v jq >/dev/null; then
    export DEBIAN_FRONTEND=noninteractive
    apt-get update -qq
    apt-get install -y docker.io curl jq ca-certificates
fi
systemctl enable --now docker
if ! id editorworker >/dev/null 2>&1; then
    useradd --system --create-home --groups docker --shell /usr/sbin/nologin editorworker
fi
install -d /opt/editor
cd /opt/editor
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
export DOCKER_CONFIG="$work"
registry=$(sed -n 's/^REGISTRY=//p' /etc/editor.env)
tenant=$(sed -n 's/^TENANT=//p' /etc/editor.env)
client=$(sed -n 's/^AZURE_CLIENT_ID=//p' /etc/editor.env)

identity_token() {
    curl -fsS --noproxy '*' -H Metadata:true \
        "http://169.254.169.254/metadata/identity/oauth2/token?api-version=2018-02-01&client_id=$client&resource=$1" |
        jq -erj .access_token
}

# Fetch and verify the worker before touching the active service.
curl -fsS -H "Authorization: Bearer $(identity_token https://storage.azure.com/)" \
    -H 'x-ms-version: 2023-11-03' "https://$storage.blob.core.windows.net/worker-releases/worker.tar.gz" \
    -o "$work/worker.tar.gz"
echo "$checksum  $work/worker.tar.gz" | sha256sum --check

identity_token https://management.azure.com/ |
    curl -fsS --data-urlencode access_token@- -d "grant_type=access_token&service=$registry&tenant=$tenant" \
        "https://$registry/oauth2/exchange" |
    jq -er .refresh_token |
    docker login "$registry" -u 00000000-0000-0000-0000-000000000000 --password-stdin

image="$registry/runner:$revision"
docker pull -q "$image"
release=$(mktemp -d "release-$revision.XXXXXX")
tar -xzf "$work/worker.tar.gz" -C "$release"
test -x "$release/CodeEditor_Worker"
echo "Runner__Image=$image" > "$release/image.env"
chmod 755 "$release"

cat > /etc/systemd/system/editor-worker.service <<'UNIT'
[Unit]
After=docker.service network-online.target
Requires=docker.service

[Service]
User=editorworker
EnvironmentFile=/etc/editor.env
EnvironmentFile=/opt/editor/current/image.env
WorkingDirectory=/opt/editor/current
ExecStart=/opt/editor/current/CodeEditor_Worker
Restart=always
RestartSec=10
TimeoutStopSec=90

[Install]
WantedBy=multi-user.target
UNIT
systemctl daemon-reload
systemctl enable editor-worker
previous=$(readlink current || true)
ln -sfn "$release" current
if ! systemctl restart editor-worker || ! (sleep 5 && systemctl is-active --quiet editor-worker); then
    if [[ -n $previous ]]; then
        ln -sfn "$previous" current
        systemctl restart editor-worker
    fi
    exit 1
fi

# Retain the previous release for recovery. Only remove this worker's older files.
for dir in release-*; do
    if [[ $dir == "$release" || $dir == "$previous" || ! -f $dir/image.env ]]; then continue; fi
    old=$(sed -n 's/^Runner__Image=//p' "$dir/image.env")
    if [[ $old == "$registry/runner:"* && $old != "$image" ]] && ! grep -Fxq "Runner__Image=$old" "$previous/image.env"; then
        docker image rm "$old" || true
    fi
    rm -rf "$dir"
done
echo "Worker active: $revision"
