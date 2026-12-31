# Getting started

[English](../en/getting-started.md) · [Русский](../ru/getting-started.md) · [Documentation](README.md)

1. [Install Prism](install.md). Use your own domain in place of `mcp.example.com` throughout.
2. Open the ctx-ui admin panel. If this is your first administrator, run `sudo ctx-ui admin add admin` and use the private panel URL it prints. Keep that URL and password private.
3. For ctx-ui 0.2.1 and later, fresh installations skip the dedicated OIDC setup by default. In **Prism > Registration**, choose either:
   - **Shared OAuth**: open **OpenID Connect** and enable browser login.
   - **Email**: configure SMTP as described in [access.md](access.md).
4. Create a client. Enable invitations and save. Then open **Prism > Invitations** to invite users.

## Optional dedicated OIDC binding

[Configure a dedicated application](configuration.md). To bind an account manually, open **Accounts > Bind an account**. Use claims verified by your identity provider:

| Field | Value |
| --- | --- |
| Identity issuer | Exact `iss`, including any path and trailing slash |
| Account subject | User’s `sub` for this OIDC application. An email address can differ from this value. |
| ctx-ui client | Match the client name and UUID before granting access |

## Finish setup

1. Click **Bind account**. Look for **Account bound.** and check the new entry. Search by subject, nickname, issuer, client name or UUID. Results are grouped by issuer. Select **Show more** to see the next ten accounts.
2. Open [the cabinet](cabinet.md) in a private window with the linked account. Verify the name and limits. Share only the cabinet URL.

The panel follows its selected language (English or Russian). Clients see the cabinet in Russian.
