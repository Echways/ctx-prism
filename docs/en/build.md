# Build from source

[English](../en/build.md) · [Русский](../ru/build.md) · [Documentation](README.md)

Use the .NET 10 SDK and Bash. The project pins `CtxUi.Extensions` 0.2.0 from NuGet and targets extension API 3.2. Run these commands from the repository root.

```bash
dotnet test tests/CtxPrism.Tests -c Release &&
  scripts/package.sh 0.1.0 &&
  (cd dist && sha256sum --check SHA256SUMS)
```

The output is `dist/ctx-prism.zip` and `dist/SHA256SUMS`. Use the same version with a leading `v` for [installation](install.md). The release workflow checks a clean install and update under systemd before publishing the archive, checksum and installer.
