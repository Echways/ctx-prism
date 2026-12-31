# Client cabinet

[English](../en/cabinet.md) · [Русский](../ru/cabinet.md) · [Documentation](README.md)

## Check your access

Open `https://mcp.example.com/cabinet/extensions/ctx-prism/` on the domain your operator gave you. Sign in with the linked account. Use the same [sign-in method](access.md) you used for registration.

![Client name, access status, quota and limits for Studio North](../screenshots/cabinet.png)

| Status | What to do |
| --- | --- |
| Доступ активен | Access is active. Check the limits below the usage bar. |
| Доступ отключён | Ask the operator why access was disabled. |
| Срок доступа истёк | Contact the operator to renew access. |
| Квота исчерпана | Check the next reset time or ask the operator about the quota. |

Only MCP tool calls (`tools/call`) count toward the quota. In the example, 1,850 of 5,000 calls have been used and 3,150 remain. **Без лимита** means unlimited. Dates are in UTC.

Select **Обновить данные** to refresh the limits and timestamp. **Выйти** ends your cabinet session. On a shared device, also sign out of your identity provider.

## Activity and devices

Expand **История запросов и устройства**. Hosts supporting `/cabinet/activity` show up to 50 recent calls, seven days of UTC totals and active devices. All accounts linked to the same client share these records. Arguments and response bodies stay private. This requires JavaScript. Use **Назад** and **Далее** to page through sections with more than seven entries. Select **Повторить** to retry after a temporary failure. No panel API key is needed.

![Recent calls, daily totals and active devices with sample data](../screenshots/activity.png)

## Setup and help

Expand a question under **Подключение и помощь** for help. Operators can [add links](configuration.md) to setup instructions, support and renewal. The operator handles renewals.

## Revoke or replace a binding

In **Prism → Accounts**, verify the issuer, subject and client UUID. Click **Revoke binding** and confirm. An open page retains its contents until refreshed. The next protected request returns HTTP 403. Revoke the old binding before linking that account to another client. To block MCP access, disable the gateway client separately.

ctx-ui checks the case-sensitive `iss` and `sub` on each protected request. A query parameter cannot select another client. The cabinet session grants no admin access. Verify isolation by signing in with two different linked accounts in separate browser profiles and refreshing both after revoking one.
