# TeleArchive

Browse Telegram Desktop exports offline on Windows and Android. Search messages, jump to a date, and open photos, videos, and other attachments from the export. TeleArchive indexes the archive on your device and works without a Telegram login.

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

- **Windows** uses C# and .NET Framework. Extract the source package and follow the notes in `windows/lib/DEPENDENCIES.md` before running `windows/INSTALL.cmd`.
- **Android** uses Kotlin, Jetpack Compose, and Media3. Open the `android/` directory in Android Studio and follow the included build notes. You can also run `gradlew.bat assembleDebug` from that directory on Windows.

Use a synthetic export when sharing screenshots, reports, or bug reproductions.
