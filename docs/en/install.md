# Installation

[English](../en/install.md) · [Русский](../ru/install.md) · [Documentation](README.md)

## Requirements

Use Linux x86_64 or aarch64 with systemd, root access, `curl`, `tar`, `sha256sum`, `runuser`, `useradd`, `unzip`, `jq` and `flock`. Prepare [OIDC and HTTPS](configuration.md) first.

The installer uses the official [ctx-ui systemd installation](https://github.com/Echways/ctx-ui/blob/v0.2.0/docs/en/install.md) and requires exactly **0.2.0**. It stops on an incompatible installation. On a new machine, give the ctx-ui installer your public HTTPS address and listen address. Automation can set `CTX_UI_PUBLIC_URL` and `CTX_UI_LISTEN` in the installer environment.

## From source

Follow [Build from source](build.md), then run this from the repository root.

```bash
sudo bash scripts/install.sh v0.1.0 dist
```

## From a release

Choose a published tag in [Releases](https://github.com/Echways/ctx-prism/releases) and replace the example tag below. If no tag is listed, use the source instructions above.

```bash
(
  set -e
  tag=v0.1.0
  work=$(mktemp -d)
  trap 'rm -rf -- "$work"' EXIT
  curl -fsSL "https://github.com/Echways/ctx-prism/releases/download/$tag/install.sh" -o "$work/install.sh"
  sudo bash "$work/install.sh" "$tag"
)
```

The installer verifies the ZIP checksum and manifest, configures the cabinet and restarts ctx-ui. Run `sudo ctx-ui extension list` and `sudo ctx-ui health`. Look for `ctx-prism` with status `ok`, then [link the first account](getting-started.md).

## Update and rollback

Keep the previous installer, `ctx-prism.zip` and `SHA256SUMS`. Stop ctx-ui with `sudo systemctl stop ctx-ui`. Back up the entire `/var/lib/ctx-ui/extension-data/ctx-prism/` directory, including `profiles.db`, and the protected `/etc/ctx-ui/ctx-ui.env`. Preserve ownership and permissions. Run `sudo systemctl start ctx-ui`.

Repeat installation with the new tag. To roll back, use the previous installer and matching tag, passing the directory containing both saved files as the second argument. If the schema changed, restore the matching data backup while the service is stopped. Check health and sign-in again.

## Remove

Run `sudo ctx-ui extension remove ctx-prism` and `sudo systemctl restart ctx-ui`. Omitting `--purge` preserves data. If no other cabinet provider will replace Prism, [disable the cabinet](configuration.md) before restarting.
