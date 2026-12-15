import json
import os

test_export = {
  "name": "Павел Дуров",
  "type": "personal_chat",
  "id": 1234567,
  "messages": [
    {
      "id": 1,
      "type": "message",
      "date": "2024-03-01T10:00:00",
      "date_unixtime": "1709287200",
      "from": "Павел Дуров",
      "from_id": "user1234567",
      "text": "Привет! Добро пожаловать в TeleArchive Android."
    },
    {
      "id": 2,
      "type": "message",
      "date": "2024-03-01T10:05:00",
      "date_unixtime": "1709287500",
      "from": "Владелец",
      "from_id": "user9999999",
      "reply_to_message_id": 1,
      "text": "Отлично! Нативный интерфейс на Jetpack Compose работает молниеносно."
    },
    {
      "id": 3,
      "type": "service",
      "date": "2024-03-01T12:00:00",
      "date_unixtime": "1709294400",
      "actor": "Павел Дуров",
      "action": "phone_call",
      "text": "Входящий звонок (2 мин 35 сек)"
    },
    {
      "id": 4,
      "type": "message",
      "date": "2024-03-02T14:30:00",
      "date_unixtime": "1709389800",
      "from": "Павел Дуров",
      "from_id": "user1234567",
      "forwarded_from": "Telegram News",
      "text": "Здесь поддерживаются пересланные сообщения, полнотекстовый поиск FTS5 и календарь переписки."
    },
    {
      "id": 5,
      "type": "message",
      "date": "2024-03-02T15:00:00",
      "date_unixtime": "1709391600",
      "from": "Владелец",
      "from_id": "user9999999",
      "text": "Тестируем реакции под бабблами 👍🔥",
      "reactions": [
        { "emoji": "👍", "count": 3 },
        { "emoji": "🔥", "count": 2 }
      ]
    },
    {
      "id": 6,
      "type": "message",
      "date": "2024-03-03T18:20:00",
      "date_unixtime": "1709489600",
      "from": "Павел Дуров",
      "from_id": "user1234567",
      "text": "А также кликабельные ссылки: https://telegram.org и https://github.com/telearchive",
      "text_entities": [
        { "type": "plain", "text": "А также кликабельные ссылки: " },
        { "type": "link", "text": "https://telegram.org" },
        { "type": "plain", "text": " и " },
        { "type": "link", "text": "https://github.com/telearchive" }
      ]
    },
    {
      "id": 7,
      "type": "message",
      "date": "2024-03-04T11:00:00",
      "date_unixtime": "1709549600",
      "from": "Павел Дуров",
      "from_id": "user1234567",
      "file": "voice_messages/audio_01.ogg",
      "media_type": "voice_message",
      "mime_type": "audio/ogg",
      "duration_seconds": 14,
      "text": "Голосовое сообщение с интерактивной 64-полосной RMS-волной"
    },
    {
      "id": 8,
      "type": "message",
      "date": "2024-03-04T11:05:00",
      "date_unixtime": "1709550000",
      "from": "Владелец",
      "from_id": "user9999999",
      "file": "round_video_messages/video_01.mp4",
      "thumbnail": "round_video_messages/video_thumb.png",
      "media_type": "video_message",
      "mime_type": "video/mp4",
      "duration_seconds": 3,
      "width": 360,
      "height": 360,
      "text": ""
    },
    {
      "id": 9,
      "type": "message",
      "date": "2024-03-04T11:10:00",
      "date_unixtime": "1709550300",
      "from": "Павел Дуров",
      "from_id": "user1234567",
      "file": "video_files/video_02.mp4",
      "thumbnail": "video_files/video_02_thumb.png",
      "media_type": "video_file",
      "mime_type": "video/mp4",
      "duration_seconds": 3,
      "width": 1080,
      "height": 2400,
      "text": "Полноэкранное видео со скроллом и плеером Media3"
    },
    {
      "id": 10,
      "type": "message",
      "date": "2024-03-04T12:00:00",
      "date_unixtime": "1709553600",
      "from": "Павел Дуров",
      "from_id": "user1234567",
      "photo": "photos/photo_1.png",
      "width": 1080,
      "height": 2400,
      "text": "Одиночная фотография с зумом и сохранением"
    },
    {
      "id": 11,
      "type": "message",
      "date": "2024-03-04T12:30:00",
      "date_unixtime": "1709555400",
      "from": "Павел Дуров",
      "from_id": "user1234567",
      "photo": "photos/photo_1.png",
      "grouped_id": "album_1001",
      "text": "Альбом из двух фотографий"
    },
    {
      "id": 12,
      "type": "message",
      "date": "2024-03-04T12:30:00",
      "date_unixtime": "1709555400",
      "from": "Павел Дуров",
      "from_id": "user1234567",
      "photo": "photos/photo_2.png",
      "grouped_id": "album_1001",
      "text": ""
    },
    {
      "id": 13,
      "type": "message",
      "date": "2024-03-04T14:00:00",
      "date_unixtime": "1709560800",
      "from": "Владелец",
      "from_id": "user9999999",
      "file": "voice_messages/audio_02.ogg",
      "file_name": "Procyon Notification.ogg",
      "media_type": "audio_file",
      "mime_type": "audio/ogg",
      "duration_seconds": 2,
      "text": "Музыкальный трек в очереди воспроизведения"
    },
    {
      "id": 14,
      "type": "message",
      "date": "2024-03-04T15:00:00",
      "date_unixtime": "1709564400",
      "from": "Павел Дуров",
      "from_id": "user1234567",
      "file": "files/document.pdf",
      "file_name": "TeleArchive_Spec.pdf",
      "mime_type": "application/pdf",
      "file_size": 1024,
      "text": "Документация проекта TeleArchive"
    },
    {
      "id": 15,
      "type": "service",
      "date": "2024-03-04T16:00:00",
      "date_unixtime": "1709568000",
      "actor": "Павел Дуров",
      "action": "pin_message",
      "message_id": 1,
      "text": "Павел Дуров закрепил сообщение"
    }
  ]
}

saved_export = {
  "name": "Избранное",
  "type": "saved_messages",
  "id": 9999999,
  "messages": [
    {
      "id": 1,
      "type": "message",
      "date": "2024-03-05T09:00:00",
      "date_unixtime": "1709629200",
      "from": "Владелец",
      "from_id": "user9999999",
      "text": "Заметка в Избранном: проверить работу вкладок Чаты и Избранное."
    },
    {
      "id": 2,
      "type": "message",
      "date": "2024-03-05T09:15:00",
      "date_unixtime": "1709630100",
      "from": "Владелец",
      "from_id": "user9999999",
      "text": "Вторая важная заметка в Избранном."
    }
  ]
}

os.makedirs("d:/Android/test_data/TestExport", exist_ok=True)
os.makedirs("d:/Android/test_data/SavedExport", exist_ok=True)

with open("d:/Android/test_data/TestExport/result.json", "w", encoding="utf-8") as f:
    json.dump(test_export, f, ensure_ascii=False, indent=2)

with open("d:/Android/test_data/SavedExport/result.json", "w", encoding="utf-8") as f:
    json.dump(saved_export, f, ensure_ascii=False, indent=2)

print("Test JSON files created successfully")
