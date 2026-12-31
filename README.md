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

On a new server the installer sets up the latest stable ctx-ui first. If a newer stable ctx-ui is available, the installer offers to update it. Press Enter to keep your version. Run the same command again to update Prism.

Fresh installs on ctx-ui 0.2.1+ skip OIDC by default. After installation, open **Prism → Registration** and [set up sign-in](docs/en/access.md) by email or via **OAuth → OpenID Connect**. For a dedicated cabinet application, pass `PRISM_EXTENSION_LOGIN=false` or the `PRISM_OIDC_*` settings. ctx-ui 0.2.0 requires a dedicated application.

## Quick start

1. Create a client in ctx-ui and choose a sign-in method in **Prism → Registration**.
2. Enable one-time invitations and save. Leave self-registration off for invitation-only access.
3. In **Prism → Invitations**, select the client, create a link and send it privately. It expires in 24 hours.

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
