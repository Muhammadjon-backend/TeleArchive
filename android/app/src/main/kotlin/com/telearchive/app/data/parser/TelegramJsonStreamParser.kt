package com.telearchive.app.data.parser

import java.util.Base64
import android.util.JsonReader
import android.util.JsonToken
import java.io.InputStream
import java.io.InputStreamReader
import java.nio.charset.StandardCharsets
import java.util.regex.Pattern

data class ParsedHeader(
    val name: String,
    val type: String,
    val id: Long,
    val isSavedMessages: Boolean,
    val listIndex: Int // -1 if single chat export, >= 0 if inside chats.list
)

data class RawMessage(
    val id: Long,
    val type: String,
    val date: String,
    val dateUnix: Long,
    val from: String,
    val fromId: String,
    val text: String,
    val encodedLinks: String,
    val replyToMessageId: Long,
    val forwardedFrom: String,
    val forwardedFromId: String,
    val mediaPath: String,
    val thumbPath: String,
    val fileName: String,
    val mimeType: String,
    val mediaType: String,
    val durationSeconds: Int,
    val fileSize: Long,
    val reactions: String,
    val action: String,
    val actor: String,
    val serviceText: String,
    val width: Int,
    val height: Int,
    val albumId: String,
    val pinnedTarget: Long
)

class TelegramJsonStreamParser {

    private val urlPattern = Pattern.compile("(?i)\\b(?:https?://|www\\.)[^\\s<>]+")

    /**
     * Pass 1: Quick scan of the root object or chats.list to find chat metadata.
     */
    fun scanHeader(inputStream: InputStream): ParsedHeader {
        val reader = JsonReader(InputStreamReader(inputStream, StandardCharsets.UTF_8))
        reader.isLenient = true
        var name = ""
        var type = ""
        var id = 0L
        var hasRootMessages = false
        var savedMessagesIndex = -1
        var savedName = ""
        var savedId = 0L

        reader.beginObject()
        while (reader.hasNext()) {
            when (reader.nextName()) {
                "name" -> name = reader.nextString()
                "type" -> type = reader.nextString()
                "id" -> id = nextLongOrString(reader)
                "messages" -> {
                    hasRootMessages = true
                    reader.skipValue()
                }
                "chats" -> {
                    // Account export structure: {"chats": {"list": [...]}}
                    reader.beginObject()
                    while (reader.hasNext()) {
                        if (reader.nextName() == "list") {
                            reader.beginArray()
                            var currentIndex = 0
                            while (reader.hasNext()) {
                                reader.beginObject()
                                var chatType = ""
                                var chatName = ""
                                var chatId = 0L
                                var chatHasMessages = false
                                while (reader.hasNext()) {
                                    when (reader.nextName()) {
                                        "name" -> chatName = reader.nextString()
                                        "type" -> chatType = reader.nextString()
                                        "id" -> chatId = nextLongOrString(reader)
                                        "messages" -> {
                                            chatHasMessages = true
                                            reader.skipValue()
                                        }
                                        else -> reader.skipValue()
                                    }
                                }
                                reader.endObject()
                                if (savedMessagesIndex < 0 && chatHasMessages &&
                                    chatType.equals("saved_messages", ignoreCase = true)
                                ) {
                                    savedMessagesIndex = currentIndex
                                    savedName = if (chatName.isBlank()) "Избранное" else chatName
                                    savedId = chatId
                                }
                                currentIndex++
                            }
                            reader.endArray()
                        } else {
                            reader.skipValue()
                        }
                    }
                    reader.endObject()
                }
                else -> reader.skipValue()
            }
        }
        reader.endObject()
        reader.close()

        return if (hasRootMessages) {
            val isSaved = type.equals("saved_messages", ignoreCase = true)
            ParsedHeader(
                name = if (isSaved && name.isBlank()) "Избранное" else if (name.isBlank()) "Чат" else name,
                type = if (type.isBlank()) "personal_chat" else type,
                id = id,
                isSavedMessages = isSaved,
                listIndex = -1
            )
        } else if (savedMessagesIndex >= 0) {
            ParsedHeader(
                name = savedName,
                type = "saved_messages",
                id = savedId,
                isSavedMessages = true,
                listIndex = savedMessagesIndex
            )
        } else {
            throw IllegalArgumentException("В JSON не найден отдельный чат или «Избранное».")
        }
    }

