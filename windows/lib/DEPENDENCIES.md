# Offline audio dependencies

These unmodified managed assemblies are bundled so that the application never
downloads a codec when opening a chat.

| Assembly | Version | Package source | License |
| --- | --- | --- | --- |
| Concentus.dll | 1.1.7 | https://www.nuget.org/packages/Concentus/1.1.7 | BSD-style; see Concentus-LICENSE.txt |
| Concentus.Oggfile.dll | 1.0.4 | https://www.nuget.org/packages/Concentus.Oggfile/1.0.4 | see Concentus-Oggfile-LICENSE.txt |
| NAudio.dll | 1.10.0 | https://www.nuget.org/packages/NAudio/1.10.0 | Ms-PL; see NAudio-LICENSE.txt |

OGG/Opus is decoded by Concentus in managed code. AAC/MP3/MP4 audio is decoded
with NAudio's Media Foundation reader. All playback and seeking uses a PCM
transport with WinMM output and app-local software volume. No external player
is launched. Original export files are never modified.

## FFmpeg 7.1.1 (отдельный процесс для локальных видеокопий)

- Windows x64 build: GyanD/codexffmpeg, 7.1.1 essentials.
- Download: https://github.com/GyanD/codexffmpeg/releases/download/7.1.1/ffmpeg-7.1.1-essentials_build.zip
- Source: https://github.com/FFmpeg/FFmpeg/commit/db69d06eee
- Build project and dependency build scripts: https://github.com/GyanD/codexffmpeg
- License: GPL v3. The unmodified binary, complete license, original build configuration and upstream source link are in `media-tools/`.
- It runs without a shell or console, only against local media, at below-normal priority with one decoder/encoder/filter thread per job. No download takes place on the user's machine. Files are never sent anywhere.
