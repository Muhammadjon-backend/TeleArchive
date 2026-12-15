package com.telearchive.app.model

import java.time.LocalDateTime
import java.time.format.DateTimeFormatter
import java.time.format.DateTimeParseException
import java.util.Locale

/**
 * Handles Telegram exported wall-clock timestamps without timezone shift,
 * exactly preserving the desktop TeleArchive v1.9.4 logic.
 */
object TelegramDate {
    private val ISO_FORMATTER = DateTimeFormatter.ofPattern("yyyy-MM-dd'T'HH:mm:ss")
    private val DAY_FORMATTER = DateTimeFormatter.ofPattern("d MMMM yyyy", Locale("ru"))
    private val TIME_FORMATTER = DateTimeFormatter.ofPattern("HH:mm", Locale.US)

    fun parse(text: String?, unixSeconds: Long = 0): LocalDateTime {
        if (!text.isNullOrBlank()) {
            val trimmed = text.trim()
            try {
                // If it ends with Z or has timezone offset, parse first 19 chars to avoid shifting days
                val normalized = when {
                    trimmed.length >= 19 && (trimmed[10] == 'T' || trimmed[10] == ' ') -> {
                        trimmed.substring(0, 19).replace(' ', 'T')
                    }
                    else -> trimmed.replace(' ', 'T')
                }
                return LocalDateTime.parse(normalized, DateTimeFormatter.ISO_LOCAL_DATE_TIME)
            } catch (_: DateTimeParseException) {
                try {
                    return LocalDateTime.parse(trimmed, ISO_FORMATTER)
                } catch (_: Exception) {}
            }
        }
        if (unixSeconds > 0) {
            return LocalDateTime.ofEpochSecond(unixSeconds, 0, java.time.ZoneOffset.UTC)
        }
        return LocalDateTime.MIN
    }

    fun formatDay(date: LocalDateTime): String {
        if (date == LocalDateTime.MIN) return ""
        val today = LocalDateTime.now().toLocalDate()
        val localDate = date.toLocalDate()
        return when (localDate) {
            today -> "Сегодня"
            today.minusDays(1) -> "Вчера"
            else -> localDate.format(DAY_FORMATTER)
        }
    }

    fun formatTime(date: LocalDateTime): String {
        if (date == LocalDateTime.MIN) return ""
        return date.format(TIME_FORMATTER)
    }
}

data class ArchiveEntry(
    val jsonPath: String,
    val databasePath: String,
    val chatName: String,
    val chatType: String,
    val displayName: String = "",
    val lastSequence: Long = 0,
    val messageCount: Long = 0,
    val readingSequence: Long = -1,
    val indexRevision: Long = 0
) {
    val isSavedMessages: Boolean
        get() = chatType.equals("saved_messages", ignoreCase = true)

    val effectiveName: String
        get() {
            if (displayName.isNotBlank()) return displayName
            if (isSavedMessages) return "Избранное"
            if (chatName.isNotBlank()) return chatName
            return "Архив"
        }
}

data class ArchiveMeta(
    val name: String,
    val type: String,
    val chatId: Long,
    val messageCount: Long,
    val firstSequence: Long,
    val lastSequence: Long,
    val firstDate: String,
    val lastDate: String,
    val hasFts: Boolean
)

data class LinkItem(
    val start: Int,
    val length: Int,
    val label: String,
    val url: String
)

data class MessageItem(
    val sequence: Long,
    val telegramId: Long,
    val kind: String = "message",
    val action: String = "",
    val actor: String = "",
    val dateText: String = "",
    val dateUnix: Long = 0,
    val fromName: String = "",
    val fromId: String = "",
    val outgoing: Boolean = false,
    val text: String = "",
    val replyTo: Long = 0,
    val replySender: String = "",
    val replyText: String = "",
    val replyMediaType: String = "",
    val replyMediaPath: String = "",
    val replyThumbnailPath: String = "",
    val replyOutgoing: Boolean = false,
    val forwardedFrom: String = "",
    val forwardedFromId: String = "",
    val mediaPath: String = "",
    val thumbnailPath: String = "",
    val fileName: String = "",
    val mimeType: String = "",
    val mediaType: String = "",
    val mediaWidth: Int = 0,
    val mediaHeight: Int = 0,
    val albumId: String = "",
    val pinnedTarget: Long = 0,
    val duration: Int = 0,
    val fileSize: Long = 0,
    val reactions: String = "",
    val serviceText: String = "",
    val displaySender: String = "",
    val links: List<LinkItem> = emptyList(),
    var isAlbumContinuation: Boolean = false,
    var albumItems: List<MessageItem>? = null,
    var dayHeader: String = "",
    var isHighlighted: Boolean = false
) {
    val isService: Boolean
        get() = kind.equals("service", ignoreCase = true)

    val date: LocalDateTime by lazy { TelegramDate.parse(dateText, dateUnix) }
    val timeText: String by lazy { TelegramDate.formatTime(date) }
}

data class SearchResultItem(
    val sequence: Long,
    val telegramId: Long,
    val dateText: String,
    val text: String,
    val fromName: String,
    val outgoing: Boolean,
    val mediaType: String,
    val displaySender: String
) {
    val date: LocalDateTime by lazy { TelegramDate.parse(dateText) }
}

data class SenderSearchCount(
    val sender: String,
    val count: Long
)

data class SearchStatistics(
    val total: Long = 0,
    val senders: List<SenderSearchCount> = emptyList()
)

data class MediaItem(
    val sequence: Long,
    val telegramId: Long,
    val dateText: String,
    val mediaPath: String,
    val thumbnailPath: String,
    val fileName: String,
    val mimeType: String,
    val mediaType: String,
    val duration: Int,
    val fileSize: Long,
    val mediaWidth: Int,
    val mediaHeight: Int,
    val fromName: String,
    val outgoing: Boolean,
    val links: List<LinkItem> = emptyList(),
    val text: String = ""
) {
    val date: LocalDateTime by lazy { TelegramDate.parse(dateText) }

    fun asMessage() = MessageItem(
        sequence = sequence, telegramId = telegramId, dateText = dateText, fromName = fromName,
        outgoing = outgoing, text = text, mediaPath = mediaPath, thumbnailPath = thumbnailPath, fileName = fileName,
        mimeType = mimeType, mediaType = mediaType, duration = duration, fileSize = fileSize,
        mediaWidth = mediaWidth, mediaHeight = mediaHeight, links = links
    )
}

data class CalendarDayItem(
    val date: String,            // "yyyy-MM-dd"
    val sequence: Long,
    val previewPath: String,
    val videoPreview: Boolean
)

data class ImportProgress(
    val percent: Int,
    val status: String,
    val messages: Long
)

fun toMediaModel(path: String): Any {
    if (path.isBlank()) return ""
    return if (path.startsWith("content:") || path.startsWith("file:")) {
        android.net.Uri.parse(path)
    } else {
        java.io.File(path)
    }
}