    /**
     * Pass 2: Streams messages array directly into consumer.
     */
    fun streamMessages(
        inputStream: InputStream,
        header: ParsedHeader,
        onProgress: ((count: Long) -> Unit)? = null,
        onMessage: (RawMessage) -> Unit
    ) {
        val reader = JsonReader(InputStreamReader(inputStream, StandardCharsets.UTF_8))
        reader.isLenient = true

        reader.beginObject()
        if (header.listIndex < 0) {
            // Locate root messages array
            while (reader.hasNext()) {
                if (reader.nextName() == "messages") {
                    readMessagesArray(reader, header, onProgress, onMessage)
                    break
                } else {
                    reader.skipValue()
                }
            }
        } else {
            // Locate chats.list[listIndex].messages
            while (reader.hasNext()) {
                if (reader.nextName() == "chats") {
                    reader.beginObject()
                    while (reader.hasNext()) {
                        if (reader.nextName() == "list") {
                            reader.beginArray()
                            var index = 0
                            while (reader.hasNext()) {
                                if (index == header.listIndex) {
                                    reader.beginObject()
                                    while (reader.hasNext()) {
                                        if (reader.nextName() == "messages") {
                                            readMessagesArray(reader, header, onProgress, onMessage)
                                            while (reader.hasNext()) {
                                                reader.nextName()
                                                reader.skipValue()
                                            }
                                            break
                                        } else {
                                            reader.skipValue()
                                        }
                                    }
                                    reader.endObject()
                                    break
                                } else {
                                    reader.skipValue()
                                }
                                index++
                            }
                            // drain rest of list if needed
                            while (reader.hasNext()) reader.skipValue()
                            reader.endArray()
                        } else {
                            reader.skipValue()
                        }
                    }
                    reader.endObject()
                    break
                } else {
                    reader.skipValue()
                }
            }
        }
        try { reader.close() } catch (_: Exception) {}
    }

    private fun readMessagesArray(
        reader: JsonReader,
        header: ParsedHeader,
        onProgress: ((count: Long) -> Unit)?,
        onMessage: (RawMessage) -> Unit
    ) {
        reader.beginArray()
        var count = 0L

        while (reader.hasNext()) {
            val msg = parseSingleMessage(reader, header)
            if (msg != null) {
                onMessage(msg)
                count++
                if (count % 2000 == 0L) {
                    onProgress?.invoke(count)
                }
            }
        }
        reader.endArray()
        onProgress?.invoke(count)
    }

