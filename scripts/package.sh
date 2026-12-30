#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
version="${1:-$(dotnet msbuild src/CtxPrism/CtxPrism.csproj -getProperty:Version)}"
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "Expected a version in X.Y.Z format" >&2; exit 1; }

work="$(mktemp -d)"
trap 'rm -rf -- "$work"' EXIT
dotnet publish src/CtxPrism/CtxPrism.csproj -c Release -p:Version="$version" -o "$work/publish"
mkdir -p dist
install -m 644 "$work/ctx-prism-$version.zip" dist/ctx-prism.zip
(cd dist && sha256sum ctx-prism.zip > SHA256SUMS)
