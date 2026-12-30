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

## Sign-in fails or returns HTTP 403

Use your own domain in the registered callback URL, for example

`https://mcp.example.com/cabinet/callback`

A 403 can happen after revocation or when a binding is missing. In the Prism panel, check that the app’s `iss` and `sub` values match exactly, including case.

Do not share secrets or raw logs.

## Cabinet returns 404

Check the full path `/cabinet/extensions/ctx-prism/`, proxy routing and [cabinet settings](configuration.md). A manual ZIP install requires explicit host configuration.
