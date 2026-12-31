# Client cabinet

[English](../en/cabinet.md) · [Русский](../ru/cabinet.md) · [Documentation](README.md)

## Check your access

Open `https://mcp.example.com/cabinet/extensions/ctx-prism/` on the domain your operator gave you. Sign in with the linked account. Your identity provider handles passwords and account recovery.

- **Доступ активен** means access is active. **Доступ отключён** means the operator has disabled it. **Срок доступа истёк** means access has expired.
- **Квота исчерпана** means the quota is exhausted. Check the reset time below the usage bar. Dates are in UTC. **Без лимита** means unlimited.
- The details show expiry, requests per minute, concurrent requests, devices and direct key access. Select **Обновить данные** to refresh.
- **Выйти** ends your local cabinet session. Sign out of your identity provider too on shared devices.

## Activity and devices

Expand **История запросов и устройства**. Hosts supporting `/cabinet/activity` show up to 50 recent calls, seven days of UTC totals and active devices. All accounts linked to the same client share these records. Arguments and response bodies stay private. This requires JavaScript. Use **Назад** and **Далее** to page through sections with more than seven entries. Select **Повторить** to retry after a temporary failure. No panel API key is needed.

## Setup and help

Only MCP tool calls (`tools/call`) count toward the quota. The usage bar shows remaining calls and the percentage used. The timestamp below the limits shows when the page loaded. Expand a question under **Подключение и помощь** for help. Operators can [add links](configuration.md) to setup instructions, support and renewal. The operator handles renewals.

## Revoke or replace a binding

In **Prism**, verify the issuer, subject and client UUID. Click **Revoke binding** and confirm. An open page retains its contents until refreshed. The next protected request returns HTTP 403. Revoke the old binding before linking that account to another client. To block MCP access, disable the gateway client separately.

ctx-ui checks the case-sensitive `iss` and `sub` on each protected request. A query parameter cannot select another client. The cabinet session grants no admin access. Verify isolation by signing in with two different linked accounts in separate browser profiles and refreshing both after revoking one.
