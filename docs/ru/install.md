# Установка

[English](../en/install.md) · [Русский](../ru/install.md) · [Документация](README.md)

## Требования

Нужны Linux x86_64 или aarch64 с systemd, права root, `curl`, `tar`, `sha256sum`, `runuser`, `useradd`, `unzip`, `jq` и `flock`. Сначала подготовьте [OIDC и HTTPS](configuration.md).

## Установка и обновление

На новом сервере установщик скачает и установит последнюю стабильную версию [ctx-ui](https://github.com/Echways/ctx-ui/blob/main/docs/ru/install.md), затем поставит Prism. Укажите публичный HTTPS-адрес и адрес прослушивания по запросу. Для автоматизации задайте `CTX_UI_PUBLIC_URL` и `CTX_UI_LISTEN` в окружении установщика.

Если вы уже установили ctx-ui с systemd официальным способом, установщик Prism сохранит текущую версию хоста. Нужен ctx-ui от 0.2.0 с поддержкой API расширений 3.2. Более старый сервер сначала обновите отдельно.

```bash
curl -fsSL https://github.com/Echways/ctx-prism/releases/latest/download/install.sh | sudo bash
```

Установщик проверит контрольную сумму ZIP и манифест, настроит кабинет и перезапустит ctx-ui. Выполните `sudo ctx-ui extension list` и `sudo ctx-ui health`. Убедитесь, что у `ctx-prism` статус `ok`, затем [привяжите первую учётную запись](getting-started.md).

## Конкретная версия

Скачайте `install.sh` из нужного [релиза](https://github.com/Echways/ctx-prism/releases) и выполните `sudo bash install.sh vX.Y.Z`, подставив точный тег. Без тега новый установщик выбирает последний стабильный релиз.

## Из исходников

[Соберите ZIP](build.md), затем выполните команду из корня репозитория.

```bash
sudo bash scripts/install.sh v0.1.0 dist
```

## Обновление и откат

Сохраните предыдущий установщик, `ctx-prism.zip` и `SHA256SUMS`. Остановите службу командой `sudo systemctl stop ctx-ui`. Скопируйте целиком каталог `/var/lib/ctx-ui/extension-data/ctx-prism/` с базой `profiles.db` и защищённый файл `/etc/ctx-ui/ctx-ui.env`. Сохраните права и владельцев. Выполните `sudo systemctl start ctx-ui`.

Для обновления Prism повторите команду установки без тега. Для отката запустите прежний установщик с соответствующим тегом и передайте вторым аргументом каталог с сохранённым ZIP и файлом контрольных сумм. Если схема изменилась, восстановите соответствующую копию данных при остановленной службе. Снова проверьте состояние службы и вход.

## Удаление

Выполните `sudo ctx-ui extension remove ctx-prism` и `sudo systemctl restart ctx-ui`. Без `--purge` данные сохраняются. Если другой поставщик привязок не заменит Prism, [отключите кабинет](configuration.md) перед перезапуском.
