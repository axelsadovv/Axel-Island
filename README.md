# Axel Island 0.10.0 Beta

Динамический остров для Windows x64. Управление музыкой, погода, уведомления, быстрые команды, буфер обмена, виджеты и инструменты рабочего стола. Возможности Axel Island доступны бесплатно. Для отдельных онлайн-сервисов действуют их собственные требования к подключению и аккаунтам.

## Структура проекта

| Путь | Содержимое |
|---|---|
| `app/` | Проект .NET, исходники C#, интерфейс WPF и ресурсы |
| `docs/` | Примечания к выпуску, проверки, сетевые интеграции и лицензии зависимостей |
| `out/` | Локальные результаты публикации для Windows x64 |
| `AGENTS.md` | Команды и правила разработки |

## Сборка из корня

Требуются Windows x64 и [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0). Первый запуск сборки восстанавливает зависимости из NuGet.

```powershell
dotnet build app -c Release
dotnet publish app -c Release -r win-x64 -o out
Copy-Item out\AxelIsland.exe out\AxelIsland-Setup-0.10.0-x64.exe -Force
New-Item -ItemType Directory -Force out\ThirdPartyNotices | Out-Null
Copy-Item app\assets\notices\* out\ThirdPartyNotices -Force
Copy-Item app\assets\fonts\michroma-ofl.txt out\ThirdPartyNotices
```

## Запуск и установка

- `out\AxelIsland.exe` запускает остров.
- `out\AxelIsland-Setup-0.10.0-x64.exe` открывает мастер. Путь по умолчанию — `%LOCALAPPDATA%\Programs\AxelIsland`. Папку можно изменить на экране параметров установки.
- Профиль, кэш и журналы хранятся в `%APPDATA%\AxelIsland`. Удаление доступно из списка установленных приложений Windows. Удаление профиля подтверждается отдельно.

Для просмотра интерфейса без установки используй [тестовые команды](AGENTS.md#проверка-интерфейса-без-установки).

## Документация

- [Журнал изменений](CHANGELOG.md)
- [Примечания к бете](docs/RELEASE-NOTES.md) и [статус проверки](docs/verification.md)
- [Сетевые интеграции](docs/NETWORK.md) и [исходные точки входа](docs/FEATURES.md)
- [Разбор потребления памяти](docs/memory-analysis.md)
- [Лицензии и уведомления сторонних компонентов](docs/THIRD-PARTY.md)
