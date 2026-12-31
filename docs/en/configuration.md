# Configuration

[English](../en/configuration.md) · [Русский](../ru/configuration.md) · [Documentation](README.md)

See [registration, connected providers, email and second-factor recovery](access.md) for additional sign-in options.

## Before installation

Serve ctx-ui over HTTPS. Forward `/cabinet/` and `/connect/` to ctx-ui and configure trusted proxies when terminating TLS at a reverse proxy.

Fresh installs on ctx-ui 0.2.1+ skip OIDC by default. After installation, open **Prism → Registration** and [set up sign-in](access.md) by email or via **OAuth → OpenID Connect**. For a dedicated cabinet application, pass `PRISM_EXTENSION_LOGIN=false` or the `PRISM_OIDC_*` settings. ctx-ui 0.2.0 requires a dedicated application.

## Dedicated OIDC application

Register a confidential OpenID Connect application for the authorization code flow. Set the exact redirect URI on your public domain to `https://mcp.example.com/cabinet/callback`.

## Installer inputs

The installer prompts for missing values and hides the secret as you type. For unattended setup, inject these variables into the root process through your secret manager. Keep secrets out of command arguments, shell history and Git.

| Installer variable | Stored setting | Value |
| --- | --- | --- |
| `PRISM_OIDC_ISSUER` | `CtxUi__Cabinet__Issuer` | Exact HTTPS issuer, e.g. `https://id.example.org` |
| `PRISM_OIDC_CLIENT_ID` | `CtxUi__Cabinet__ClientId` | OIDC application ID |
| `PRISM_OIDC_CLIENT_SECRET` | `CtxUi__Cabinet__ClientSecret` | Application secret |

Use plain single-line values without surrounding quotes, backslashes or leading or trailing whitespace. Without a terminal, missing required values stop Prism setup. A newly installed ctx-ui service may already be running.

## Changing settings

The installer adds `CtxUi__Cabinet__Enabled=true` to `/etc/ctx-ui/ctx-ui.env` by default. Existing values take precedence, including an explicit `false`. For a manual ZIP installation, enable the cabinet and choose either [extension login](access.md) on ctx-ui 0.2.1+ or the three OIDC settings above. Keep the file owned by `root:ctx-ui` with mode `0640`.

To rotate the secret or disable the cabinet, edit the existing entry with `sudoedit /etc/ctx-ui/ctx-ui.env` and run `sudo systemctl restart ctx-ui`. Setting `CtxUi__Cabinet__Enabled=false` preserves bindings. Use one cabinet binding provider per ctx-ui instance.

## Cabinet links

To offer setup instructions, support or renewal, add the relevant lines to `/etc/ctx-ui/ctx-ui.env`. Replace the examples with your public HTTPS addresses and run `sudo systemctl restart ctx-ui`.

```ini
PRISM_SETUP_URL=https://example.org/connect
PRISM_SUPPORT_URL=https://example.org/help
PRISM_RENEWAL_URL=https://example.org/renew
```

All links are optional and shared by every client. Keep tokens and personal data out of URLs. The `SetupUrl`, `SupportUrl` and `RenewalUrl` values in the `CtxUi:Extensions:ctx-prism` section take precedence over these environment variables. Sign in to verify the links. Missing and non-HTTPS URLs stay hidden.