    private fun parseSingleMessage(reader: JsonReader, header: ParsedHeader): RawMessage? {
        reader.beginObject()

        var id = 0L
        var type = "message"
        var date = ""
        var dateUnix = 0L
        var from = ""
        var fromId = ""
        var rawText = ""
        var encodedLinks = ""
        var replyToId = 0L
        var forwardedFrom = ""
        var forwardedFromId = ""
        var photo = ""
        var file = ""
        var thumbnail = ""
        var fileName = ""
        var mimeType = ""
        var mediaType = ""
        var durationSeconds = 0
        var fileSize = 0L
        var photoFileSize = 0L
        var reactions = ""
        var action = ""
        var actor = ""
        var width = 0
        var height = 0
        var albumId = ""
        var pinnedTarget = 0L
        var entityText = ""
        var entityLinks = ""

        while (reader.hasNext()) {
            when (val key = reader.nextName()) {
                "id" -> id = nextLongOrString(reader)
                "type" -> type = reader.nextString()
                "date" -> date = reader.nextString()
                "date_unixtime" -> dateUnix = nextLongOrString(reader)
                "from" -> from = nextNullableString(reader)
                "from_id" -> fromId = nextNullableString(reader)
                "text" -> {
                    val extracted = parseTextProperty(reader)
                    rawText = extracted.first
                    encodedLinks = extracted.second
                }
                "text_entities" -> {
                    val extracted = parseTextProperty(reader)
                    entityText = extracted.first
                    entityLinks = extracted.second
                }
                "reply_to_message_id" -> replyToId = nextLongOrString(reader)
                "forwarded_from" -> forwardedFrom = nextNullableString(reader)
                "saved_from" -> if (forwardedFrom.isBlank()) forwardedFrom = nextNullableString(reader) else reader.skipValue()
                "forwarded_from_id" -> forwardedFromId = nextNullableString(reader)
                "photo" -> photo = nextNullableString(reader)
                "file" -> file = nextNullableString(reader)
                "thumbnail" -> thumbnail = nextNullableString(reader)
                "file_name" -> fileName = nextNullableString(reader)
                "mime_type" -> mimeType = nextNullableString(reader)
                "media_type" -> mediaType = nextNullableString(reader)
                "duration_seconds" -> durationSeconds = reader.nextInt()
                "file_size" -> fileSize = nextLongOrString(reader)
                "photo_file_size" -> photoFileSize = nextLongOrString(reader)
                "reactions" -> reactions = parseReactions(reader)
                "action" -> action = nextNullableString(reader)
                "actor" -> actor = nextNullableString(reader)
                "width" -> width = reader.nextInt()
                "height" -> height = reader.nextInt()
                "grouped_id" -> albumId = nextNullableString(reader)
                "media_group_id" -> if (albumId.isBlank()) albumId = nextNullableString(reader) else reader.skipValue()
                "message_id" -> pinnedTarget = nextLongOrString(reader)
                else -> reader.skipValue()
            }
        }
        reader.endObject()

        if (type.equals("unsupported", ignoreCase = true)) return null
        if (entityText == rawText && entityLinks.isNotBlank()) {
            encodedLinks = listOf(entityLinks, encodedLinks).filter { it.isNotBlank() }.joinToString("\n")
        }

        val finalMedia = if (photo.isNotBlank()) photo else file
        val finalMediaType = if (photo.isNotBlank() && mediaType.isBlank()) "photo"
            else com.telearchive.app.model.archiveMediaKind(mediaType, mimeType, finalMedia)
        val finalFileSize = if (fileSize > 0) fileSize else photoFileSize

        // Auto-group albums if grouped_id is missing but consecutive photos/videos have same timestamp and sender
        if (albumId.isBlank() && (finalMediaType == "photo" || finalMediaType == "video_file") && dateUnix > 0) {
            albumId = "auto:$dateUnix:$fromId:$forwardedFromId"
        }

        val serviceText = buildServiceText(type, action, actor, rawText, durationSeconds)

        return RawMessage(
            id = id,
            type = type,
            date = date,
            dateUnix = dateUnix,
            from = from,
            fromId = fromId,
            text = rawText,
            encodedLinks = encodedLinks,
            replyToMessageId = replyToId,
            forwardedFrom = forwardedFrom,
            forwardedFromId = forwardedFromId,
            mediaPath = finalMedia,
            thumbPath = thumbnail,
            fileName = fileName,
            mimeType = mimeType,
            mediaType = finalMediaType,
            durationSeconds = durationSeconds,
            fileSize = finalFileSize,
            reactions = reactions,
            action = action,
            actor = actor,
            serviceText = serviceText,
            width = width,
            height = height,
            albumId = albumId,
            pinnedTarget = pinnedTarget
        )
    }

