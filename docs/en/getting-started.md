# Getting started

[English](../en/getting-started.md) · [Русский](../ru/getting-started.md) · [Documentation](README.md)

## Before you start

1. [Install Prism](install.md). Use your own domain in place of `mcp.example.com` throughout.
2. Open the ctx-ui admin panel. If this is your first administrator, run `sudo ctx-ui admin add admin` and use the private panel URL it prints. Keep that URL and password private.
3. Create a client in ctx-ui with the intended inbounds and limits. Use separate clients for users who should have separate quotas or history.

## Invite the first user

On ctx-ui 0.2.1 or later, [configure email or a provider](access.md). In **Prism → Registration**, enable **Allow one-time invitations**, leave self-registration off and save.

![Registration with email codes and invitations enabled](../screenshots/registration-en.png)

Open **Prism → Invitations** and select **Choose a client**. Search by name or paste part of the UUID. Compare the complete UUID before selecting a row. Press Escape to keep the previous selection.

![Two matching clients with distinct UUIDs](../screenshots/picker-en.png)

Verify the selected client, then click **Create invitation**. Send the link privately. It works once, expires in 24 hours and replaces any earlier invitation for that client.

![Studio North selected for a one-time invitation](../screenshots/invitations-en.png)

The recipient opens the link with JavaScript enabled, verifies their identity and chooses a nickname. For later visits, use `https://mcp.example.com/cabinet/extensions/ctx-prism/`.

## Check the binding

Open **Prism → Accounts**. Search by subject, nickname, issuer, client name or UUID. Results are grouped by issuer. Select **Show more** to see the next ten accounts.

![Accounts grouped by issuer with the linked client and UUID](../screenshots/accounts-en.png)

Ask the recipient to verify the client name and limits in [the cabinet](cabinet.md). The panel supports English and Russian. The client cabinet is in Russian.

## Optional dedicated OIDC binding

[Configure a dedicated application](configuration.md). To bind an account manually, open **Accounts > Bind an account**. Use claims verified by your identity provider:

| Field | Value |
| --- | --- |
| Identity issuer | Exact `iss`, including any path and trailing slash |
| Account subject | User’s `sub` for this OIDC application. An email address can differ from this value. |
| ctx-ui client | Match the client name and UUID before granting access |

Click **Bind account** and check the new entry under **Accounts**. On ctx-ui 0.2.0 this is the only supported sign-in flow.
