# Сборка из исходников

[English](../en/build.md) · [Русский](../ru/build.md) · [Документация](README.md)

Нужны .NET 10 SDK и Bash. Проект использует `CtxUi.Extensions` 0.2.0 из NuGet и API расширений 3.2. Выполните команды из корня репозитория.

```bash
dotnet test tests/CtxPrism.Tests -c Release &&
  scripts/package.sh 0.1.0 &&
  (cd dist && sha256sum --check SHA256SUMS)
```

Результат сборки — `dist/ctx-prism.zip` и `dist/SHA256SUMS`. Для [установки](install.md) укажите ту же версию с префиксом `v`. Перед публикацией архива, контрольной суммы и установщика GitHub Actions проверяет чистую установку и обновление с systemd.
