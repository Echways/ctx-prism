#!/usr/bin/env bash
set -euo pipefail

ctx_version=0.2.0
ctx=/usr/local/bin/ctx-ui
ctx_base="https://github.com/Echways/ctx-ui/releases/download/v$ctx_version"
prism_base=https://github.com/Echways/ctx-prism/releases/download

fail() {
    echo "ctx-prism: $*" >&2
    exit 1
}

if [[ "${1:-}" == --help ]]; then
    echo "Usage: sudo bash install.sh vX.Y.Z [local-release-directory]"
    exit 0
fi

tag="${1:-}"
[[ $# -le 2 && "$tag" =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "expected a Prism release tag vX.Y.Z"
[[ "$EUID" -eq 0 ]] || fail "run as root"
[[ -d /run/systemd/system ]] || fail "systemd is required"

for tool in curl sha256sum unzip jq flock systemctl; do
    command -v "$tool" >/dev/null || fail "required command not found: $tool"
done

check_ctx_version() {
    local installed
    installed="$("$ctx" version)" || fail "could not read the installed ctx-ui version"
    [[ "$installed" == "$ctx_version" ]] || fail "ctx-ui $installed is incompatible, expected $ctx_version"
}

if [[ -x "$ctx" ]]; then
    check_ctx_version
elif command -v ctx-ui >/dev/null || [[ -e "$ctx" || -e /opt/ctx-ui || -e /etc/ctx-ui ||
    -e /var/lib/ctx-ui || -e /etc/systemd/system/ctx-ui.service ]]; then
    fail "an existing ctx-ui installation could not be identified as the official systemd installation"
fi

work="$(mktemp -d /run/ctx-prism.XXXXXXXX)"
trap 'rm -rf -- "$work"' EXIT

if [[ $# -eq 2 ]]; then
    cp -- "$2/ctx-prism.zip" "$2/SHA256SUMS" "$work/"
else
    for asset in ctx-prism.zip SHA256SUMS; do
        curl -fsSL --max-time 120 -o "$work/$asset" "$prism_base/$tag/$asset"
    done
fi

(
    cd "$work"
    read -r checksum name extra < SHA256SUMS
    [[ "$checksum" =~ ^[0-9a-f]{64}$ && "$name" == ctx-prism.zip && -z "$extra" ]] || fail "invalid checksum file"
    printf '%s  ctx-prism.zip\n' "$checksum" | sha256sum --check --status || fail "ZIP checksum mismatch"
    unzip -p ctx-prism.zip extension.json |
        jq -e --arg version "${tag#v}" '.id == "ctx-prism" and .api == "3.2" and .version == $version' \
            >/dev/null || fail "unexpected extension manifest"
)

if [[ ! -x "$ctx" ]]; then
    curl -fsSL --max-time 60 -o "$work/ctx-ui-install.sh" "$ctx_base/install.sh"
    CTX_UI_DOWNLOAD_URL="$ctx_base" bash "$work/ctx-ui-install.sh" --version "$ctx_version"
fi

# Serialize with the official ctx-ui update and service commands.
exec 9>/run/ctx-ui-install.lock
flock -n 9 || fail "another installation or service operation is in progress"
check_ctx_version

# The official CLI runs under the system account and must be able to read the archive.
chmod 0711 "$work"
chmod 0644 "$work/ctx-prism.zip"
"$ctx" extension install "$work/ctx-prism.zip"
"$ctx" extension list | awk -v version="${tag#v}" '
    $1 == "ctx-prism" && $2 == version && $3 == "ok" { found = 1 }
    END { exit !found }
' || fail "Prism is not enabled or failed catalog validation"

systemctl restart ctx-ui || fail "restart failed; see recovery in the Prism README"
for ((attempt = 0; attempt < 30; attempt++)); do
    if systemctl is-active --quiet ctx-ui && "$ctx" health; then
        echo "ctx-prism $tag installed"
        exit 0
    fi
    sleep 1
done
fail "ctx-ui failed its health check; see recovery in the Prism README"
