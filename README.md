<h1 align="center">Полки · Polki</h1>

<p align="center">
  <strong>Папки, которые всегда открыты на рабочем столе Windows</strong><br>
  <sub>Windows 10 · C# · WPF · .NET Framework 4.8</sub>
</p>

<p align="center">
  <a href="https://github.com/KlarDak/Polki/releases/download/v1.0.0/Polki.exe"><strong>Скачать Polki.exe · v1.0.0</strong></a> · <a href="#start">Быстрый старт</a> ·
  <a href="#keys">Горячие клавиши</a> ·
  <a href="#setup">Интеграция с Windows</a> ·
  <a href="#build">Сборка</a> ·
  <a href="#english">English</a>
</p>

![Две полки на рабочем столе. В «Проектах» выделены две папки, рядом открыты «Входящие».](docs/desktop.png)

**Полки** превращают обычные папки в пространства на рабочем столе. Сложите текущие задачи в «Проекты», оставьте во «Входящих» файлы на разбор и нажмите **Win + D**. Обе панели останутся на виду вместе со значками Windows.

> [!IMPORTANT]
> Перетаскивание с рабочего стола в полку **перемещает сам файл**. Если нужна копия, используйте **Ctrl + C** и **Ctrl + V**. Чтобы оставить оригинал на месте, можно перенести его ярлык.

<a id="start"></a>
## Первые шаги

