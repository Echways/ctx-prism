# Installation

[English](../en/install.md) · [Русский](../ru/install.md) · [Documentation](README.md)

## Requirements

Use Linux x86_64 or aarch64 with systemd, root access, `curl`, `tar`, `sha256sum`, `runuser`, `useradd`, `unzip`, `jq` and `flock`. Prepare [HTTPS](configuration.md) first.

Fresh installs on ctx-ui 0.2.1+ skip OIDC by default. After installation, open **Prism → Registration** and [set up sign-in](access.md) by email or via **OAuth → OpenID Connect**. For a dedicated cabinet application, pass `PRISM_EXTENSION_LOGIN=false` or the `PRISM_OIDC_*` settings. ctx-ui 0.2.0 requires a dedicated application.

## Install or update

On a new host the installer downloads the latest stable [ctx-ui](https://github.com/Echways/ctx-ui/blob/main/docs/en/install.md) and installs it before Prism. Enter the public HTTPS address and listen address when prompted. For automation, set `CTX_UI_PUBLIC_URL` and `CTX_UI_LISTEN` in the installer environment.

For existing official systemd installations, the online installer offers a newer stable ctx-ui when available. Type `y` to update and restart ctx-ui before installing Prism. Enter skips the update. Local packages, runs without a terminal and failed release checks keep the current version. Prism requires ctx-ui 0.2.0 or newer with extension API 3.2.

```bash
curl -fsSL https://github.com/Echways/ctx-prism/releases/latest/download/install.sh | sudo bash
```

The installer verifies the ZIP checksum and manifest, configures the cabinet and restarts ctx-ui. Run `sudo ctx-ui extension list` and `sudo ctx-ui health`. Look for `ctx-prism` with status `ok`, then [link the first account](getting-started.md).

To check the installed version, open **Prism** in the admin panel. Clicking the Prism version asks GitHub for the latest stable Prism release and links to its notes if a newer version is available. The check runs on demand and leaves Prism and ctx-ui unchanged. To update Prism, rerun the installer above.

## Specific release

To pin Prism, download `install.sh` from the chosen [release](https://github.com/Echways/ctx-prism/releases) and run `sudo bash install.sh vX.Y.Z` with its exact tag. Without a tag the current installer selects the latest stable release.

## From source

Follow [Build from source](build.md), then run this from the repository root.

```bash
version=$(dotnet msbuild src/CtxPrism/CtxPrism.csproj -getProperty:Version)
sudo bash scripts/install.sh "v$version" dist
```

## Update and rollback

Keep the previous installer, `ctx-prism.zip` and `SHA256SUMS`. Stop ctx-ui with `sudo systemctl stop ctx-ui`. Back up the entire `/var/lib/ctx-ui/extension-data/ctx-prism/` directory, including `profiles.db`, and the protected `/etc/ctx-ui/ctx-ui.env`. Preserve ownership and permissions. Run `sudo systemctl start ctx-ui`.

Repeat the one-line command to update Prism. To roll back, use the previous installer and matching tag, passing the directory containing both saved files as the second argument. If the schema changed, restore the matching data backup while the service is stopped. Check health and sign-in again.

## Remove

Run `sudo ctx-ui extension remove ctx-prism` and `sudo systemctl restart ctx-ui`. Omitting `--purge` preserves data. If no other cabinet provider will replace Prism, [disable the cabinet](configuration.md) before restarting.
