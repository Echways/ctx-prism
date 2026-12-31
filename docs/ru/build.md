# Сборка из исходников

[English](../en/build.md) · [Русский](../ru/build.md) · [Документация](README.md)

Требуются .NET 10 SDK и Bash. Проект использует Enfilade 0.4.1 и пакет `CtxUi.Extensions` 0.2.2 из NuGet. Выполняйте команды из корня репозитория.

```bash
dotnet test tests/CtxPrism.Tests -c Release &&
  scripts/package.sh &&
  (cd dist && sha256sum --check SHA256SUMS)
```

Результат сборки — `dist/ctx-prism.zip` и `dist/SHA256SUMS`. Для [установки](install.md) укажите ту же версию с префиксом `v`. Перед публикацией архива, контрольной суммы и установщика GitHub Actions проверяет чистую установку и обновление с systemd.
