# TeleArchive

Browse Telegram Desktop exports offline on Windows and Android. Search messages, jump to a date, and open photos, videos, and other attachments from the export. TeleArchive indexes the archive on your device and works without a Telegram login.

## Source code

| Platform | Code | What it does |
| --- | --- | --- |
| Windows | [`windows/`](windows/) | C# and WPF desktop app with a streaming importer and local SQLite indexing |
| Android | [`android/`](android/) | Kotlin and Jetpack Compose app with SQLite full-text search and Media3 playback |

## Android search preview

The screenshot shows three matches for `demo` in a fictional conversation.

<img src="docs/android-search-demo.png" width="360" alt="TeleArchive Android showing the search results for demo in a synthetic Telegram conversation">

## Downloads

| Platform | Version | Download |
| --- | --- | --- |
| Windows 10/11 (x64) | Desktop 1.9.5 | [Windows ZIP](https://github.com/Muhammadjon-backend/TeleArchive/releases/download/v1.9/TeleArchive-Desktop-1.9.5-Windows-x64.zip) |
| Android 8 or later | Offline 1.9.4 (build 9) | [Android APK, debug-signed](https://github.com/Muhammadjon-backend/TeleArchive/releases/download/v1.9/TeleArchive-Offline-1.9.4-android.9.apk) |
| Source | Windows + Android | [Source package](https://github.com/Muhammadjon-backend/TeleArchive/releases/download/v1.9/TeleArchive-source.zip) |

[Release notes and checksums](https://github.com/Muhammadjon-backend/TeleArchive/releases/tag/v1.9)

## Open an archive

1. In Telegram Desktop, export a conversation or your account data in **JSON** format. Choose the attachment types to include.
2. Extract the export if it is compressed. Keep `result.json` next to the exported media folders.
3. On Windows, extract the application ZIP and run the included EXE. Choose **Add archive**, then select `result.json`. On Android, install the APK and select the folder that contains `result.json`.

## Build from source

- **Windows.** On Windows 10 or 11, download the FFmpeg essentials build linked in [the dependency notes](windows/lib/DEPENDENCIES.md). Copy its `bin\ffmpeg.exe` to `windows\media-tools\ffmpeg.exe`, then run `windows\INSTALL.cmd` to build with the .NET Framework compiler. See the [Windows notes](windows/README.md) for more details.
- **Android.** Open [`android/`](android/) in Android Studio and install the SDK specified in [the Android build notes](android/README.md#сборка). Run `./gradlew assembleDebug` from that directory, or `gradlew.bat assembleDebug` on Windows. The APK is written to `app/build/outputs/apk/debug/`.

Use a synthetic export when sharing screenshots, reports, or bug reproductions.
