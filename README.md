<div align="center">

# ctx-prism

**A personal account page for [ctx-ui](https://github.com/Echways/ctx-ui) clients.**
Clients can check access, remaining tool calls and device limits from a single link.

**English** · [Русский](README.ru.md)

[![Releases](https://img.shields.io/github/v/release/Echways/ctx-prism)](https://github.com/Echways/ctx-prism/releases)
[![CI](https://github.com/Echways/ctx-prism/actions/workflows/release.yml/badge.svg?event=pull_request)](https://github.com/Echways/ctx-prism/actions/workflows/release.yml)
[![License](https://img.shields.io/badge/license-GPL--3.0-blue)](LICENSE)

</div>

## Why Prism

- **For clients.** Sign in by email or through a connected provider. Check when the quota resets, review recent calls and see active devices.
- **For operators.** Invite someone to an existing client or let new users register with limits copied from a template.
- **Separate access.** Revoke a cabinet binding without changing the MCP key. Accounts linked to the same client see the same history.

[![Studio North client cabinet with quota and limits](docs/screenshots/cabinet.png)](docs/en/cabinet.md)

## Installation

Install the latest stable Prism on Linux with systemd. The same command works on a new server and on an existing ctx-ui installation.

```bash
curl -fsSL https://github.com/Echways/ctx-prism/releases/latest/download/install.sh | sudo bash
```

On a new server the installer sets up the latest stable ctx-ui first. On an existing host, the interactive installer offers newer stable ctx-ui releases when available. Press Enter to keep your version. Run the same command again to update Prism.

See [installation](docs/en/install.md) for requirements, HTTPS setup and rollback. On ctx-ui 0.2.0, use a [dedicated OIDC application](docs/en/configuration.md).

## Quick start

1. Create a client in ctx-ui. [Configure sign-in](docs/en/access.md) by email or through a connected provider.
2. In **Prism → Registration**, enable **Allow one-time invitations** and save. Leave self-registration off for invitation-only access.
3. In **Prism → Invitations**, select the client, verify its UUID and send the invitation privately. The link expires in 24 hours.

[Walk through the first invitation](docs/en/getting-started.md) · [Browse all guides](docs/en/README.md)

## Documentation

| | |
| --- | --- |
| [Getting started](docs/en/getting-started.md) | Invite a user and verify the binding |
| [Installation](docs/en/install.md) | Install, update, back up and remove Prism |
| [Configuration](docs/en/configuration.md) | HTTPS, systemd, OIDC and support links |
| [Registration and sign-in](docs/en/access.md) | Providers, email codes, templates and recovery |
| [Client cabinet](docs/en/cabinet.md) | Check quotas, history and active devices |
| [Troubleshooting](docs/en/troubleshooting.md) | Diagnose installation and sign-in errors |
| [Build from source](docs/en/build.md) | Run tests and verify the ZIP |

## License

[GPL-3.0](LICENSE)
