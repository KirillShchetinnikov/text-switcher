# Text Switcher

[English](#english) · [Скачать](https://github.com/KirillShchetinnikov/text-switcher/releases/latest/download/TextSwitcher.zip) · [Релизы](https://github.com/KirillShchetinnikov/text-switcher/releases)

Text Switcher — переключатель раскладок для Windows. Он исправляет текст, набранный в другой раскладке, и переключает язык ввода между раскладками, выбранными в настройках.

## Установка и обновление

Требуется Windows 10 или 11 и .NET Framework 4.8 или новее.

1. Скачайте [TextSwitcher.zip](https://github.com/KirillShchetinnikov/text-switcher/releases/latest/download/TextSwitcher.zip).
2. Распакуйте весь архив в папку, где у вас есть права на запись.
3. Запустите `Mahou.exe`. Открыть настройки можно через значок в трее или сочетанием <kbd>Win</kbd>+<kbd>Alt</kbd>+<kbd>M</kbd>.

Основная версия по умолчанию проверяет обновления при запуске. Для ручной проверки откройте **Обновления → Проверить наличие обновлений**. При установке вручную закройте программу и распакуйте новый архив в её папку. Настройки хранятся в `Mahou.ini` рядом с программой или в `%AppData%\Mahou`, если включено хранение конфигурации в AppData.

## Настройки

- **Раскладки** — выбор раскладок для переключения и назначение клавиш.
- **Вид → Оформление** — тёмная тема. В разделе «Вид» также настраиваются индикаторы раскладки.
- **Исключения** — добавление программ из запущенных процессов, по файлу `.exe` или по имени.
- **Сниппеты и автозамена** — подстановка фрагментов текста и автоматическое исправление слов по словарю. Для автозамены включите сниппеты и нажмите «Применить». Сохраните [AS_dict.txt](https://raw.githubusercontent.com/KirillShchetinnikov/text-switcher/main/AS_dict.txt) рядом с `Mahou.ini`, затем включите автозамену и примените настройки.

### Горячие клавиши по умолчанию

| Сочетание | Действие |
| --- | --- |
| <kbd>Win</kbd>+<kbd>Alt</kbd>+<kbd>M</kbd> | Показать или скрыть настройки |
| <kbd>Pause</kbd> | Исправить раскладку последнего слова |
| <kbd>Shift</kbd>+<kbd>Pause</kbd> | Исправить раскладку последней строки |
| <kbd>Scroll Lock</kbd> | Исправить раскладку выделенного текста |
| <kbd>Shift</kbd>+<kbd>F9</kbd> | Показать или скрыть языковую панель |
| <kbd>Win</kbd>+<kbd>Shift</kbd>+<kbd>F1</kbd> | Приостановить или возобновить обработку ввода |

Назначения можно изменить в разделе **Горячие клавиши**.

## Сборка для разработки

Запустите [Mahou/build-run.cmd](Mahou/build-run.cmd). Скрипт собирает и запускает `Mahou/bin/Dev_AnyCPU/Mahou.Dev.exe`. У Dev-сборки отдельный профиль в папке `Profile` рядом с exe и фиолетовый значок в трее. Её можно запускать одновременно с основной версией. Чтобы один и тот же ввод не обрабатывался дважды, приостановите одну из версий через её меню в трее.

## Проект

- [Сообщить о проблеме](https://github.com/KirillShchetinnikov/text-switcher/issues/new)
- [Дорожная карта](ROADMAP.md)
- [Лицензия GNU GPL](LICENSE.md)
- Основано на [Mahou (魔法) от BladeMight](https://gitea.com/BladeMight/Mahou).

---

## English

[Русский](#text-switcher) · [Download](https://github.com/KirillShchetinnikov/text-switcher/releases/latest/download/TextSwitcher.zip) · [Releases](https://github.com/KirillShchetinnikov/text-switcher/releases)

Text Switcher is a Windows keyboard layout switcher. It corrects text typed with the wrong layout and switches between the input layouts selected in Settings.

### Installation and updates

Requires Windows 10 or 11 and .NET Framework 4.8 or later.

1. Download [TextSwitcher.zip](https://github.com/KirillShchetinnikov/text-switcher/releases/latest/download/TextSwitcher.zip).
2. Extract the entire archive to a folder you can write to.
3. Run `Mahou.exe`. Open Settings from the tray icon or press <kbd>Win</kbd>+<kbd>Alt</kbd>+<kbd>M</kbd>.

The main build checks for updates at startup by default. To check manually, open **Updates → Check for updates**. To update manually, close the app and extract the new archive into its folder. Settings are stored in `Mahou.ini` beside the executable or in `%AppData%\Mahou` when AppData storage is enabled.

### Settings

- **Layouts** — choose the layouts to switch between and assign keys.
- **Appearance → Theme** — dark theme. The Appearance section also lets you configure layout indicators.
- **Excluded** — add applications from running processes, by selecting an `.exe` file, or by entering a name.
- **Snippets and auto switch** — expand text snippets and correct words using a dictionary. To use auto switch, enable Snippets and click Apply. Save [AS_dict.txt](https://raw.githubusercontent.com/KirillShchetinnikov/text-switcher/main/AS_dict.txt) beside `Mahou.ini`, then enable Auto switch and apply your settings.

#### Default shortcuts

| Shortcut | Action |
| --- | --- |
| <kbd>Win</kbd>+<kbd>Alt</kbd>+<kbd>M</kbd> | Show or hide Settings |
| <kbd>Pause</kbd> | Correct the layout of the last word |
| <kbd>Shift</kbd>+<kbd>Pause</kbd> | Correct the layout of the last line |
| <kbd>Scroll Lock</kbd> | Correct the layout of the selected text |
| <kbd>Shift</kbd>+<kbd>F9</kbd> | Show or hide the language panel |
| <kbd>Win</kbd>+<kbd>Shift</kbd>+<kbd>F1</kbd> | Pause or resume input processing |

You can change these shortcuts under **Hotkeys**.

### Developer build

Run [Mahou/build-run.cmd](Mahou/build-run.cmd). The script builds and launches `Mahou/bin/Dev_AnyCPU/Mahou.Dev.exe`. The developer build uses a separate `Profile` folder next to the executable and a purple tray icon. It can run alongside the main build. To avoid handling the same input twice, pause one of them from its tray menu.

### Project

- [Report an issue](https://github.com/KirillShchetinnikov/text-switcher/issues/new)
- [Roadmap in Russian](ROADMAP.md)
- [GNU GPL license](LICENSE.md)
- Based on [Mahou (魔法) by BladeMight](https://gitea.com/BladeMight/Mahou).
