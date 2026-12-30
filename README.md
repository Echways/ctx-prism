<div align="center">

# ctx-prism

**A personal account page for [ctx-ui](https://github.com/Echways/ctx-ui) clients.**
Give clients one link to check their access, quota usage and limits without asking an operator.

**English** · [Русский](README.ru.md)

[![Releases](https://img.shields.io/badge/GitHub-Releases-blue)](https://github.com/Echways/ctx-prism/releases)
[![CI](https://github.com/Echways/ctx-prism/actions/workflows/release.yml/badge.svg?event=pull_request)](https://github.com/Echways/ctx-prism/actions/workflows/release.yml)
[![License](https://img.shields.io/badge/license-GPL--3.0-blue)](LICENSE)

</div>

## Why Prism

- **For clients.** Sign in with an existing OpenID Connect account. Check usage, reset time, expiry and device limits on one page.
- **For operators.** Link an account to a gateway client in the **Prism** panel. Revoke cabinet access without changing the client’s MCP key.
- **One URL for everyone.** ctx-ui checks the signed-in identity on every request. The link contains no token or client ID.

## Installation

The Prism installer enables the cabinet by default on Linux with systemd. It installs ctx-ui **0.2.0** if needed. Register an OIDC application with the callback `https://mcp.example.com/cabinet/callback`, replacing the host with your public HTTPS domain.

From the repository root with .NET 10 installed, run

```bash
scripts/package.sh 0.1.0 &&
  sudo bash scripts/install.sh v0.1.0 dist
```

Enter the issuer, application ID and secret when prompted. See [Installation](docs/en/install.md) for release packages, prerequisites and upgrades.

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
