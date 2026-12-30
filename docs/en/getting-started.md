# Getting started

[English](../en/getting-started.md) · [Русский](../ru/getting-started.md) · [Documentation](README.md)

1. [Configure your OIDC application](configuration.md) and [install Prism](install.md). Use your own domain in place of `mcp.example.com` throughout.
2. Open the ctx-ui admin panel. If this is your first administrator, run `sudo ctx-ui admin add admin` and use the private panel URL it prints. Keep that URL and password private.
3. Create a gateway client in **Clients** or select an existing one. In **Prism**, fill in the fields below using claims verified by your identity provider.

| Field | Value |
| --- | --- |
| Identity issuer | Exact `iss`, including any path and trailing slash |
| Account subject | User’s `sub` for this OIDC application. An email address can differ from this value. |
| ctx-ui client | Match the client name and UUID before granting access |

## Finish setup

1. Click **Bind account**. Look for **Account bound.** and check the new entry.
2. Open [the cabinet](cabinet.md) in a private window with the linked account. Verify the name and limits. Share only the cabinet URL.

The operator controls are in English. Clients see the cabinet in Russian.
