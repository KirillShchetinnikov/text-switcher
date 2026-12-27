# Text Switcher

[English](#english) · [Скачать](https://github.com/KirillShchetinnikov/text-switcher/releases/latest/download/TextSwitcher.zip) · [Релизы](https://github.com/KirillShchetinnikov/text-switcher/releases)

Text Switcher — переключатель раскладок для Windows. Он исправляет текст, набранный в другой раскладке, и переключает язык ввода между раскладками, выбранными в настройках.

## Установка и обновление

Требуется Windows 10 или 11 и .NET Framework 4.8 или новее.

1. Скачайте [TextSwitcher.zip](https://github.com/KirillShchetinnikov/text-switcher/releases/latest/download/TextSwitcher.zip).
2. Распакуйте весь архив в папку, где у вас есть права на запись.
3. Запустите `TextSwitcher.exe`. Открыть настройки можно через значок в трее или сочетанием <kbd>Win</kbd>+<kbd>Alt</kbd>+<kbd>M</kbd>.

Основная версия по умолчанию проверяет обновления при запуске. Откройте **О программе**, чтобы автоматически проверить наличие обновлений. Если доступна новая версия, прочитайте список изменений и нажмите **Обновить до…**. Если установлена последняя версия, доступна кнопка **Проверить ещё раз**. В настройках отображаются ход загрузки и проверка архива. После закрытия программы отдельное окно показывает установку и запуск новой версии.

Настройки хранятся в `TextSwitcher.ini` рядом с программой или в `%AppData%\TextSwitcher`, если включено хранение в AppData.

## Настройки

Нажмите **Ctrl + F** для поиска по названиям и подсказкам. Выберите результат, чтобы перейти к параметру. Для возврата к исходному значению щёлкните правой кнопкой мыши по поддерживаемому переключателю или числовому полю и выберите **Вернуть значение по умолчанию**. Сохраните изменения кнопкой **Применить**.

- **Раскладки и клавиши → Раскладки** — выбор пары раскладок и назначение клавиш.
- **Общие настройки → Запуск и интерфейс → Интерфейс** — язык и тёмная тема.
- **Общие настройки → Экранные индикаторы** — оформление и предпросмотр индикаторов и языковой панели.
- **Настройки для программ → Исключения** — поиск программ и фильтр по отключённой функции. Можно выбрать запущенную программу, файл EXE или ввести имя вручную.
- **Обработка текста → Ручное исправление → Смена регистра и повторное выделение** — выберите действия флажками, а порядок смены регистра настройте стрелками.
- **Обработка текста → Ручное исправление → Вставка и совместимость** — при исправлении раскладки, смене регистра и транслитерации Text Switcher запрашивает выделение у редактора. В Блокноте и стандартных полях Windows программа может заменить текст напрямую, в других редакторах — прочитать выделение через Windows UI Automation и ввести результат с клавиатуры.
  - Если в буфере есть файлы, изображение, форматирование или дополнительные служебные данные, программа оставляет их на месте даже при включённой вставке через буфер или сохранении только текста.
  - Вставка через буфер и резервное копирование выделения из редакторов без прямого доступа возможны при пустом буфере или обычном тексте. Если редактор не даёт прочитать выделение напрямую, а буфер занят или содержит другие форматы, программа пропускает замену.
  - В редакторе кода и в поле сообщения коммита VS Code Text Switcher запрашивает текст через Ctrl+C, если Windows возвращает пустое выделение. Программа проверяет, что VS Code скопировал именно выделение, и восстанавливает прежнее содержимое буфера. В обоих редакторах поддерживаются также HTML и служебные форматы Chromium, которые VS Code добавляет при копировании.
- **Обработка текста → Автоисправление** — в разделе **Основной словарь** нажмите **Скачать словарь** или **Обновить словарь**. Загрузка начинается сразу, даже если автоисправление выключено. Обновление заменяет основной словарь вместе с его ручными правками. Личный словарь сохраняется. Чтобы включить автоисправление, включите переключатель и нажмите **Применить**. Поиск по словарю доступен без включения автоисправления. Кнопка **Открыть редактор** открывает небольшой словарь в настройках, большой — в Блокноте. После правок в Блокноте перезапустите Text Switcher. Для ручной установки сохраните [AS_dict.txt](https://raw.githubusercontent.com/KirillShchetinnikov/text-switcher/main/AS_dict.txt) рядом с `TextSwitcher.ini`.
- **Обработка текста → Автоисправление → Параметры автоисправления → Автоисправление при нажатии Enter** — включите этот параметр, чтобы проверять последнее слово по словарю перед переносом строки или отправкой сообщения. Пробел перед Enter не добавляется. По умолчанию проверка работает только по пробелу.
- **Обработка текста → Автоисправление → Параметры автоисправления → Способ вставки** — выберите, как заменять слово по словарю после пробела или Enter. В новом профиле включён автоматический режим. В существующем профиле сохраняется прежний выбор между буфером обмена и имитацией клавиатуры. Настройка ручного исправления выделенного текста остаётся отдельной.
  - **Автоматический** — до 32 символов включительно используется Unicode, для более длинного исправления — буфер обмена. Пробел после слова при подсчёте не учитывается.
  - **Буфер обмена** — программа выделяет исходный текст и вставляет исправление через Ctrl+V. Прежнее содержимое восстанавливается после запроса текста редактором или по таймеру. Если за это время вы скопировали что-то ещё, новая копия сохраняется. Если до отправки Ctrl+V не удалось сохранить содержимое буфера или подготовить вставку, программа вводит исправление через Unicode. После отправки Ctrl+V повторной попытки нет, чтобы не продублировать слово.
  - **Имитация клавиатуры** — программа повторяет нажатия клавиш в новой раскладке.
  - **Unicode** — программа вводит готовые символы исправления без буфера обмена. Если редактор не принимает такой ввод, выберите другой способ.
- **Обработка текста → Автоисправление → Способ вставки для программ** — добавьте программу из списка запущенных процессов, выберите файл или введите имя вручную. Выберите способ в строке и нажмите **Применить**. Правило действует для всех процессов с этим именем независимо от папки и регистра. Чтобы вернуть общий способ, удалите строку и примените изменения. Если автоисправление для программы отключено в исключениях, правило его не включит.
- **Обработка текста → Автоисправление → Личный словарь** — нажмите **Добавить** и введите по одному слову в строке на том языке, на котором его нужно сохранить. Автоисправление пропускает эти слова в любом регистре. Чтобы изменить или удалить слово, выберите его в списке. Нажмите **Применить**. Обновление основного словаря не затрагивает личный.

### Горячие клавиши по умолчанию

| Сочетание | Действие |
| --- | --- |
| <kbd>Win</kbd>+<kbd>Alt</kbd>+<kbd>M</kbd> | Показать или скрыть настройки |
| <kbd>Pause</kbd> | Исправить раскладку последнего слова |
| <kbd>Shift</kbd>+<kbd>Pause</kbd> | Исправить раскладку последней строки |
| <kbd>Scroll Lock</kbd> | Исправить раскладку выделенного текста |
| <kbd>Shift</kbd>+<kbd>F9</kbd> | Показать или скрыть языковую панель |
| <kbd>Win</kbd>+<kbd>Shift</kbd>+<kbd>F1</kbd> | Приостановить или возобновить обработку ввода |

Откройте **Раскладки и клавиши → Горячие клавиши**. Найдите действие по названию или сочетанию, нажмите **Изменить сочетание** и введите новое.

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

В карточке **Автоматические копии на диске** нажмите **Выбрать папку…**. Приложение сохранит первую копию и будет проверять изменения после сохранения настроек, при запуске и каждые пять минут. Новый ZIP с датой в имени создаётся при изменении содержимого профиля. В группе **Доступные копии** выберите архив по дате и размеру и нажмите **Восстановить выбранную копию…**. Для других архивов используйте **Восстановить из ZIP…**.

## Сборка для разработки

Для сборки нужен .NET Framework 4.8 Developer Pack. Если он не установлен, распакуйте [пакет эталонных сборок .NET Framework 4.8](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies.net48/1.0.3) в `text-switcher/obj/net48/`. После очистки `obj` распакуйте пакет заново.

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

The main build checks for updates at startup by default. Opening **About** checks for updates automatically. If an update is available, review the release notes and click **Update to…**. Otherwise, click **Check again** to repeat the check. Settings shows the download and archive verification progress. Once the app closes, a separate window shows installation and startup progress.

Settings are stored in `TextSwitcher.ini` beside the executable or in `%AppData%\TextSwitcher` when AppData storage is enabled.

### Settings

Press **Ctrl + F** to search labels and descriptions. Choose a result to open the corresponding setting. Right-click a supported switch or number field and choose **Restore default** to reset it. Click **Apply** to save changes.

- **Layouts and keys → Layouts** — choose two layouts and assign keys.
- **Layouts and keys → Hotkeys** — find an action by name or shortcut, click **Change shortcut** and press the new keys.
- **General settings → Startup and interface → Startup → Start with Windows** — choose a shortcut in the current user's Startup folder (default), a Registry entry under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, or a scheduled task to run as administrator. Existing shortcuts and tasks are detected automatically. Saving keeps only the selected method for this executable. If the Startup folder is unavailable, choose Registry.
- **General settings → Startup and interface → Interface** — language and dark theme.
- **General settings → On-screen indicators** — customize and preview layout indicators and the language panel.
- **App settings → Exclusions** — search apps or filter by disabled feature. Choose a running app, select an EXE file or enter a name.
- **Text tools → Manual correction → Change case and reselect** — select actions and use the arrows to reorder case changes.
- **Text tools → Auto-correction** — under **Main dictionary**, click **Download dictionary** or **Update dictionary**. The download starts immediately even when auto-correction is off. Updating replaces the main dictionary including manual edits. Your personal dictionary is preserved. To enable auto-correction, turn it on and click **Apply**. Search works even with auto-correction off. **Open editor** opens small dictionaries in Settings and large ones in Notepad. Restart Text Switcher after editing in Notepad. To install the dictionary manually, save [AS_dict.txt](https://raw.githubusercontent.com/KirillShchetinnikov/text-switcher/main/AS_dict.txt) beside `TextSwitcher.ini`.
- **Text tools → Auto-correction → Auto-correction options → Auto-correct on Enter** — enable this option to check the last word against the dictionary before starting a new line or sending a message. No space is added before Enter. By default, only Space triggers the check.
- **Text tools → Auto-correction → Personal dictionary** — click **Add** and enter one word per line in the language you want to keep. Auto-correction skips these words regardless of capitalization. Select a word to edit or remove it. Click **Apply**. Updating the main dictionary leaves your personal dictionary intact.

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

Under **Automatic backups to disk**, select **Choose folder…**. The app creates the first backup and checks for changes when you save settings, at startup, and every five minutes. It writes a new dated ZIP when the profile contents change. Under **Available backups**, choose an archive by date and size and click **Restore selected backup…**. Use **Restore from ZIP…** for other files.

### Developer build

Building requires the .NET Framework 4.8 Developer Pack. If it is unavailable, extract the [.NET Framework 4.8 reference assemblies package](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies.net48/1.0.3) into `text-switcher/obj/net48/`. Extract it again after cleaning `obj`.

Run the [developer build script](text-switcher/build-run.cmd). It builds and launches `TextSwitcher.Dev.exe` from `text-switcher/bin/Dev_AnyCPU/`. The developer build uses a separate `Profile` folder next to the executable and a purple tray icon. It can run alongside the main build. To avoid handling the same input twice, pause one of them from its tray menu.

### Project

- [Report an issue](https://github.com/KirillShchetinnikov/text-switcher/issues/new)
- [GNU GPL license](LICENSE.md)
- Based on [Mahou (魔法) by BladeMight](https://gitea.com/BladeMight/Mahou).
