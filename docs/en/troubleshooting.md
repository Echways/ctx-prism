# Troubleshooting

[English](../en/troubleshooting.md) · [Русский](../ru/troubleshooting.md) · [Documentation](README.md)

## Prism is missing or not loading

Check that the installed ctx-ui version is `0.2.0` or newer and supports extension API 3.2.

```sh
sudo ctx-ui version
```

List extensions and confirm that `ctx-prism` shows `ok`.

```sh
sudo ctx-ui extension list
```

If Prism still does not load, check ctx-ui health and recent service logs.

```sh
sudo ctx-ui health
sudo journalctl -u ctx-ui -n 100
```

## No sign-in method is available

In **Prism → Registration**, check that email codes are enabled and saved, or enable browser sign-in and a provider under **OAuth**. Verify the [sign-in settings](access.md) and restart ctx-ui after editing its environment file.

## Email code or invitation fails

- Check the spam folder and use the latest code in the browser that requested it. Request a replacement after one minute. A code expires after ten minutes or five failed attempts.
- Open the entire invitation link with JavaScript enabled. A new invitation for the same client replaces the previous link. If the link expired, ask the operator for a new one.

## Sign-in fails or returns HTTP 403

For a dedicated OIDC application, check the callback URL. Replace the sample domain with your own.

`https://mcp.example.com/cabinet/callback`

A 403 can happen after revocation or when a binding is missing. In the Prism panel, check that the app’s `iss` and `sub` values match exactly, including case.

Do not share secrets or raw logs.

## Cabinet returns 404

Check the full path `/cabinet/extensions/ctx-prism/`, proxy routing and [cabinet settings](configuration.md). A manual ZIP install requires explicit host configuration.