    private fun parseTextProperty(reader: JsonReader): Pair<String, String> {
        val token = reader.peek()
        val textBuilder = StringBuilder()
        val linkSpans = mutableListOf<Triple<Int, Int, String>>() // start, length, url

        if (token == JsonToken.STRING) {
            val str = reader.nextString()
            textBuilder.append(str)
        } else if (token == JsonToken.BEGIN_ARRAY) {
            reader.beginArray()
            while (reader.hasNext()) {
                val itemToken = reader.peek()
                if (itemToken == JsonToken.STRING) {
                    textBuilder.append(reader.nextString())
                } else if (itemToken == JsonToken.BEGIN_OBJECT) {
                    reader.beginObject()
                    var pieceText = ""
                    var pieceType = ""
                    var pieceHref = ""
                    while (reader.hasNext()) {
                        when (reader.nextName()) {
                            "text" -> pieceText = reader.nextString()
                            "type" -> pieceType = reader.nextString()
                            "href" -> pieceHref = reader.nextString()
                            else -> reader.skipValue()
                        }
                    }
                    reader.endObject()

                    val start = textBuilder.length
                    textBuilder.append(pieceText)
                    val len = pieceText.length

                    val url = when (pieceType) {
                        "text_link" -> pieceHref
                        "link" -> pieceText
                        "email" -> "mailto:$pieceText"
                        "phone" -> "tel:$pieceText"
                        "mention" -> if (pieceText.startsWith("@")) "https://t.me/${pieceText.substring(1)}" else ""
                        else -> ""
                    }
                    if (url.isNotBlank() && len > 0) {
                        linkSpans.add(Triple(start, len, url))
                    }
                } else {
                    reader.skipValue()
                }
            }
            reader.endArray()
        } else {
            reader.skipValue()
        }

        // Also search plain URLs via regex
        val fullText = textBuilder.toString()
        val matcher = urlPattern.matcher(fullText)
        while (matcher.find()) {
            var url = matcher.group()
            // trim trailing punctuation
            while (url.isNotEmpty() && ".,!?;:)]}'\"".indexOf(url.last()) >= 0) {
                url = url.substring(0, url.length - 1)
            }
            val start = matcher.start()
            val len = url.length
            val alreadyOverlaps = linkSpans.any { (s, l, _) -> start < s + l && start + len > s }
            if (!alreadyOverlaps && len > 0) {
                val normalized = if (url.startsWith("www.", ignoreCase = true)) "https://$url" else url
                linkSpans.add(Triple(start, len, normalized))
            }
        }

        linkSpans.sortBy { it.first }
        val encoded = StringBuilder()
        var prevEnd = -1
        for ((s, l, url) in linkSpans) {
            if (s >= prevEnd) {
                if (encoded.isNotEmpty()) encoded.append('\n')
                val b64 = Base64.getEncoder().encodeToString(url.toByteArray(StandardCharsets.UTF_8))
                encoded.append(s).append(',').append(l).append(',').append(b64)
                prevEnd = s + l
            }
        }

        return Pair(fullText, encoded.toString())
    }

    private fun parseReactions(reader: JsonReader): String {
        if (reader.peek() != JsonToken.BEGIN_ARRAY) {
            reader.skipValue()
            return ""
        }
        val items = mutableListOf<String>()
        reader.beginArray()
        while (reader.hasNext()) {
            reader.beginObject()
            var emoji = ""
            var count = 0L
            while (reader.hasNext()) {
                when (reader.nextName()) {
                    "emoji" -> emoji = reader.nextString()
                    "count" -> count = nextLongOrString(reader)
                    else -> reader.skipValue()
                }
            }
            reader.endObject()
            if (emoji.isNotBlank()) {
                items.add(if (count > 1) "$emoji $count" else emoji)
            }
        }
        reader.endArray()
        return items.joinToString("   ")
    }

    private fun buildServiceText(
        kind: String,
        action: String,
        actor: String,
        rawText: String,
        durationSeconds: Int
    ): String {
        if (!kind.equals("service", ignoreCase = true)) return ""
        val who = if (actor.isBlank()) "Участник" else actor
        return when (action) {
            "pin_message" -> "$who закрепил(а) сообщение"
            "phone_call" -> if (durationSeconds > 0) "Звонок · $durationSeconds сек." else "Звонок"
            "take_screenshot" -> "$who сделал(а) снимок экрана"
            "set_chat_wallpaper", "set_same_chat_wallpaper" -> "$who изменил(а) фон чата"
            else -> if (rawText.isNotBlank()) rawText else "Событие в чате"
        }
    }

    private fun nextLongOrString(reader: JsonReader): Long {
        return when (reader.peek()) {
            JsonToken.NUMBER -> reader.nextLong()
            JsonToken.STRING -> {
                val s = reader.nextString()
                s.toLongOrNull() ?: 0L
            }
            else -> {
                reader.skipValue()
                0L
            }
        }
    }

    private fun nextNullableString(reader: JsonReader): String {
        return if (reader.peek() == JsonToken.NULL) {
            reader.nextNull()
            ""
        } else {
            reader.nextString()
        }
    }
}
