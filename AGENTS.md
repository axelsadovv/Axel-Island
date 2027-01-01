# AGENTS.md

C# / WPF / WinForms, .NET 10, win-x64. Декомпилированный проект.

## Команды

```powershell
dotnet build app -c Release
dotnet publish app -c Release -r win-x64 -o out
```

Автотестов нет. Изменения проверяются сборкой и запуском.

## Проверка интерфейса без установки

В тестовом режиме (`--page`) настройки не читаются и не сохраняются. После снимка программа продолжает работать, её нужно закрыть.

```powershell
out\AxelIsland.exe --page 0 --shot shot.png
out\AxelIsland.exe --page settings system --shot shot.png
out\AxelIsland-Setup-0.10.0-x64.exe --setupshot 1 setup.png
```

`--page`: номер страницы острова `0`–`6`, `collapsed`, `welcome <шаг>`, `settings [раздел]`.

## Где что

| Что | Файл |
|---|---|
| Запуск, ключи командной строки | `app/AxelIsland/App.cs` |
| Общие сервисы (статические) | `Hub.cs` |
| Окно острова и страницы | `IslandWindow.cs`, `*Page.cs`, `app/ui/` |
| Окно настроек | `SettingsPage.cs`, `SettingsWindow.cs` |
| Настройки (`%APPDATA%\AxelIsland\settings.json`) | `Settings.cs` |
| Лог (`%APPDATA%\AxelIsland\log.txt`) | `Log.cs` |
| Виджеты рабочего стола | `*Widget.cs`, `WidgetView.cs`, `WidgetManager.cs` |
| Переводы | `Loc.cs`, `app/assets/en.json`, `uk.json` |

## Правила

- Код читаемый и модульный, без лишних усложнений.
- Строки интерфейса пишутся по-русски и оборачиваются в `Loc.T(...)`; переводы добавляются в `en.json` и `uk.json`.
- Страница острова реализует `IIslandPage`, виджет наследуется от `WidgetView`.
- Стили и цвета берутся из `app/ui/styles.xaml` через ресурсы (`FgBrush`, `CardBrush`, `Chip`).
- Крупные файлы (`SettingsPage.cs`, `IslandWindow.cs`) читать по частям, сначала искать по ним.
- Артефакты декомпиляции (`goto`, `num`, `flag`) исправлять только там, где код и так меняется.
- Версии пакетов в `app/AxelIsland.csproj` соответствуют оригиналу; без причины не обновлять.
- Бинарные сборки, логи, скриншоты и личные данные в git не добавлять.
