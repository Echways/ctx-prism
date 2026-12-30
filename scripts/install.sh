#!/usr/bin/env bash
set +x
set -euo pipefail
export -n PRISM_OIDC_ISSUER PRISM_OIDC_CLIENT_ID PRISM_OIDC_CLIENT_SECRET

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
    echo "Cabinet setup prompts for PRISM_OIDC_ISSUER, PRISM_OIDC_CLIENT_ID and PRISM_OIDC_CLIENT_SECRET when missing."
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

# The CLI and systemd both read this file. Never source it as shell code.
settings=/etc/ctx-ui/ctx-ui.env
[[ -f "$settings" && ! -L "$settings" ]] || fail "expected a regular $settings"
declare -A cabinet=()
while IFS= read -r line || [[ -n "$line" ]]; do
    case "${line,,}" in
        ctxui__cabinet__enabled=*|ctxui__cabinet__issuer=*|ctxui__cabinet__clientid=*|ctxui__cabinet__clientsecret=*)
            key="${line%%=*}"
            key="${key,,}"
            [[ ! -v cabinet[$key] ]] || fail "duplicate $key in $settings"
            cabinet[$key]="${line#*=}"
            ;;
    esac
done < "$settings"

additions=()
setting() {
    local name="CtxUi__Cabinet__$1" input="PRISM_OIDC_$2" key value
    key="${name,,}"
    if [[ -v cabinet[$key] ]]; then
        value="${cabinet[$key]}"
    else
        value="${!input:-}"
        if [[ -z "$value" && -t 0 ]]; then
            if [[ "$1" == ClientSecret ]]; then
                read -rs -p "OIDC client secret: " value || fail "missing $input"
                echo >&2
            else
                read -r -p "OIDC $1: " value || fail "missing $input"
            fi
        fi
        additions+=("$name=$value")
    fi
    [[ -n "$value" ]] || fail "provide $input or configure $name in $settings"
    [[ "$value" != *[[:cntrl:]]* && "$value" != *\\* && "$value" != [[:space:]\"\']* && "$value" != *[[:space:]] ]] ||
        fail "$name must be a plain single-line value without escapes or surrounding whitespace"
    if [[ "$1" == Issuer ]]; then
        [[ "$value" =~ ^https://[a-zA-Z0-9.-]+(:[0-9]+)?(/[^?#[:space:]]*)?$ ]] ||
            fail "expected an HTTPS OIDC issuer without credentials, query or fragment"
    fi
}

enabled="${cabinet[ctxui__cabinet__enabled]-true}"
case "${enabled,,}" in
    true)
        setting Issuer ISSUER
        setting ClientId CLIENT_ID
        setting ClientSecret CLIENT_SECRET
        [[ -v cabinet[ctxui__cabinet__enabled] ]] || additions+=("CtxUi__Cabinet__Enabled=true")
        ;;
    false) echo "Cabinet explicitly disabled in $settings" ;;
    *) fail "invalid CtxUi__Cabinet__Enabled in $settings" ;;
esac

if (( ${#additions[@]} )); then
    [[ "$(stat -c '%U:%G:%a' "$settings")" == root:ctx-ui:640 ]] ||
        fail "expected root:ctx-ui and mode 0640 on $settings"
    updated=$(mktemp /etc/ctx-ui/.prism.XXXXXXXX)
    trap 'rm -f -- "$updated"; rm -rf -- "$work"' EXIT
    cat "$settings" > "$updated"
    printf '\n' >> "$updated"
    printf '%s\n' "${additions[@]}" >> "$updated"
    chown root:ctx-ui "$updated"
    chmod 0640 "$updated"
fi

# The official CLI runs under the system account and must be able to read the archive.
chmod 0711 "$work"
chmod 0644 "$work/ctx-prism.zip"
"$ctx" extension install "$work/ctx-prism.zip"
"$ctx" extension list | awk -v version="${tag#v}" '
    $1 == "ctx-prism" && $2 == version && $3 == "ok" { found = 1 }
    END { exit !found }
' || fail "Prism is not enabled or failed catalog validation"

if (( ${#additions[@]} )); then
    cp -p "$settings" "$work/settings.before"
    mv -f "$updated" "$settings"
fi

recover() {
    if (( ${#additions[@]} )); then
        cp -p "$work/settings.before" "$settings"
        systemctl restart ctx-ui || echo "ctx-ui recovery restart failed" >&2
    fi
    fail "$1; see the Prism installation guide"
}

systemctl restart ctx-ui || recover "restart failed"
for ((attempt = 0; attempt < 30; attempt++)); do
    if systemctl is-active --quiet ctx-ui && "$ctx" health; then
        echo "ctx-prism $tag installed"
        exit 0
    fi
    sleep 1
done
recover "ctx-ui failed its health check"
