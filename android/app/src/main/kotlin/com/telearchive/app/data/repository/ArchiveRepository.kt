package com.telearchive.app.data.repository

import android.content.Context
import android.database.Cursor
import android.database.sqlite.SQLiteDatabase
import android.net.Uri
import android.os.SystemClock
import android.provider.DocumentsContract
import android.provider.DocumentsContract.Document
import java.util.Base64
import com.telearchive.app.data.database.ArchiveDatabaseHelper
import com.telearchive.app.model.ArchiveMeta
import com.telearchive.app.model.CalendarDayItem
import com.telearchive.app.model.GalleryIndex
import com.telearchive.app.model.ArchiveLinks
import com.telearchive.app.model.LinkItem
import com.telearchive.app.model.MediaItem
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.SearchResultItem
import com.telearchive.app.model.SearchStatistics
import com.telearchive.app.model.SenderSearchCount
import com.telearchive.app.model.TelegramDate
import com.telearchive.app.model.archiveMediaKind
import java.io.File
import java.nio.charset.StandardCharsets
import java.time.LocalDate
import java.time.LocalDateTime
import java.util.TreeMap
import java.util.concurrent.ConcurrentHashMap
import java.util.regex.Pattern

data class InitialChatPage(val messages: List<MessageItem>, val pinned: MessageItem?)

