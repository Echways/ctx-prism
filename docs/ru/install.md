# Установка

[English](../en/install.md) · [Русский](../ru/install.md) · [Документация](README.md)

## Требования

Нужны Linux x86_64 или aarch64 с systemd, права root, `curl`, `tar`, `sha256sum`, `runuser`, `useradd`, `unzip`, `jq` и `flock`. Сначала подготовьте [OIDC и HTTPS](configuration.md).

Установщик использует [официальную установку ctx-ui с systemd](https://github.com/Echways/ctx-ui/blob/v0.2.0/docs/ru/install.md). Требуется версия **0.2.0**. Если найдена несовместимая установка, сценарий остановится. На новом сервере укажите публичный HTTPS-адрес и адрес прослушивания для ctx-ui. Для автоматизации задайте `CTX_UI_PUBLIC_URL` и `CTX_UI_LISTEN` в окружении установщика.

## Из исходников

[Соберите ZIP](build.md), затем выполните команду из корня репозитория.

```bash
sudo bash scripts/install.sh v0.1.0 dist
```

## Из релиза

Выберите опубликованный тег в [Releases](https://github.com/Echways/ctx-prism/releases) и замените тег в примере. Если тегов пока нет, воспользуйтесь установкой из исходников выше.

```bash
(
  set -e
  tag=v0.1.0
  work=$(mktemp -d)
  trap 'rm -rf -- "$work"' EXIT
  curl -fsSL "https://github.com/Echways/ctx-prism/releases/download/$tag/install.sh" -o "$work/install.sh"
  sudo bash "$work/install.sh" "$tag"
)
```

Установщик проверит контрольную сумму ZIP и манифест, настроит кабинет и перезапустит ctx-ui. Выполните `sudo ctx-ui extension list` и `sudo ctx-ui health`. Убедитесь, что у `ctx-prism` статус `ok`, затем [привяжите первую учётную запись](getting-started.md).

## Обновление и откат

Сохраните предыдущий установщик, `ctx-prism.zip` и `SHA256SUMS`. Остановите службу командой `sudo systemctl stop ctx-ui`. Скопируйте целиком каталог `/var/lib/ctx-ui/extension-data/ctx-prism/` с базой `profiles.db` и защищённый файл `/etc/ctx-ui/ctx-ui.env`. Сохраните права и владельцев. Выполните `sudo systemctl start ctx-ui`.

Повторите установку с новым тегом. Для отката запустите прежний установщик с соответствующим тегом и передайте вторым аргументом каталог с сохранённым ZIP и файлом контрольных сумм. Если схема изменилась, восстановите соответствующую копию данных при остановленной службе. Снова проверьте состояние службы и вход.

## Удаление

Выполните `sudo ctx-ui extension remove ctx-prism` и `sudo systemctl restart ctx-ui`. Без `--purge` данные сохраняются. Если другой поставщик привязок не заменит Prism, [отключите кабинет](configuration.md) перед перезапуском.
