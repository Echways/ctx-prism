<div align="center">

# ctx-prism

**Личный кабинет для клиентов [ctx-ui](https://github.com/Echways/ctx-ui).**
По одной ссылке клиент узнаёт, действует ли доступ, сколько запросов потрачено и когда обновится квота.

[English](README.md) · **Русский**

[![Releases](https://img.shields.io/github/v/release/Echways/ctx-prism)](https://github.com/Echways/ctx-prism/releases)
[![CI](https://github.com/Echways/ctx-prism/actions/workflows/release.yml/badge.svg?event=pull_request)](https://github.com/Echways/ctx-prism/actions/workflows/release.yml)
[![License](https://img.shields.io/badge/license-GPL--3.0-blue)](LICENSE)

</div>

[Регистрация, вход через провайдеров, коды на почту и восстановление доступа](docs/ru/access.md)

## Зачем Prism

- **Клиенту.** Войдите через свою учётную запись OpenID Connect. На одной странице видны расход квоты, время сброса, срок доступа и лимит устройств.
- **Оператору.** В разделе **Prism** свяжите учётную запись с клиентом шлюза. Доступ к кабинету можно отозвать отдельно от ключа MCP.
- **Одна ссылка для всех.** ctx-ui проверяет пользователя при каждом запросе. В ссылке нет токена или идентификатора клиента.

## Установка

Установите последнюю стабильную версию Prism в Linux с systemd. Команда одна и для нового сервера, и для сервера с установленным ctx-ui.

```bash
curl -fsSL https://github.com/Echways/ctx-prism/releases/latest/download/install.sh | sudo bash
```

На новом сервере установщик сначала поставит последнюю стабильную версию ctx-ui. Если совместимый ctx-ui уже есть, его версия останется прежней. Для обновления Prism повторите команду.

Кабинет включается по умолчанию. [Зарегистрируйте приложение OIDC](docs/ru/configuration.md) с адресом возврата `https://mcp.example.com/cabinet/callback` на своём домене. Установщик запросит недостающие данные и скроет секрет при вводе. См. [требования и резервное копирование](docs/ru/install.md).

## Быстрый старт

1. Откройте раздел **Prism** в панели администратора ctx-ui. Выберите клиента шлюза.
2. Введите точное значение `iss` провайдера и `sub` пользователя для этого приложения. Нажмите **Bind account**.
3. Отправьте клиенту ссылку `https://mcp.example.com/cabinet/extensions/ctx-prism/` на своём домене. После входа клиент увидит своё имя и лимиты.

## [Документация](docs/ru/README.md)

| | |
| --- | --- |
| [Быстрый старт](docs/ru/getting-started.md) | Привязать первую учётную запись и проверить вход |
| [Установка](docs/ru/install.md) | Установить, обновить, сохранить данные и удалить Prism |
| [Настройка](docs/ru/configuration.md) | Настроить HTTPS, OpenID Connect и systemd |
| [Личный кабинет](docs/ru/cabinet.md) | Посмотреть расход, выйти и отозвать привязку |
| [Устранение неполадок](docs/ru/troubleshooting.md) | Найти причину ошибки установки или входа |
| [Сборка из исходников](docs/ru/build.md) | Запустить тесты, собрать и проверить ZIP |

## Лицензия

[GPL-3.0](LICENSE)
