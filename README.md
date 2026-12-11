# Text Switcher

[English](#english) · [Скачать](https://github.com/KirillShchetinnikov/text-switcher/releases/latest/download/TextSwitcher.zip) · [Релизы](https://github.com/KirillShchetinnikov/text-switcher/releases)

Text Switcher — переключатель раскладок для Windows. Он исправляет текст, набранный в другой раскладке, и переключает язык ввода между раскладками, выбранными в настройках.

## Установка и обновление

Требуется Windows 10 или 11 и .NET Framework 4.8 или новее.

1. Скачайте [TextSwitcher.zip](https://github.com/KirillShchetinnikov/text-switcher/releases/latest/download/TextSwitcher.zip).
2. Распакуйте весь архив в папку, где у вас есть права на запись.
3. Запустите `TextSwitcher.exe`. Открыть настройки можно через значок в трее или сочетанием <kbd>Win</kbd>+<kbd>Alt</kbd>+<kbd>M</kbd>.

Основная версия по умолчанию проверяет обновления при запуске. Для ручной проверки откройте **Обновления → Проверить наличие обновлений**.

Настройки хранятся в `TextSwitcher.ini` рядом с программой или в `%AppData%\TextSwitcher`, если включено хранение в AppData.

## Настройки

- **Раскладки** — выбор раскладок для переключения и назначение клавиш.
- **Вид → Оформление** — тёмная тема. В разделе «Вид» также настраиваются индикаторы раскладки.
- **Исключения** — добавление программ из запущенных процессов, по файлу `.exe` или по имени.
- **Сниппеты и автозамена** — подстановка фрагментов текста и автоматическое исправление слов по словарю. Включите сниппеты и нажмите «Применить». Затем включите автозамену, нажмите «Обновить словарь» и подтвердите скачивание. После загрузки нажмите «Применить». Для ручной установки сохраните [AS_dict.txt](https://raw.githubusercontent.com/KirillShchetinnikov/text-switcher/main/AS_dict.txt) рядом с `TextSwitcher.ini`.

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

### Синхронизация через Google Диск

1. В [Google Cloud](https://console.cloud.google.com/) включите Google Drive API, настройте экран согласия OAuth и скачайте JSON для клиента типа «Приложение для ПК». Для тестового проекта добавьте свой аккаунт в список тестовых пользователей. [Настройка OAuth](https://developers.google.com/identity/protocols/oauth2/native-app)
2. Откройте **Настройки → Синхронизация и копии → Google Диск → Подключить**, выберите JSON и войдите в Google через браузер. На каждом ПК используйте тот же OAuth-клиент и тот же аккаунт Google.
3. Нажмите **Синхронизировать сейчас**. На первом ПК создайте облачную копию. На втором выберите, какие настройки применить. Далее приложение проверяет обновления при запуске, после сохранения настроек и в фоне. При конфликте оно предложит выбрать версию.

Синхронизируются горячие клавиши и параметры конвертации. Токен защищён Windows DPAPI и хранится отдельно от INI. Dev использует отдельный облачный профиль.

### Синхронизация через Samba / SMB

1. Откройте общую папку в Проводнике и убедитесь, что у вас есть права чтения и записи. Если Windows запросит пароль, войдите через Проводник.
2. Откройте **Настройки → Синхронизация и копии → Samba / SMB**. Введите путь к общей папке, например `\\server\share`, или путь к подключённому сетевому диску, и нажмите **Подключить**.
3. Нажмите **Синхронизировать сейчас** на каждом ПК. На первом создайте общую версию, на втором выберите настройки для первого обмена. При параллельных правках приложение сохранит обе версии и предложит выбрать нужную.

Через папку передаются горячие клавиши и параметры конвертации. Стабильная и Dev-версии используют отдельные подпапки для обмена.

### Резервные копии на диске

Откройте **Настройки → Синхронизация и копии → Резервные копии**. Нажмите **Сохранить ZIP…**, чтобы записать архив в выбранную папку, или **Восстановить из ZIP…**, чтобы загрузить сохранённую копию. В архив входят настройки, сниппеты, словари и пользовательское меню. Токены, пароли и история ввода хранятся отдельно от архива.

Перед восстановлением Text Switcher проверяет целостность архива и сохраняет предыдущий профиль в `%LocalAppData%\TextSwitcher\Backups`. Восстановление заменяет файлы, которые есть в выбранном архиве.

В карточке **Автобэкап на диск** нажмите **Выбрать папку…**. Приложение сохранит первую копию и будет проверять изменения после сохранения настроек, при запуске и каждые пять минут. Новый ZIP с датой в имени создаётся при изменении содержимого профиля. Эти ZIP восстанавливаются кнопкой **Восстановить из ZIP…**.

## Сборка для разработки

Запустите [скрипт сборки](text-switcher/build-run.cmd). Он собирает и запускает `TextSwitcher.Dev.exe` из папки `text-switcher/bin/Dev_AnyCPU/`. У Dev-сборки отдельный профиль в папке `Profile` рядом с exe и фиолетовый значок в трее. Её можно запускать одновременно с основной версией. Чтобы один и тот же ввод не обрабатывался дважды, приостановите одну из версий через её меню в трее.

## Проект

- [Сообщить о проблеме](https://github.com/KirillShchetinnikov/text-switcher/issues/new)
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
3. Run `TextSwitcher.exe`. Open Settings from the tray icon or press <kbd>Win</kbd>+<kbd>Alt</kbd>+<kbd>M</kbd>.

The main build checks for updates at startup by default. To check manually, open **Updates → Check for updates**.

Settings are stored in `TextSwitcher.ini` beside the executable or in `%AppData%\TextSwitcher` when AppData storage is enabled.

### Settings

- **Layouts** — choose the layouts to switch between and assign keys.
- **Appearance → Theme** — dark theme. The Appearance section also lets you configure layout indicators.
- **Excluded** — add applications from running processes, by selecting an `.exe` file, or by entering a name.
- **Snippets and auto switch** — expand text snippets and correct words using a dictionary. Enable Snippets and click Apply. Then enable Auto switch, click Update auto-switch dictionary, and confirm the download. Click Apply after the download finishes. To install the dictionary manually, save [AS_dict.txt](https://raw.githubusercontent.com/KirillShchetinnikov/text-switcher/main/AS_dict.txt) beside `TextSwitcher.ini`.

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

#### Sync through Google Drive

1. In [Google Cloud](https://console.cloud.google.com/), enable the Drive API, configure the OAuth consent screen, and download the JSON file for a Desktop app client. For a test project, add your account as a test user. [OAuth setup](https://developers.google.com/identity/protocols/oauth2/native-app)
2. Open **Settings → Sync and backups → Google Drive → Connect**, select the JSON file, and sign in through your browser. Use the same OAuth client and Google account on each PC.
3. Select **Sync now**. Create a cloud copy on the first PC and choose which settings to use on the second. The app then checks for updates at startup, after saving settings, and in the background. If versions conflict, the app asks which one to use.

Sync covers hotkeys and text conversion settings. Windows DPAPI protects the token, which is stored separately from the INI file. Dev uses a separate cloud profile.

#### Sync through Samba / SMB

1. Open the shared folder in File Explorer and confirm that you have read and write access. Sign in through File Explorer if Windows asks for credentials.
2. Open **Settings → Sync and backups → Samba / SMB**, enter a shared folder such as `\\server\share` or a mapped network drive path, and select **Connect**.
3. Select **Sync now** on each PC. Create the shared copy on the first PC and choose which settings to use on the second. If versions conflict, the app keeps both and asks which one to use.

Sync covers hotkeys and text conversion settings. The stable and Dev builds use separate subfolders.

#### Backups on disk

Open **Settings → Sync and backups → Backups**. Select **Save ZIP…** to write the archive to a folder, or **Restore from ZIP…** to load an existing backup. The archive contains settings, snippets, dictionaries, and the custom menu. Tokens, passwords, and input history are stored outside the archive.

Before restoring, Text Switcher verifies the archive and saves the previous profile under `%LocalAppData%\TextSwitcher\Backups`. Restore replaces the files included in the selected archive.

Under **Automatic backups to disk**, select **Choose folder…**. The app creates the first backup and checks for changes when you save settings, at startup, and every five minutes. It writes a new dated ZIP when the profile contents change. Use **Restore from ZIP…** to restore these archives.

### Developer build

Run the [developer build script](text-switcher/build-run.cmd). It builds and launches `TextSwitcher.Dev.exe` from `text-switcher/bin/Dev_AnyCPU/`. The developer build uses a separate `Profile` folder next to the executable and a purple tray icon. It can run alongside the main build. To avoid handling the same input twice, pause one of them from its tray menu.

### Project

- [Report an issue](https://github.com/KirillShchetinnikov/text-switcher/issues/new)
- [GNU GPL license](LICENSE.md)
- Based on [Mahou (魔法) by BladeMight](https://gitea.com/BladeMight/Mahou).