class ArchiveRepository(
    private val dbHelper: ArchiveDatabaseHelper,
    val exportRoot: File,
    private var customDisplayName: String = "",
    val treeUri: Uri? = null,
    private val context: Context? = null,
    archiveRevision: Long = 0L
) {

    internal val galleryCacheTag = "${treeUri ?: exportRoot.path}:$archiveRevision"

    private val db: SQLiteDatabase by lazy { dbHelper.readableDatabase }
    private val firstGalleryPages = ConcurrentHashMap<String, List<MediaItem>>()
    private val galleryIndexes = ConcurrentHashMap<String, GalleryIndex>()
    private val mediaPaths = android.util.LruCache<String, String>(4096)
    private val missingMediaPaths = android.util.LruCache<String, Long>(512)
    private val folderContents = ConcurrentHashMap<String, Map<String, String>>()
    val meta: ArchiveMeta by lazy { dbHelper.readMeta(db) }

    val effectiveName: String
        get() = if (customDisplayName.isNotBlank()) customDisplayName else meta.name

    fun setDisplayName(name: String) {
        customDisplayName = name.trim()
    }

    fun close() = dbHelper.close()

    companion object {
        const val GALLERY_PAGE_SIZE = 64
        private const val MESSAGE_COLUMNS = """
            m.seq, m.tg_id, m.kind, m.action, m.actor, m.date_text, m.date_unix, m.from_name, m.from_id,
            m.outgoing, m.text, m.reply_to, m.forwarded_from, m.forwarded_from_id, m.media_path, m.thumb_path,
            m.file_name, m.mime_type, m.media_type, m.duration, m.file_size, m.reactions, m.service_text, m.links, m.media_width, m.media_height,
            m.album_id, m.pinned_target, COALESCE(r.from_name,''), COALESCE(r.text,''), COALESCE(r.outgoing,0),
            COALESCE(r.media_type,''), COALESCE(r.media_path,''), COALESCE(r.thumb_path,'')
        """

        private const val MEDIA_COLUMNS = """
            m.seq, m.tg_id, m.date_text, m.media_path, m.thumb_path, m.file_name, m.mime_type, m.media_type,
            m.duration, m.file_size, m.media_width, m.media_height, m.from_name, m.outgoing, m.text, m.links
        """

        private const val CALENDAR_DAY = """
            CASE
                WHEN trim(date_text) GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]*'
                    THEN substr(trim(date_text), 1, 10)
                WHEN date_unix > 0 THEN strftime('%Y-%m-%d', date_unix, 'unixepoch')
            END
        """
    }

    fun latest(count: Int, resolveAttachments: Boolean = true): List<MessageItem> {
        val sql = "SELECT $MESSAGE_COLUMNS FROM messages m LEFT JOIN messages r ON r.tg_id=m.reply_to ORDER BY m.seq DESC LIMIT ?;"
        val list = queryMessages(sql, arrayOf(count.toString()), resolveAttachments)
        val reversed = list.reversed().toMutableList()
        normalizeMessages(reversed)
        return reversed
    }

    fun window(centerSequence: Long, before: Int, after: Int, resolveAttachments: Boolean = true): List<MessageItem> {
        val start = (centerSequence - before).coerceAtLeast(0L)
        val end = centerSequence + after
        val sql = "SELECT $MESSAGE_COLUMNS FROM messages m LEFT JOIN messages r ON r.tg_id=m.reply_to WHERE m.seq BETWEEN ? AND ? ORDER BY m.seq;"
        val list = queryMessages(sql, arrayOf(start.toString(), end.toString()), resolveAttachments).toMutableList()
        normalizeMessages(list)
        return list
    }

    fun initialChatPage(anchor: Long): InitialChatPage {
        val saved = if (anchor >= 0L) window(anchor, 32, 28, resolveAttachments = false) else emptyList()
        val messages = saved.ifEmpty { latest(48, resolveAttachments = false) }
        val pinned = queryMessages(
            """
                SELECT $MESSAGE_COLUMNS
                FROM messages pin
                JOIN messages target ON target.tg_id = pin.pinned_target
                JOIN messages m ON m.seq = CASE WHEN COALESCE(target.album_id, '') = '' OR
                    ${mediaCondition("round", "target")} OR ${mediaCondition("animation", "target")} THEN target.seq ELSE (
                    SELECT a.seq FROM messages a WHERE a.album_id = target.album_id ORDER BY a.seq LIMIT 1
                ) END
                LEFT JOIN messages r ON r.tg_id = m.reply_to
                WHERE pin.action = 'pin_message' AND pin.pinned_target > 0
                ORDER BY m.seq DESC LIMIT 1
            """.trimIndent(),
            null,
            resolveAttachments = false
        ).firstOrNull()
        return InitialChatPage(messages, pinned)
    }

    fun before(sequence: Long, count: Int, resolveAttachments: Boolean = true): List<MessageItem> {
        val sql = "SELECT $MESSAGE_COLUMNS FROM messages m LEFT JOIN messages r ON r.tg_id=m.reply_to WHERE m.seq < ? ORDER BY m.seq DESC LIMIT ?;"
        val list = queryMessages(sql, arrayOf(sequence.toString(), count.toString()), resolveAttachments)
        val reversed = list.reversed().toMutableList()
        normalizeMessages(reversed)
        return reversed
    }

    fun after(sequence: Long, count: Int, resolveAttachments: Boolean = true): List<MessageItem> {
        val sql = "SELECT $MESSAGE_COLUMNS FROM messages m LEFT JOIN messages r ON r.tg_id=m.reply_to WHERE m.seq > ? ORDER BY m.seq ASC LIMIT ?;"
        val list = queryMessages(sql, arrayOf(sequence.toString(), count.toString()), resolveAttachments).toMutableList()
        normalizeMessages(list)
        return list
    }

    fun joinChatPages(older: List<MessageItem>, newer: List<MessageItem>): List<MessageItem> {
        if (older.isEmpty()) return newer
        if (newer.isEmpty()) return older
        val previous = older.last()
        val next = newer.first()
        val album = previous.albumId
        if (album.isNotBlank() && next.albumId == album && previous.canJoinAlbum() && next.canJoinAlbum()) {
            var start = older.lastIndex
            while (start > 0 && older[start - 1].albumId == album && older[start - 1].canJoinAlbum()) start--
            var end = 1
            while (end < newer.size && newer[end].albumId == album && newer[end].canJoinAlbum()) end++
            val seam = (older.subList(start, older.size) + newer.subList(0, end)).map { it.copy() }.toMutableList()
            normalizeMessages(seam, older.getOrNull(start - 1)?.date?.toLocalDate())
            return older.subList(0, start) + seam + newer.subList(end, newer.size)
        }
        val nextPage = if (next.dayHeader.isNotBlank() && next.date.toLocalDate() == previous.date.toLocalDate()) {
            listOf(next.copy(dayHeader = "")) + newer.drop(1)
        } else newer
        return older + nextPage
    }

    fun sequenceForTelegramId(telegramId: Long): Long {
        val cursor = db.rawQuery("SELECT seq FROM messages WHERE tg_id=? LIMIT 1;", arrayOf(telegramId.toString()))
        cursor.use {
            if (it.moveToFirst()) return it.getLong(0)
        }
        return -1L
    }

    fun sequenceForDate(datePrefix: String): Long {
        val cursor = db.rawQuery(
            "SELECT seq FROM messages WHERE ($CALENDAR_DAY)=? ORDER BY seq LIMIT 1;",
            arrayOf(datePrefix)
        )
        cursor.use {
            if (it.moveToFirst()) return it.getLong(0)
        }
        return -1L
    }

    fun calendarRange(): ClosedRange<LocalDate>? {
        val first = TelegramDate.parse(meta.firstDate)
        val last = TelegramDate.parse(meta.lastDate)
        if (first != LocalDateTime.MIN && last != LocalDateTime.MIN && first <= last) {
            return first.toLocalDate()..last.toLocalDate()
        }
        return db.rawQuery("SELECT MIN($CALENDAR_DAY), MAX($CALENDAR_DAY) FROM messages", null).use { cursor ->
            if (!cursor.moveToFirst()) return@use null
            val lower = cursor.getString(0)?.let { runCatching { LocalDate.parse(it) }.getOrNull() }
            val upper = cursor.getString(1)?.let { runCatching { LocalDate.parse(it) }.getOrNull() }
            if (lower != null && upper != null) lower..upper else null
        }
    }

    fun calendarDays(startDate: String, endDateExclusive: String, includePreviews: Boolean = true): List<CalendarDayItem> {
        val sqlDays = """
            SELECT $CALENDAR_DAY AS day, MIN(seq)
            FROM messages
            WHERE day >= ? AND day < ?
            GROUP BY day
            ORDER BY day
        """.trimIndent()

        val days = db.rawQuery(sqlDays, arrayOf(startDate, endDateExclusive)).use { cursor ->
            buildList {
                while (cursor.moveToNext()) {
                    add(CalendarDayItem(date = cursor.getString(0), sequence = cursor.getLong(1),
                        previewPath = "", videoPreview = false))
                }
            }
        }
        return if (includePreviews) calendarPreviews(days) else days
    }

    fun calendarPreviews(days: List<CalendarDayItem>): List<CalendarDayItem> {
        if (days.isEmpty()) return days
        val daysMap = days.associateBy(CalendarDayItem::date).toMutableMap()
        val start = days.first().date
        val end = days.last().date
        val sqlPreviews = """
            SELECT $CALENDAR_DAY AS day, media_type, media_path, thumb_path
            FROM messages
            WHERE media_type IN ('photo','video_file','video') AND day >= ? AND day <= ?
            ORDER BY seq
        """.trimIndent()

        db.rawQuery(sqlPreviews, arrayOf(start, end)).use { cursor ->
            while (cursor.moveToNext()) {
                val dayKey = cursor.getString(0)
                val item = daysMap[dayKey] ?: continue
                if (item.previewPath.isNotBlank()) continue
                val thumbnail = cursor.getString(3).orEmpty()
                val media = cursor.getString(2).orEmpty()
                val resolved = resolveMedia(thumbnail).ifBlank {
                    if (thumbnail == media) "" else resolveMedia(media)
                }
                if (resolved.isNotBlank()) {
                    daysMap[dayKey] = item.copy(previewPath = resolved, videoPreview = cursor.getString(1) != "photo")
                }
            }
        }
        return days.map { daysMap.getValue(it.date) }
    }

    fun search(query: String, count: Int, beforeSequence: Long = -1, sender: String? = null): List<SearchResultItem> {
        val trimmed = query.trim()
        if (trimmed.isEmpty()) return emptyList()

        val expression = if (meta.hasFts) tokenizeFts(trimmed) else ""
        if (expression.isNotEmpty()) {
            runCatching {
                searchPage("messages_fts JOIN messages m ON m.seq=messages_fts.rowid",
                    "messages_fts MATCH ?", listOf(expression), count, beforeSequence, sender)
            }.getOrNull()?.let { return it }
        }
        val pattern = "%" + trimmed.replace("\\", "\\\\").replace("%", "\\%").replace("_", "\\_") + "%"
        return searchPage("messages m", "(m.text LIKE ? ESCAPE '\\' OR m.from_name LIKE ? ESCAPE '\\')",
            listOf(pattern, pattern), count, beforeSequence, sender)
    }

    private fun searchPage(
        from: String, match: String, terms: List<String>,
        count: Int, beforeSequence: Long, sender: String?
    ): List<SearchResultItem> {
        val conditions = mutableListOf(match)
        val args = terms.toMutableList()
        if (beforeSequence >= 0) {
            conditions.add("m.seq < ?")
            args.add(beforeSequence.toString())
        }
        if (sender != null) {
            conditions.add("(CASE WHEN m.outgoing<>0 THEN 'Вы' WHEN ?='personal_chat' OR TRIM(m.from_name)='' THEN ? ELSE m.from_name END)=?")
            args.addAll(listOf(meta.type, effectiveName, sender))
        }
        args.add(count.toString())
        val filters = conditions.joinToString(" AND ")
        val sql = """
            SELECT m.seq, m.tg_id, m.date_text, m.text, m.from_name, m.outgoing, m.media_type
            FROM $from WHERE $filters ORDER BY m.seq DESC LIMIT ?
        """.trimIndent()
        return readSearchCursor(db.rawQuery(sql, args.toTypedArray()))
    }

    private fun readSearchCursor(cursor: Cursor): List<SearchResultItem> {
        val list = mutableListOf<SearchResultItem>()
        cursor.use {
            while (it.moveToNext()) {
                val outgoing = it.getInt(5) != 0
                val fromName = it.getString(4) ?: ""
                val sender = if (outgoing) "Вы" else displayIncoming(fromName)
                list.add(
                    SearchResultItem(
                        sequence = it.getLong(0),
                        telegramId = it.getLong(1),
                        dateText = it.getString(2) ?: "",
                        text = it.getString(3) ?: "",
                        fromName = fromName,
                        outgoing = outgoing,
                        mediaType = it.getString(6) ?: "",
                        displaySender = sender
                    )
                )
            }
        }
        return list
    }

    fun searchCounts(query: String): SearchStatistics {
        val trimmed = query.trim()
        if (trimmed.isEmpty()) return SearchStatistics()

        if (meta.hasFts) {
            val expr = tokenizeFts(trimmed)
            if (expr.isNotEmpty()) {
                try {
                    val sql = """
                        SELECT m.outgoing, MAX(m.from_name), COUNT(*)
                        FROM messages_fts JOIN messages m ON m.seq=messages_fts.rowid
                        WHERE messages_fts MATCH ?
                        GROUP BY m.outgoing, CASE WHEN m.outgoing=1 THEN 'self' ELSE COALESCE(NULLIF(m.from_id,''),m.from_name) END
                        ORDER BY COUNT(*) DESC;
                    """.trimIndent()
                    return readSearchCounts(sql, arrayOf(expr))
                } catch (_: Exception) {}
            }
        }

        val pattern = "%" + trimmed.replace("\\", "\\\\").replace("%", "\\%").replace("_", "\\_") + "%"
        val sql = """
            SELECT m.outgoing, MAX(m.from_name), COUNT(*)
            FROM messages m
            WHERE (m.text LIKE ? ESCAPE '\' OR m.from_name LIKE ? ESCAPE '\')
            GROUP BY m.outgoing, CASE WHEN m.outgoing=1 THEN 'self' ELSE COALESCE(NULLIF(m.from_id,''),m.from_name) END
            ORDER BY COUNT(*) DESC;
        """.trimIndent()
        return readSearchCounts(sql, arrayOf(pattern, pattern))
    }

    private fun readSearchCounts(sql: String, args: Array<String>): SearchStatistics {
        var total = 0L
        val senders = mutableListOf<SenderSearchCount>()
        val cursor = db.rawQuery(sql, args)
        cursor.use {
            while (it.moveToNext()) {
                val outgoing = it.getInt(0) != 0
                val rawName = it.getString(1) ?: ""
                val count = it.getLong(2)
                total += count
                val senderName = if (outgoing) "Вы" else displayIncoming(rawName)
                senders.add(SenderSearchCount(sender = senderName, count = count))
            }
        }
        val grouped = senders.groupBy { it.sender }.map { (sender, rows) ->
            SenderSearchCount(sender, rows.sumOf { it.count })
        }.sortedByDescending { it.count }
        return SearchStatistics(total = total, senders = grouped)
    }

    private fun tokenizeFts(query: String): String {
        val matcher = Pattern.compile("[\\p{L}\\p{N}_]+").matcher(query)
        val tokens = mutableListOf<String>()
        while (matcher.find()) {
            val token = matcher.group().replace("\"", "\"\"")
            tokens.add("\"$token\"*")
        }
        return tokens.joinToString(" AND ")
    }

    fun galleryFirstPage(filter: String): List<MediaItem> =
        firstGalleryPages.computeIfAbsent(filter) { media(it, count = GALLERY_PAGE_SIZE, resolveAttachments = false) }

    fun cachedGalleryFirstPage(filter: String): List<MediaItem>? = firstGalleryPages[filter]

    internal fun cachedGalleryIndex(filter: String): GalleryIndex? = galleryIndexes[filter]

    internal fun galleryIndex(filter: String): GalleryIndex = galleryIndexes.computeIfAbsent(filter) { category ->
        val sql = "SELECT m.seq, $CALENDAR_DAY FROM messages m WHERE ${mediaCondition(category)} ORDER BY m.seq DESC"
        db.rawQuery(sql, null).use { rows ->
            val sequences = LongArray(rows.count)
            val dates = IntArray(sequences.size)
            val firstByDay = TreeMap<LocalDate, Int>()
            val parsedDates = HashMap<String, LocalDate?>()
            while (rows.moveToNext()) {
                val position = rows.position
                sequences[position] = rows.getLong(0)
                val date = rows.getString(1)?.let { key ->
                    parsedDates.getOrPut(key) { runCatching { LocalDate.parse(key) }.getOrNull() }
                }
                dates[position] = date?.toEpochDay()?.toInt() ?: GalleryIndex.NO_DAY
                if (date != null) firstByDay.putIfAbsent(date, position)
            }
            GalleryIndex(sequences, dates, firstByDay)
        }
    }

    internal fun galleryWindow(filter: String, newest: Long, oldest: Long): List<MediaItem> = queryMedia(
        "SELECT $MEDIA_COLUMNS FROM messages m WHERE ${mediaCondition(filter)} AND m.seq BETWEEN ? AND ? ORDER BY m.seq DESC",
        arrayOf(oldest.toString(), newest.toString()), resolveAttachments = false, includeLinks = filter == "link"
    )

    internal suspend fun <T : Any> readGalleryPreview(
        mediaPath: String,
        thumbnailPath: String,
        read: suspend (String) -> T?
    ): T? {
        for (relative in listOf(thumbnailPath, mediaPath).distinct()) {
            val path = cachedMediaPath(relative)
                ?: externalStorageDocument(normalizeMediaPath(relative))
                ?: resolveMedia(relative)
            if (path.isBlank()) continue
            val preview = read(path) ?: continue
            mediaPaths.put(relative, path)
            return preview
        }
        return null
    }

    fun resolveGalleryItem(item: MediaItem): MediaItem = item.copy(
        mediaPath = resolveMedia(item.mediaPath),
        thumbnailPath = resolveMedia(item.thumbnailPath)
    )

    fun media(filter: String, beforeSequence: Long = -1, count: Int = 100, resolveAttachments: Boolean = true): List<MediaItem> {
        val condition = mediaCondition(filter)
        val sql = if (beforeSequence >= 0) {
            "SELECT $MEDIA_COLUMNS FROM messages m WHERE $condition AND m.seq < ? ORDER BY m.seq DESC LIMIT ?;"
        } else {
            "SELECT $MEDIA_COLUMNS FROM messages m WHERE $condition ORDER BY m.seq DESC LIMIT ?;"
        }
        val args = if (beforeSequence >= 0) arrayOf(beforeSequence.toString(), count.toString()) else arrayOf(count.toString())
        return queryMedia(sql, args, resolveAttachments, includeLinks = filter == "link")
    }

    fun countMedia(filter: String): Int {
        val condition = mediaCondition(filter)
        val cursor = db.rawQuery("SELECT COUNT(*) FROM messages m WHERE $condition;", null)
        cursor.use {
            if (it.moveToFirst()) return it.getInt(0)
        }
        return 0
    }

    fun viewerPage(sequence: Long, older: Boolean, filter: String, pinned: Boolean, count: Int = 12): List<MessageItem> {
        if (pinned) {
            val candidates = rawPinnedMessages.asSequence()
                .filterNot { it.isAlbumContinuation }
                .flatMap { (it.albumItems ?: listOf(it)).asSequence() }
                .filter {
                    when (filter) {
                        "visual" -> it.mediaType == "photo" || it.mediaType == "video_file"
                        "round" -> it.mediaType == "video_message"
                        else -> it.mediaType == filter
                    }
                }
                .filter { if (older) it.sequence < sequence else it.sequence > sequence }
                .toList()
            return if (older) candidates.takeLast(count).asReversed() else candidates.take(count)
        }
        val comparison = if (older) "<" else ">"
        val order = if (older) "DESC" else "ASC"
        return queryMedia(
            "SELECT $MEDIA_COLUMNS FROM messages m WHERE (${mediaCondition(filter)}) AND m.seq $comparison ? ORDER BY m.seq $order LIMIT ?",
            arrayOf(sequence.toString(), count.toString()),
            resolveAttachments = false
        ).map { it.asMessage() }
    }

    internal fun viewerAlbum(albumId: String): List<MessageItem> = queryMedia(
        "SELECT $MEDIA_COLUMNS FROM messages m WHERE m.album_id=? AND ${mediaCondition("visual")} ORDER BY m.seq",
        arrayOf(albumId), resolveAttachments = false
    ).map { it.asMessage() }

    fun playbackAround(centerSequence: Long, eachSide: Int = 50): List<MediaItem> {
        val condition = "(m.media_type IN ('voice_message','audio_file') OR ${mediaCondition("round")})"
        val newerSql = "SELECT $MEDIA_COLUMNS FROM messages m WHERE $condition AND m.seq >= ? ORDER BY m.seq ASC LIMIT ?;"
        val olderSql = "SELECT $MEDIA_COLUMNS FROM messages m WHERE $condition AND m.seq < ? ORDER BY m.seq DESC LIMIT ?;"

        val newer = queryMedia(newerSql, arrayOf(centerSequence.toString(), eachSide.toString()))
        val older = queryMedia(olderSql, arrayOf(centerSequence.toString(), eachSide.toString()))

        val combined = (older.reversed() + newer).sortedBy { it.sequence }
        return combined
    }

    fun pinnedMessageItems(resolveAttachments: Boolean = true): List<MessageItem> =
        if (resolveAttachments) rawPinnedMessages.map(::resolveAttachments) else rawPinnedMessages

    private val pinnedRowsCache = lazy {
        rawPinnedMessages.filterNot { it.isAlbumContinuation }
            .sortedWith(compareBy<MessageItem> { it.date }.thenBy { it.sequence })
    }

    internal fun pinnedRows(): List<MessageItem> = pinnedRowsCache.value

    internal fun cachedPinnedRows(): List<MessageItem>? =
        if (pinnedRowsCache.isInitialized()) pinnedRowsCache.value else null

    private val rawPinnedMessages: List<MessageItem> by lazy {
        val sql = """
            WITH targets AS (
                SELECT DISTINCT target.seq, target.album_id,
                    (COALESCE(${mediaCondition("round", "target")}, 0) OR
                     COALESCE(${mediaCondition("animation", "target")}, 0)) AS standalone
                FROM messages pin JOIN messages target ON target.tg_id = pin.pinned_target
                WHERE pin.action = 'pin_message' AND pin.pinned_target > 0
            ), pinned AS (
                SELECT seq FROM targets
                UNION
                SELECT a.seq FROM targets t JOIN messages a ON a.album_id = t.album_id
                WHERE t.album_id <> '' AND NOT t.standalone
            )
            SELECT $MESSAGE_COLUMNS
            FROM pinned JOIN messages m ON m.seq = pinned.seq
            LEFT JOIN messages r ON r.tg_id = m.reply_to
            ORDER BY m.seq
        """.trimIndent()
        val list = queryMessages(sql, null, resolveAttachments = false).toMutableList()
        normalizeMessages(list)
        list
    }

    private fun queryMessages(sql: String, args: Array<String>?, resolveAttachments: Boolean): List<MessageItem> {
        val list = mutableListOf<MessageItem>()
        val cursor = db.rawQuery(sql, args)
        cursor.use {
            while (it.moveToNext()) {
                list.add(mapMessage(it, resolveAttachments))
            }
        }
        return list
    }

    private fun queryMedia(
        sql: String, args: Array<String>, resolveAttachments: Boolean = true, includeLinks: Boolean = false
    ): List<MediaItem> {
        val list = mutableListOf<MediaItem>()
        val cursor = db.rawQuery(sql, args)
        cursor.use {
            while (it.moveToNext()) {
                val mediaPath = it.getString(3) ?: ""
                val thumbPath = it.getString(4) ?: ""
                val messageText = it.getString(14).orEmpty()
                list.add(
                    MediaItem(
                        sequence = it.getLong(0),
                        telegramId = it.getLong(1),
                        dateText = it.getString(2) ?: "",
                        mediaPath = if (resolveAttachments) resolveMedia(mediaPath) else mediaPath,
                        thumbnailPath = if (resolveAttachments) resolveMedia(thumbPath) else thumbPath,
                        fileName = it.getString(5) ?: "",
                        mimeType = it.getString(6) ?: "",
                        mediaType = archiveMediaKind(it.getString(7).orEmpty(), it.getString(6).orEmpty(), mediaPath),
                        duration = it.getInt(8),
                        fileSize = it.getLong(9),
                        mediaWidth = it.getInt(10),
                        mediaHeight = it.getInt(11),
                        fromName = it.getString(12) ?: "",
                        outgoing = it.getInt(13) != 0,
                        links = if (includeLinks) decodeLinks(messageText, it.getString(15).orEmpty()) else emptyList(),
                        text = messageText
                    )
                )
            }
        }
        return list
    }

    private fun mapMessage(c: Cursor, resolveAttachments: Boolean): MessageItem {
        val outgoing = c.getInt(9) != 0
        val replyOutgoing = c.getInt(30) != 0
        val mediaPath = c.getString(14) ?: ""
        val thumbPath = c.getString(15) ?: ""
        val replyMediaPath = c.getString(32) ?: ""
        val replyThumbPath = c.getString(33) ?: ""
        val rawService = c.getString(22) ?: ""
        val effectiveService = if (rawService.isNotBlank() && customDisplayName.isNotBlank() && meta.name.isNotBlank()) {
            rawService.replace(meta.name, effectiveName)
        } else rawService

        val rawText = c.getString(10) ?: ""
        val rawLinks = c.getString(23) ?: ""

        return MessageItem(
            sequence = c.getLong(0),
            telegramId = c.getLong(1),
            kind = c.getString(2) ?: "message",
            action = c.getString(3) ?: "",
            actor = c.getString(4) ?: "",
            dateText = c.getString(5) ?: "",
            dateUnix = c.getLong(6),
            fromName = c.getString(7) ?: "",
            fromId = c.getString(8) ?: "",
            outgoing = outgoing,
            text = rawText,
            replyTo = c.getLong(11),
            forwardedFrom = c.getString(12) ?: "",
            forwardedFromId = c.getString(13) ?: "",
            mediaPath = if (resolveAttachments) resolveMedia(mediaPath) else mediaPath,
            thumbnailPath = if (resolveAttachments) resolveMedia(thumbPath) else thumbPath,
            fileName = c.getString(16) ?: "",
            mimeType = c.getString(17) ?: "",
            mediaType = archiveMediaKind(c.getString(18).orEmpty(), c.getString(17).orEmpty(), mediaPath),
            duration = c.getInt(19),
            fileSize = c.getLong(20),
            reactions = c.getString(21) ?: "",
            serviceText = effectiveService,
            links = decodeLinks(rawText, rawLinks),
            mediaWidth = c.getInt(24),
            mediaHeight = c.getInt(25),
            albumId = c.getString(26) ?: "",
            pinnedTarget = c.getLong(27),
            replySender = if (replyOutgoing) "Вы" else displayIncoming(c.getString(28) ?: ""),
            replyText = c.getString(29) ?: "",
            replyOutgoing = replyOutgoing,
            replyMediaType = archiveMediaKind(c.getString(31).orEmpty(), "", replyMediaPath),
            replyMediaPath = if (resolveAttachments) resolveMedia(replyMediaPath) else replyMediaPath,
            replyThumbnailPath = if (resolveAttachments) resolveMedia(replyThumbPath) else replyThumbPath,
            displaySender = if (outgoing) "Вы" else displayIncoming(c.getString(7) ?: "")
        )
    }

    fun resolveAttachments(message: MessageItem): MessageItem = message.copy(
        mediaPath = resolveMedia(message.mediaPath),
        thumbnailPath = resolveMedia(message.thumbnailPath),
        replyMediaPath = resolveMedia(message.replyMediaPath),
        replyThumbnailPath = resolveMedia(message.replyThumbnailPath),
        albumItems = message.albumItems?.map(::resolveAttachments)
    )

    fun cachedAttachments(message: MessageItem): MessageItem? {
        val media = cachedMediaPath(message.mediaPath) ?: return null
        val thumbnail = cachedMediaPath(message.thumbnailPath) ?: return null
        val replyMedia = cachedMediaPath(message.replyMediaPath) ?: return null
        val replyThumbnail = cachedMediaPath(message.replyThumbnailPath) ?: return null
        val album = message.albumItems?.map { cachedAttachments(it) ?: return null }
        return message.copy(mediaPath = media, thumbnailPath = thumbnail,
            replyMediaPath = replyMedia, replyThumbnailPath = replyThumbnail, albumItems = album)
    }

    private fun decodeLinks(text: String, encoded: String): List<LinkItem> {
        if (encoded.isBlank()) return ArchiveLinks.visible(text, emptyList())
        val list = mutableListOf<LinkItem>()
        for (line in encoded.split('\n')) {
            val parts = line.split(',', limit = 3)
            if (parts.size != 3) continue
            val start = parts[0].toIntOrNull() ?: continue
            val length = parts[1].toIntOrNull() ?: continue
            if (start !in text.indices || length !in 1..(text.length - start)) continue
            try {
                val url = String(Base64.getDecoder().decode(parts[2]), StandardCharsets.UTF_8)
                val label = text.substring(start, start + length)
                list.add(LinkItem(start, length, label, url))
            } catch (_: Exception) {}
        }
        return ArchiveLinks.visible(text, list)
    }

    private fun normalizeMessages(messages: MutableList<MessageItem>, precedingDay: java.time.LocalDate? = null) {
        var previousDate = precedingDay
        for (i in messages.indices) {
            val msg = messages[i]
            val date = msg.date
            val day = date.toLocalDate()
            msg.dayHeader = if (day != previousDate) TelegramDate.formatDay(date) else ""
            previousDate = day
            msg.isAlbumContinuation = false
            msg.albumItems = null
        }

        var start = 0
        while (start < messages.size) {
            val first = messages[start]
            if (first.albumId.isBlank() || !first.canJoinAlbum()) {
                start++
                continue
            }
            var end = start + 1
            while (end < messages.size && messages[end].albumId == first.albumId && messages[end].canJoinAlbum()) {
                end++
            }
            if (end - start > 1) {
                val items = mutableListOf<MessageItem>()
                for (k in start until end) {
                    items.add(messages[k].copy(albumItems = null, isAlbumContinuation = false))
                    if (k > start) messages[k].isAlbumContinuation = true
                }
                first.albumItems = items
            }
            start = end
        }
    }

    private fun MessageItem.canJoinAlbum(): Boolean = mediaType != "video_message" && mediaType != "animation"

    private fun cachedMediaPath(relativePath: String): String? {
        if (relativePath.isBlank()) return ""
        return mediaPaths.get(relativePath) ?: if ((missingMediaPaths.get(relativePath) ?: 0) > SystemClock.uptimeMillis()) "" else null
    }

    private fun resolveMedia(relativePath: String): String {
        cachedMediaPath(relativePath)?.let { return it }
        val resolved = resolveUncachedMedia(relativePath)
        if (resolved.isNotEmpty()) mediaPaths.put(relativePath, resolved)
        else missingMediaPaths.put(relativePath, SystemClock.uptimeMillis() + 15_000L)
        return resolved
    }

    private fun normalizeMediaPath(relativePath: String): String? {
        val normalized = relativePath.replace('\\', '/').removePrefix("./")
        return normalized.takeUnless { path ->
            path.split('/').any { it.isBlank() || it == "." || it == ".." || ':' in it }
        }
    }

    private fun externalStorageDocument(normalized: String?): String? {
        val tree = treeUri?.takeIf { it.authority == "com.android.externalstorage.documents" } ?: return null
        if (normalized == null) return null
        return runCatching {
            val document = DocumentsContract.getTreeDocumentId(tree)
            val separator = if (document.endsWith(':')) "" else "/"
            DocumentsContract.buildDocumentUriUsingTree(tree, document + separator + normalized).toString()
        }.getOrNull()
    }

    private fun resolveUncachedMedia(relativePath: String): String {
        val normalized = normalizeMediaPath(relativePath) ?: return ""
        if (treeUri == null) {
            return runCatching {
                val root = exportRoot.canonicalFile
                val file = File(root, normalized).canonicalFile
                if (file.path.startsWith(root.path + File.separator) && file.isFile) file.absolutePath else ""
            }.getOrDefault("")
        }
        val resolver = context?.contentResolver ?: return ""
        return runCatching {
            externalStorageDocument(normalized)?.let { path ->
                val exists = resolver.query(Uri.parse(path), arrayOf(Document.COLUMN_DOCUMENT_ID), null, null, null)
                    ?.use { it.moveToFirst() } == true
                return if (exists) path else ""
            }
            var document = DocumentsContract.getTreeDocumentId(treeUri)
            for (name in normalized.split('/')) {
                val children = folderContents.computeIfAbsent(document) { parent ->
                    val childrenUri = DocumentsContract.buildChildDocumentsUriUsingTree(treeUri, parent)
                    resolver.query(childrenUri, arrayOf(Document.COLUMN_DISPLAY_NAME, Document.COLUMN_DOCUMENT_ID), null, null, null)
                        ?.use { cursor ->
                            buildMap { while (cursor.moveToNext()) put(cursor.getString(0), cursor.getString(1)) }
                        }.orEmpty()
                }
                document = children[name] ?: return ""
            }
            DocumentsContract.buildDocumentUriUsingTree(treeUri, document).toString()
        }.getOrDefault("")
    }

    private fun displayIncoming(original: String): String {
        val isPersonal = meta.type.equals("personal_chat", ignoreCase = true)
        if (isPersonal) return effectiveName
        return if (original.isBlank()) effectiveName else original
    }

    private fun mediaCondition(filter: String, alias: String = "m"): String {
        val path = "COALESCE($alias.media_path, '')"
        val mime = "COALESCE($alias.mime_type, '')"
        val normalized = "'/' || replace(lower($path), char(92), '/')"
        val circles = "(COALESCE($alias.media_type IN ('video_message','round_video','round_video_message','round_video_messages','video_note'), 0) " +
            "OR instr($normalized, '/round_video_messages/') > 0 OR instr($normalized, '/video_notes/') > 0 " +
            "OR instr($normalized, '/round_videos/') > 0)"
        val videos = "((m.media_type IN ('video_file','video') OR (COALESCE(m.media_type, '')='' AND $mime LIKE 'video/%')) AND NOT $circles)"
        val animations = "(COALESCE($alias.media_type IN ('animation','gif'), 0) OR $mime='image/gif' OR $path LIKE '%.gif')"
        return when (filter.lowercase()) {
            "visual" -> "((m.media_type='photo' OR $videos) AND NOT $animations)"
            "video" -> "($videos AND NOT $animations)"
            "animation" -> "$animations AND NOT $circles"
            "round" -> circles
            "voice" -> "m.media_type='voice_message'"
            "audio" -> "m.media_type='audio_file'"
            "sticker" -> "m.media_type='sticker'"
            "link" -> "(m.links<>'' OR m.text LIKE '%t.me/%' OR m.text LIKE '%telegram.me/%')"
            "file" -> "m.media_path<>'' AND m.media_type NOT IN ('photo','voice_message','audio_file','sticker')" +
                " AND NOT $circles AND NOT $videos AND NOT $animations"
            else -> "m.media_type='photo'"
        }
    }
}
