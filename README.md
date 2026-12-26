<p align="center"><img src="assets/logo.png" width="104" alt="TVPushr raccoon"></p>
<h1 align="center">TVPushr</h1>
<p align="center"><a href="https://github.com/valerahood/TVPushr/releases/latest"><strong>Download for Windows</strong></a> · <a href="#english">English</a> · <a href="#русский">Русский</a></p>

## English

TVPushr is a Windows file manager for Android TV and Google TV. Send movies, music and photos to your TV over Wi-Fi, download files to your PC and manage installed apps.

You need Windows 10 or 11 x64, .NET Framework 4.8 and a TV that supports network debugging via ADB. Tizen and webOS are not supported.

### Features

- Browse shared storage, open common folders from the sidebar and check free space.
- Create folders, rename, copy, move and delete files on the TV.
- Queue uploads, track speed and time remaining, cancel transfers and retry failed files. TVPushr checks SHA-256 before replacing a file. The TV needs `sha256sum`.
- Install standalone APKs, launch or stop third-party apps and uninstall them for the current user.
- Choose a light or dark theme. The interface starts in English. Switch languages before connecting.

### First connection

1. [Download the Windows ZIP](https://github.com/valerahood/TVPushr/releases/latest) and extract it to a writable folder.
2. Run `Setup-ADB.cmd` to download Platform-Tools from Google. If you already have ADB, select `adb.exe` under **ADB path** in TVPushr.
3. Connect the PC and TV to the same trusted network. On the TV, open **Settings → System → About** and press **Android TV build** seven times to enable developer options. Menu names vary by model.
4. Enable network debugging in **Developer options**. Some TVs use the USB debugging switch for network access.
5. If the TV requires a pairing code, open PowerShell in the `platform-tools` folder, run `.\adb.exe pair IP:PAIRING_PORT` using the address and pairing port shown on the TV, then enter the code.
6. Launch `TVPushr.exe`. Select **Find TV** or enter the TV's IP address. The default port is 5555. For wireless debugging, use the separate connection port shown on the TV in the format `IP:PORT`. Click **Connect** and approve the request on the TV.

### Working with files

Double-click a folder to open it or a file to download it. To upload several files, open the destination folder and drag them into the file list. TVPushr asks before replacing an existing file. The TV needs enough free space for a full temporary copy.

Open **Transfers** to check progress and errors. **Cancel** stops the current transfer and the remaining queue. Completed files stay in place. Retries start from the beginning of the file.

Right-click an item or select **More** for file actions and APK installation. Only install APKs you trust. Deletion is permanent. Uninstalling an app also removes its data for the current user.

Disable debugging on the TV when finished. Do not forward the ADB port on your router.

---

## Русский

TVPushr — файловый менеджер для Android TV и Google TV. С компьютера можно отправлять на телевизор фильмы, музыку и фотографии по Wi-Fi, скачивать файлы обратно и управлять установленными приложениями.

Для работы нужны Windows 10 или 11 x64, .NET Framework 4.8 и телевизор с поддержкой сетевой отладки через ADB. Tizen и webOS не поддерживаются.

### Возможности

- Просмотр общего хранилища, быстрый переход к стандартным папкам и проверка свободного места.
- Создание папок, переименование, копирование, перемещение и удаление файлов на телевизоре.
- Очередь загрузок, отображение скорости и оставшегося времени, отмена и повтор неудачных передач. Перед заменой файла TVPushr сверяет контрольные суммы SHA-256. На ТВ нужна команда `sha256sum`.
- Установка отдельных APK, запуск, остановка и удаление сторонних приложений для текущего пользователя.
- Светлая и тёмная темы. При первом запуске интерфейс на английском. Чтобы переключиться на русский, нажмите **RU** до подключения.

### Первое подключение

1. [Скачайте ZIP-архив для Windows](https://github.com/valerahood/TVPushr/releases/latest) и распакуйте его в папку с правом записи.
2. Запустите `Setup-ADB.cmd`, чтобы скачать Platform-Tools с сайта Google. Если ADB уже установлен, выберите `adb.exe` через кнопку **Путь к ADB** в TVPushr.
3. Подключите компьютер и телевизор к одной доверенной сети. На ТВ откройте **Настройки → Система → Об устройстве** и семь раз нажмите на пункт **Сборка Android TV**, чтобы включить режим разработчика. Названия пунктов зависят от модели.
4. В параметрах разработчика включите сетевую отладку. На некоторых телевизорах за доступ по сети отвечает переключатель отладки по USB.
5. Если телевизор требует код сопряжения, откройте PowerShell в папке `platform-tools`. Выполните `.\adb.exe pair IP:ПОРТ_СОПРЯЖЕНИЯ`, подставив адрес и порт с экрана ТВ, затем введите код.
6. Запустите `TVPushr.exe`. Нажмите **Найти ТВ** или введите IP-адрес телевизора. Порт по умолчанию — 5555. Для беспроводной отладки укажите отдельный порт подключения с экрана ТВ в формате `IP:ПОРТ`. Нажмите **Подключить** и подтвердите запрос на телевизоре.

### Работа с файлами

Дважды щёлкните по папке, чтобы открыть её, или по файлу, чтобы скачать его на компьютер. Для отправки нескольких файлов откройте нужную папку на ТВ и перетащите их в список. При совпадении имён TVPushr запросит подтверждение замены. На телевизоре должно хватать места для полной временной копии.

В разделе **Передачи** видны ход загрузки и ошибки. Кнопка **Отменить** останавливает текущую передачу и оставшуюся очередь. Уже сохранённые файлы остаются на месте. При повторе файл передаётся с начала.

Щёлкните по объекту правой кнопкой мыши или нажмите **Ещё**, чтобы открыть меню операций с файлами и установки APK. Устанавливайте APK только из доверенных источников. Удаление файлов необратимо. При удалении приложения стираются и его данные для текущего пользователя.

После работы отключите отладку на телевизоре. Не открывайте порт ADB на роутере.
