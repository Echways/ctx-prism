#!/usr/bin/env bash
# Parse the entire installer before running it when streamed from curl.
{
set +x
set -euo pipefail
export -n PRISM_OIDC_ISSUER PRISM_OIDC_CLIENT_ID PRISM_OIDC_CLIENT_SECRET

ctx=/usr/local/bin/ctx-ui
prism_base=https://github.com/Echways/ctx-prism/releases/download

fail() {
    echo "ctx-prism: $*" >&2
    exit 1
}

latest_tag() {
    local releases="https://github.com/Echways/$1/releases" url tag
    url=$(curl -fsSIL --proto '=https' --max-time 30 --retry 2 -o /dev/null -w '%{url_effective}' "$releases/latest") ||
        fail "could not resolve the latest $1 release"
    tag="${url#"$releases/tag/"}"
    [[ "$tag" =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "unexpected $1 release URL"
    echo "$tag"
}

if [[ "${1:-}" == --help ]]; then
    echo "Usage: sudo bash install.sh [latest | vX.Y.Z [local-release-directory]]"
    echo "Defaults to latest Prism. Installs ctx-ui on new hosts. Interactive online installs offer newer ctx-ui releases [y/N]."
    echo "On ctx-ui 0.2.1+ new installations skip OIDC. Set PRISM_EXTENSION_LOGIN=false for dedicated OIDC."
    echo "Dedicated OIDC setup prompts for PRISM_OIDC_ISSUER, PRISM_OIDC_CLIENT_ID and PRISM_OIDC_CLIENT_SECRET when missing."
    exit 0
fi

tag="${1-latest}"
if [[ "$tag" == latest ]]; then
    (( $# <= 1 )) || fail "local packages require an explicit vX.Y.Z tag"
else
    [[ $# -le 2 && "$tag" =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "expected latest or a Prism release tag vX.Y.Z"
fi
[[ "$EUID" -eq 0 ]] || fail "run as root"
[[ -d /run/systemd/system ]] || fail "systemd is required"

for tool in curl sha256sum unzip jq flock systemctl; do
    command -v "$tool" >/dev/null || fail "required command not found: $tool"
done

read_ctx_version() {
    local installed
    installed="$("$ctx" version)" || fail "could not read the installed ctx-ui version"
    [[ "$installed" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "unexpected ctx-ui version"
    ctx_version="$installed"
}

check_ctx_version() {
    read_ctx_version
    [[ "$(printf '%s\n' 0.2.0 "$ctx_version" | sort -V | head -n 1)" == 0.2.0 ]] ||
        fail "ctx-ui $ctx_version lacks cabinet support. Update ctx-ui to 0.2.0 or newer first."
}

offer_ctx_update() {
    local ctx_tag latest_ctx_version answer
    if ! ctx_tag=$(latest_tag ctx-ui); then
        echo "Skipping optional ctx-ui update check" >&2
        return
    fi
    latest_ctx_version="${ctx_tag#v}"
    [[ "$ctx_version" != "$latest_ctx_version" &&
        "$(printf '%s\n' "$ctx_version" "$latest_ctx_version" | sort -V | head -n 1)" == "$ctx_version" ]] || return 0
    printf 'Update ctx-ui from %s to %s? This restarts ctx-ui. [y/N] ' "$ctx_version" "$latest_ctx_version" >/dev/tty
    if IFS= read -r answer </dev/tty && [[ "$answer" =~ ^[Yy]([Ee][Ss])?$ ]]; then
        "$ctx" update "$latest_ctx_version" < /dev/null
    fi
}

if [[ -x "$ctx" ]]; then
    read_ctx_version
    echo "Using installed ctx-ui $ctx_version"
elif command -v ctx-ui >/dev/null || [[ -e "$ctx" || -e /opt/ctx-ui || -e /etc/ctx-ui ||
    -e /var/lib/ctx-ui || -e /etc/systemd/system/ctx-ui.service ]]; then
    fail "an existing ctx-ui installation could not be identified as the official systemd installation"
fi

if [[ "$tag" == latest ]]; then
    tag=$(latest_tag ctx-prism)
fi
echo "Installing ctx-prism $tag"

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
    ctx_tag=$(latest_tag ctx-ui)
    ctx_base="https://github.com/Echways/ctx-ui/releases/download/$ctx_tag"
    echo "Installing ctx-ui $ctx_tag"
    curl -fsSL --max-time 60 -o "$work/ctx-ui-install.sh" "$ctx_base/install.sh"
    CTX_UI_DOWNLOAD_URL="$ctx_base" bash "$work/ctx-ui-install.sh" --version "${ctx_tag#v}" < /dev/null
elif [[ $# -lt 2 ]] && (: <> /dev/tty) 2>/dev/null; then
    offer_ctx_update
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
        ctxui__cabinet__extensionlogin=*|ctxui__cabinet__enabled=*|ctxui__cabinet__issuer=*|ctxui__cabinet__clientid=*|ctxui__cabinet__clientsecret=*)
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
        if [[ -z "$value" ]] && (: < /dev/tty) 2>/dev/null; then
            if [[ "$1" == ClientSecret ]]; then
                read -rs -p "OIDC client secret: " value < /dev/tty || fail "missing $input"
                echo >&2
            else
                read -r -p "OIDC $1: " value < /dev/tty || fail "missing $input"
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
        # 0.2.0 is the only supported host without extension login.
        default_login=false
        if [[ "$ctx_version" != 0.2.0 &&
              ! -v cabinet[ctxui__cabinet__issuer] && ! -v cabinet[ctxui__cabinet__clientid] &&
              ! -v cabinet[ctxui__cabinet__clientsecret] &&
              -z "${PRISM_OIDC_ISSUER:-}${PRISM_OIDC_CLIENT_ID:-}${PRISM_OIDC_CLIENT_SECRET:-}" ]]; then
            default_login=true
        fi
        login="${cabinet[ctxui__cabinet__extensionlogin]-${PRISM_EXTENSION_LOGIN:-$default_login}}"
        [[ "${login,,}" == true || "${login,,}" == false ]] || fail "invalid extension login setting"
        if [[ "${login,,}" == true ]]; then
            [[ "$ctx_version" != 0.2.0 ]] || fail "extension login requires ctx-ui 0.2.1 or later"
            [[ -v cabinet[ctxui__cabinet__extensionlogin] ]] || additions+=("CtxUi__Cabinet__ExtensionLogin=true")
        else
            setting Issuer ISSUER
            setting ClientId CLIENT_ID
            setting ClientSecret CLIENT_SECRET
        fi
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
        echo "ctx-prism $tag installed on ctx-ui $ctx_version"
        if [[ "${enabled,,}" == true ]]; then
            if [[ "${login,,}" == true ]]; then
                echo "Open Prism > Registration to set up email or connect a provider in OAuth before sending invitations."
            else
                echo "Bind an account in Prism > Accounts, then open /cabinet/extensions/ctx-prism/ on your HTTPS domain."
            fi
        fi
        exit 0
    fi
    sleep 1
done
recover "ctx-ui failed its health check"
}
