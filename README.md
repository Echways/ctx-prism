<div align="center">

# ctx-prism

**A personal account page for [ctx-ui](https://github.com/Echways/ctx-ui) clients.**
Give clients one link to check their access, quota usage and limits without asking an operator.

**English** · [Русский](README.ru.md)

[![Releases](https://img.shields.io/github/v/release/Echways/ctx-prism)](https://github.com/Echways/ctx-prism/releases)
[![CI](https://github.com/Echways/ctx-prism/actions/workflows/release.yml/badge.svg?event=pull_request)](https://github.com/Echways/ctx-prism/actions/workflows/release.yml)
[![License](https://img.shields.io/badge/license-GPL--3.0-blue)](LICENSE)

</div>

[Registration, provider sign-in, email codes and second-factor recovery](docs/en/access.md)

## Why Prism

- **For clients.** Sign in with an existing OpenID Connect account. Check usage, reset time, expiry and device limits on one page.
- **For operators.** Link an account to a gateway client in the **Prism** panel. Revoke cabinet access without changing the client’s MCP key.
- **One URL for everyone.** ctx-ui checks the signed-in identity on every request. The link contains no token or client ID.

## Installation

Install the latest stable Prism on Linux with systemd. The same command works on a new server and on an existing ctx-ui installation.

```bash
curl -fsSL https://github.com/Echways/ctx-prism/releases/latest/download/install.sh | sudo bash
```

On a new server the installer sets up the latest stable ctx-ui first. It leaves an existing compatible ctx-ui at its current version. Run the same command again to update Prism.

The cabinet is enabled by default. [Register an OIDC application](docs/en/configuration.md) with the callback `https://mcp.example.com/cabinet/callback` on your domain. The installer prompts for missing credentials and hides the secret. See [requirements and backups](docs/en/install.md).

## Quick start

1. Open **Prism** in the ctx-ui admin panel. Choose a gateway client.
2. Enter the provider’s exact `iss` and the user’s `sub` for this application. Click **Bind account**.
3. Share `https://mcp.example.com/cabinet/extensions/ctx-prism/` on your domain. The client signs in and checks their name and limits.

## [Documentation](docs/en/README.md)

| | |
| --- | --- |
| [Getting started](docs/en/getting-started.md) | Connect the first account and verify access |
| [Installation](docs/en/install.md) | Install, update, back up and remove Prism |
| [Configuration](docs/en/configuration.md) | HTTPS, OpenID Connect and systemd settings |
| [Client cabinet](docs/en/cabinet.md) | Check usage, sign out and revoke a binding |
| [Troubleshooting](docs/en/troubleshooting.md) | Diagnose installation and sign-in errors |
| [Build from source](docs/en/build.md) | Test, package and verify the ZIP |

## License

[GPL-3.0](LICENSE)