1. Сохраните `Polki.exe` в постоянную папку и запустите двойным щелчком. Если у вас только исходники, [соберите приложение](#build).
2. При первом запуске появятся «Проекты» и «Входящие». Перетащите панель за заголовок. Чтобы изменить размер, потяните за правый нижний угол.
3. Щёлкните правой кнопкой по пустому месту внутри полки и выберите **Папка** или **Файл…**. Двойной щелчок по заголовку откроет эту же папку в Проводнике.
4. Чтобы добавить полку, щёлкните правой кнопкой по значку «Полок» в системном трее и выберите **Создать пространство…**. Команду можно [добавить в меню рабочего стола](#setup).

### Как перемещать значки

Выделите несколько значков рамкой и потяните за любой из них. Группа сохранит форму и промежутки между значками при переносе между полками и рабочим столом. Расстояния измеряются в ячейках сетки, поэтому число пикселей может отличаться.

- **Внутри полки** подсветка показывает будущие позиции. Если группа шире панели, появится горизонтальная прокрутка.
- **На рабочем столе** приложение ищет свободное место для всей группы. Если панель перекрывает значки Windows, «Полки» стараются сдвинуть их в ближайшие свободные ячейки.
- **Чтобы собрать значки подряд**, откройте меню **⋯ → Выровнять значки**. Это сбросит ручную раскладку текущей полки.

> [!TIP]
> Если Windows сама переставляет значки, щёлкните правой кнопкой по рабочему столу и отключите **Вид → Упорядочить значки автоматически**. Для сохранения формы группы на рабочем столе также нужно достаточно свободного места.

### Свой цвет и значок

Нажмите на значок слева от названия полки или выберите **⋯ → Цвет и значок…**. Доступны 10 готовых цветов, произвольный HEX-код, 16 встроенных значков и загрузка PNG, JPG или ICO.

<p align="center">
  <img src="docs/space.png" width="46%" align="top" alt="Создание пространства с выбором цвета и значка">
  &nbsp;
  <img src="docs/appearance.png" width="46%" align="top" alt="Оформление полки Проекты с собственным цветом">
</p>

<a id="keys"></a>
## Горячие клавиши

Сначала щёлкните внутри нужной полки.

| Действие | Клавиши |
| --- | --- |
| Создать папку | **Ctrl + Shift + N** |
| Создать файл с расширением | **Ctrl + N** |
| Открыть полку в Проводнике | **Ctrl + E** |
| Выделить всё / снять выделение | **Ctrl + A** / **Esc** |
| Копировать / вырезать / вставить | **Ctrl + C** / **Ctrl + X** / **Ctrl + V** |
| Открыть / переименовать | **Enter** / **F2** |
| Переместить в корзину с подтверждением | **Delete** |
| Обновить содержимое | **F5** |

## Где хранятся данные

| Что | Расположение |
| --- | --- |
| Файлы и папки | Системная папка «Документы» → `Полки` → название пространства |
| Положение, размер, цвет и значок панелей | `%LOCALAPPDATA%\Polki\layout.txt` |
| Предыдущая раскладка | `%LOCALAPPDATA%\Polki\layout.txt.bak` |
| Позиции значков внутри полок | `%LOCALAPPDATA%\Polki\icons-*.txt` |

Закрытие полки не удаляет её файлы. Скрытые панели можно вернуть двойным щелчком по значку приложения в трее. Закрытое пространство можно открыть через **⋯ → Открыть пространство**. Для резервной копии сохраните и папки с файлами, и настройки.

<a id="setup"></a>
## Интеграция с Windows

Запуск отдельного EXE на новом компьютере не регистрирует автозагрузку и команды Проводника. Обе функции необязательны.

<details>
<summary><strong>Запускать «Полки» при входе в Windows</strong></summary>

Нажмите **Win + R**, введите `shell:startup` и нажмите **Enter**. Поместите в открывшуюся папку ярлык `Polki.exe`. Для отключения уберите этот ярлык. Если приложение уже запускается автоматически, второй ярлык не нужен.

</details>

<details>
<summary><strong>Добавить «Создать пространство…» в меню рабочего стола</strong></summary>

Откройте PowerShell в папке с готовым `Polki.exe`. Команды ниже добавляют пункт меню только для текущего пользователя. Если перенесёте программу, повторите их из новой папки.

```powershell
$exe = (Resolve-Path -LiteralPath '.\Polki.exe').Path
$key = 'HKCU:\Software\Classes\DesktopBackground\Shell\Polki.NewSpace'
New-Item -Path $key -Force | Out-Null
Set-Item -LiteralPath $key -Value 'Создать пространство…'
New-ItemProperty -LiteralPath $key -Name Icon -Value ('"' + $exe + '",0') -PropertyType String -Force | Out-Null
New-Item -Path "$key\command" -Force | Out-Null
Set-Item -LiteralPath "$key\command" -Value ('"' + $exe + '" --new-space')
```

Команда `Polki.exe --new-space` открывает диалог создания пространства. Если приложение уже работает, диалог появится в существующем экземпляре.

Чтобы убрать добавленный пункт меню, выполните в PowerShell

```powershell
Remove-Item -LiteralPath 'HKCU:\Software\Classes\DesktopBackground\Shell\Polki.NewSpace' -Recurse
```

</details>

<a id="build"></a>
## Сборка из исходников

Проверено на Windows 10 x64. Для сборки с помощью штатного компилятора нужен .NET Framework 4.8 с компонентами WPF. Распакуйте архив целиком, откройте PowerShell в корне проекта и выполните

```powershell
.\build.cmd
.\bin\Polki.exe
```

Скрипт использует локальный компилятор C# и не скачивает пакеты. Для работы в Visual Studio предусмотрен `Polki.csproj` с целевой платформой `net48`. Для этого способа понадобятся средства разработки классических приложений .NET и .NET Framework 4.8 Developer Pack.

| Файл | Назначение |
| --- | --- |
| `src/Polki.cs` | Код приложения, интерфейс WPF, перетаскивание и работа с Проводником |
| `src/Polki.ico` | Значок программы и трея |
| `src/app.manifest` | Манифест совместимости с Windows |
| `build.cmd` | Сборка в `bin/Polki.exe` |
| `docs/` | Иллюстрации для README на тестовых данных |

Полки встраиваются в слой значков Проводника. Работа на других версиях Windows зависит от устройства этого слоя. Совместимость с Windows 11 отдельно не проверялась.

<a id="english"></a>
## English

**Polki** turns regular folders into panels on the Windows desktop. Press **Win + D** to reveal them. Drag a group of icons between panels and the desktop while keeping its grid layout, or pick a custom color and icon for each panel.

Run `Polki.exe` and right-click its system tray icon to create a space. The interface is in Russian. Right-click a blank area inside a panel to create a file or folder. **Dragging from the desktop moves the actual files.** Use **Ctrl + C** and **Ctrl + V** to copy them instead.

Files live under `Documents\Полки`. Layout settings are stored in `%LOCALAPPDATA%\Polki`. To build from source on Windows with .NET Framework 4.8, run `build.cmd` and launch `bin\Polki.exe`. The desktop context menu and automatic startup are optional, per-user settings.

