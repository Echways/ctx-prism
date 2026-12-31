# Registration and sign-in

[English](../en/access.md) · [Русский](../ru/access.md) · [Documentation](README.md)

These sign-in options require ctx-ui 0.2.1 or later. ctx-ui 0.2.0 supports manual OIDC bindings only. Back up ctx-ui data, protection keys and `profiles.db` before upgrading. Prism migrates database version 1 to 2.

## Sign-in options

Open `https://mcp.example.com/cabinet/access` on your domain. The existing `/cabinet/extensions/ctx-prism/` link also leads to sign-in. Proxy both `/cabinet/` and `/connect/` over HTTPS on the same host.

### OIDC and connected providers

Keep the [dedicated cabinet application](configuration.md) if desired. When browser sign-in is enabled, active ctx-ui OAuth providers appear alongside it. They retain their existing callback URLs. Identities from different applications and email sign-in stay separate even if email addresses match.

### Without a dedicated OIDC application

On a compatible host with Prism installed, set `CtxUi__Cabinet__Enabled=true` and `CtxUi__Cabinet__ExtensionLogin=true` in `/etc/ctx-ui/ctx-ui.env`. Remove the Cabinet Issuer, ClientId and ClientSecret entries if retiring that application. Fresh installations on compatible hosts use this mode by default. Existing settings take precedence.

### Email

Configure an SMTP relay supporting STARTTLS. In the same file set `PRISM_SMTP_HOST`, `PRISM_SMTP_FROM`, `PRISM_SMTP_USER`, `PRISM_SMTP_PASSWORD` and optionally `PRISM_SMTP_PORT` (default 587). Keep the file owned by root:ctx-ui with mode 0640. Restart ctx-ui. Enable **Email codes** in **Prism → Registration**. A code lasts 10 minutes with five attempts. Sending a replacement after one minute invalidates the old code. Complete verification in the same browser. Restarting clears pending email challenges.

![Email sign-in with a field for the address and a button to request a code](../screenshots/sign-in.png)

The cabinet is in Russian. Enter your address, select **Получить код** and enter the eight digits from the most recent email.

## Granting access

Manual bindings remain available by default. Combine options in **Prism** and click **Save registration settings**.

1. For **Allow self-registration**, select a dedicated template client with appropriate inbounds, limited quota and expiry. A verified account receives a separate client with fresh credentials and counters. The expiry date, limits and access policy are copied. The template’s metadata, secrets, devices and history stay private. Changes affect future registrations only. Each distinct identity can obtain its own quota.
2. For invitation-only registration, disable self-registration and enable **Allow one-time invitations**. Create a client in ctx-ui, select it in Prism and click **Prism → Invitations → Create invitation**. Deliver the link privately. The recipient verifies an identity and enters a nickname. The first successful registration consumes the link. Links require JavaScript and expire in 24 hours. Issuing another replaces the previous link. Disabling invitations clears all pending links.
3. [Manual bindings](getting-started.md) work for existing accounts. For email use issuer `urn:ctx-ui:email` and a lowercase address as subject.

All identities bound to a client share its history. Use separate clients for separate users. Revocation blocks automatic re-enrollment for that identity. Cabinet login does not disclose MCP credentials. [Configure connection instructions and support](configuration.md) separately.

## Second factor and recovery

After email or provider verification, select **Настроить второй фактор через приложение**. Enter the displayed secret into a TOTP app (6 digits, 30 seconds), confirm the current code and save the single-use recovery code separately. Use a fresh code on the next sign-in. If the device is lost, enter the recovery code after the first factor. It clears the old factor and invalidates existing sessions. Set up a replacement immediately.

Prism stores no local password. Use provider recovery or request another email code. If both authenticator and recovery code are lost, contact the administrator. After independent identity verification, the administrator can revoke the binding and invite the user back to the same client. Never send codes or secrets to support.
