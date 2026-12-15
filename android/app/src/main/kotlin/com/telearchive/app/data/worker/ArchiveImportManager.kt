package com.telearchive.app.data.worker

import android.content.Context
import android.net.Uri
import androidx.documentfile.provider.DocumentFile
import com.telearchive.app.data.database.AppSettingsStore
import com.telearchive.app.data.database.ArchiveDatabaseHelper
import com.telearchive.app.data.parser.TelegramJsonStreamParser
import com.telearchive.app.model.ArchiveEntry
import com.telearchive.app.model.ArchiveMeta
import com.telearchive.app.model.ImportProgress
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import java.io.File
import java.io.InputStream
import java.nio.file.Files
import java.nio.file.StandardCopyOption.ATOMIC_MOVE
import java.nio.file.StandardCopyOption.REPLACE_EXISTING

class ArchiveImportManager(
    private val context: Context,
    private val settingsStore: AppSettingsStore
) {
    private val parser = TelegramJsonStreamParser()
    private val importLock = Mutex()

    internal suspend fun importFromDirectory(
        directory: File,
        savedMessagesOnly: Boolean = false
    ): ArchiveEntry {
        val json = File(directory, "result.json")
        require(json.isFile) { "В выбранной папке нет result.json." }
        return index(json.absolutePath, "${json.length()}:${json.lastModified()}", savedMessagesOnly, {}, json::inputStream)
    }

    suspend fun importFromSafTree(
        treeUri: Uri,
        savedMessagesOnly: Boolean = false,
        onProgress: (ImportProgress) -> Unit = {}
    ): ArchiveEntry = withContext(Dispatchers.IO) {
        val root = DocumentFile.fromTreeUri(context, treeUri)
        val json = root?.findFile("result.json")?.takeIf { it.isFile }
        requireNotNull(json) { "Выберите папку экспорта, в которой находится result.json." }
        val modified = json.lastModified()
        val length = json.length()
        val signature = if (modified > 0 && length > 0) "$length:$modified" else ""
        index(treeUri.toString(), signature, savedMessagesOnly, onProgress) {
            context.contentResolver.openInputStream(json.uri)
                ?: error("Не удалось прочитать result.json.")
        }
    }

    private suspend fun index(
        source: String,
        signature: String,
        savedOnly: Boolean,
        progress: (ImportProgress) -> Unit,
        open: () -> InputStream
    ): ArchiveEntry = withContext(Dispatchers.IO) {
        val coroutine = currentCoroutineContext()
        val indexedSignature = if (signature.isBlank()) "" else "$signature:links2"
        importLock.withLock {
            val database = settingsStore.databaseFileFor(source)
            val prior = synchronized(settingsStore) { settingsStore.archives.firstOrNull { it.jsonPath == source } }
            if (database.isFile && indexedSignature.isNotEmpty()) {
                reusableMeta(database, indexedSignature)?.let { meta ->
                    require(!savedOnly || meta.type == "saved_messages") { "В этом экспорте нет «Избранного»." }
                    progress(ImportProgress(100, "Индекс готов", meta.messageCount))
                    return@withLock register(source, database, meta, prior, prior?.indexRevision ?: 0)
                }
            }

            progress(ImportProgress(2, "Читаем структуру экспорта…", 0))
            val header = open().use(parser::scanHeader)
            require(!savedOnly || header.isSavedMessages) { "В этом экспорте нет «Избранного»." }
            coroutine.ensureActive()
            val staging = File.createTempFile(database.name, ".building", settingsStore.dataDir)
            try {
                progress(ImportProgress(5, "Создаём локальный индекс…", 0))
                var count = 0L
                var firstDate = ""
                var lastDate = ""
                var firstUnix = 0L
                var lastUnix = 0L
                ArchiveDatabaseHelper(context, staging).use { helper ->
                    val db = helper.writableDatabase
                    db.beginTransaction()
                    try {
                        helper.compileInsertStatement(db).use { statement ->
                            open().use { stream ->
                                parser.streamMessages(
                                    inputStream = stream,
                                    header = header,
                                    onProgress = { indexed ->
                                        coroutine.ensureActive()
                                        val percent = (5 + indexed * 80 / 150_000).coerceIn(5, 88).toInt()
                                        progress(ImportProgress(percent, "Обработано сообщений: $indexed", indexed))
                                    },
                                    onMessage = { message ->
                                        if (count == 0L) {
                                            firstDate = message.date
                                            firstUnix = message.dateUnix
                                        }
                                        lastDate = message.date
                                        lastUnix = message.dateUnix
                                        val outgoing = header.isSavedMessages ||
                                            (header.type == "personal_chat" &&
                                                !message.from.equals(header.name, ignoreCase = true) &&
                                                !message.fromId.equals("user${header.id}", ignoreCase = true))
                                        helper.bindAndExecuteInsert(statement, count, message, outgoing)
                                        count++
                                    }
                                )
                            }
                        }
                        coroutine.ensureActive()
                        progress(ImportProgress(90, "Готовим полнотекстовый поиск…", count))
                        val hasFts = helper.createIndicesAndFts(db)
                        mapOf(
                            "name" to header.name, "type" to header.type, "chat_id" to header.id.toString(),
                            "message_count" to count.toString(), "first_date" to firstDate, "last_date" to lastDate,
                            "first_unix" to firstUnix.toString(), "last_unix" to lastUnix.toString(),
                            "fts" to if (hasFts) "1" else "0", "source_signature" to indexedSignature
                        ).forEach { (key, value) -> helper.setMeta(db, key, value) }
                        db.setTransactionSuccessful()
                    } finally {
                        db.endTransaction()
                    }
                }
                coroutine.ensureActive()
                val meta = ArchiveDatabaseHelper(context, staging).use { it.readMeta(it.readableDatabase) }
                Files.move(staging.toPath(), database.toPath(), ATOMIC_MOVE, REPLACE_EXISTING)
                progress(ImportProgress(100, "Архив готов", count))
                register(source, database, meta, prior, System.currentTimeMillis())
            } finally {
                staging.delete()
            }
        }
    }

    private fun reusableMeta(database: File, signature: String): ArchiveMeta? =
        runCatching {
            ArchiveDatabaseHelper(context, database).use { helper ->
                val db = helper.readableDatabase
                db.rawQuery("SELECT value FROM meta WHERE key='source_signature'", null).use { cursor ->
                    if (cursor.moveToFirst() && cursor.getString(0) == signature) helper.readMeta(db) else null
                }
            }
        }.getOrNull()

    private fun register(source: String, database: File, meta: ArchiveMeta, prior: ArchiveEntry?, revision: Long): ArchiveEntry {
        return synchronized(settingsStore) {
            val existing = settingsStore.archives.firstOrNull { it.jsonPath == source } ?: prior
            val entry = ArchiveEntry(
                jsonPath = source,
                databasePath = database.absolutePath,
                chatName = meta.name,
                chatType = meta.type,
                displayName = existing?.displayName.orEmpty(),
                messageCount = meta.messageCount,
                lastSequence = meta.lastSequence,
                readingSequence = (existing?.readingSequence ?: -1).coerceAtMost(meta.lastSequence),
                indexRevision = revision
            )
            val index = settingsStore.archives.indexOfFirst { it.jsonPath == source }
            if (index < 0) settingsStore.archives.add(entry) else settingsStore.archives[index] = entry
            settingsStore.activeArchivePath = source
            settingsStore.isSavedMessagesTabActive = entry.isSavedMessages
            settingsStore.save()
            entry
        }
    }
}
