#!/usr/bin/env bash
set -euo pipefail

# Exercise the installer functions in a controlling terminal with piped stdin.
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
sed -n '/^offer_ctx_update() {/,/^}/p' scripts/install.sh > "$work/offer.sh"
cd "$work"
cat >>offer.sh <<'BASH'
set -eu
ctx_version=0.2.9
ctx=mock_ctx
mock_ctx() { echo "$*" >called; }
latest_tag() { [[ "$release" != unavailable ]] && echo "$release"; }
offer_ctx_update
BASH

check() {
    export release="$1"
    : >called
    printf '%s\n' "$2" | script -qec 'cat offer.sh | bash' /dev/null >output
    if [[ "$3" == prompt ]]; then
        grep -Fq 'Update ctx-ui from 0.2.9 to 0.2.10?' output
    else
        ! grep -Fq 'Update ctx-ui' output || exit 1
    fi
    [[ "$(cat called)" == "${4:-}" ]]
}
check v0.2.10 yes prompt 'update 0.2.10'
check v0.2.10 '' prompt
check v0.2.10 n prompt
check v0.2.9 y silent
check v0.2.8 y silent
check unavailable y silent
