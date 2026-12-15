package com.telearchive.app.data.database

import android.content.Context
import android.database.Cursor
import android.database.sqlite.SQLiteDatabase
import android.database.sqlite.SQLiteOpenHelper
import android.database.sqlite.SQLiteStatement
import com.telearchive.app.data.parser.RawMessage
import com.telearchive.app.model.ArchiveMeta
import java.io.File

class ArchiveDatabaseHelper(
    context: Context,
    val databaseFile: File
) : SQLiteOpenHelper(context, databaseFile.absolutePath, null, DATABASE_VERSION) {

    companion object {
        const val DATABASE_VERSION = 5

        const val TABLE_META = "meta"
        const val TABLE_MESSAGES = "messages"
        const val TABLE_FTS = "messages_fts"

        const val INSERT_SQL = """
            INSERT INTO messages (
                seq, tg_id, kind, action, actor, date_text, date_unix, from_name, from_id, outgoing,
                text, reply_to, forwarded_from, forwarded_from_id, media_path, thumb_path, file_name,
                mime_type, media_type, duration, file_size, reactions, service_text, links, media_width, media_height,
                album_id, pinned_target
            ) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?);
        """
    }

    override fun onConfigure(db: SQLiteDatabase) {
        super.onConfigure(db)
        try {
            db.rawQuery("PRAGMA journal_mode=DELETE", null)?.close()
            db.rawQuery("PRAGMA synchronous=NORMAL", null)?.close()
            db.rawQuery("PRAGMA temp_store=MEMORY", null)?.close()
        } catch (_: Exception) {}
    }

    override fun onCreate(db: SQLiteDatabase) {
        db.execSQL("CREATE TABLE $TABLE_META (key TEXT PRIMARY KEY, value TEXT NOT NULL);")
        db.execSQL("""
            CREATE TABLE $TABLE_MESSAGES (
                seq INTEGER PRIMARY KEY,
                tg_id INTEGER NOT NULL,
                kind TEXT,
                action TEXT,
                actor TEXT,
                date_text TEXT,
                date_unix INTEGER,
                from_name TEXT,
                from_id TEXT,
                outgoing INTEGER NOT NULL,
                text TEXT,
                reply_to INTEGER,
                forwarded_from TEXT,
                forwarded_from_id TEXT,
                media_path TEXT,
                thumb_path TEXT,
                file_name TEXT,
                mime_type TEXT,
                media_type TEXT,
                duration INTEGER,
                file_size INTEGER,
                reactions TEXT,
                service_text TEXT,
                links TEXT,
                media_width INTEGER,
                media_height INTEGER,
                album_id TEXT,
                pinned_target INTEGER
            );
        """.trimIndent())
    }

    override fun onUpgrade(db: SQLiteDatabase, oldVersion: Int, newVersion: Int) {
        // Archives are re-indexed if schema version changes
    }

    fun compileInsertStatement(db: SQLiteDatabase): SQLiteStatement {
        return db.compileStatement(INSERT_SQL)
    }

    fun bindAndExecuteInsert(
        statement: SQLiteStatement,
        seq: Long,
        msg: RawMessage,
        outgoing: Boolean
    ) {
        statement.clearBindings()
        statement.bindLong(1, seq)
        statement.bindLong(2, msg.id)
        statement.bindString(3, msg.type)
        statement.bindString(4, msg.action)
        statement.bindString(5, msg.actor)
        statement.bindString(6, msg.date)
        statement.bindLong(7, msg.dateUnix)
        statement.bindString(8, msg.from)
        statement.bindString(9, msg.fromId)
        statement.bindLong(10, if (outgoing) 1L else 0L)
        statement.bindString(11, msg.text)
        statement.bindLong(12, msg.replyToMessageId)
        statement.bindString(13, msg.forwardedFrom)
        statement.bindString(14, msg.forwardedFromId)
        statement.bindString(15, msg.mediaPath)
        statement.bindString(16, msg.thumbPath)
        statement.bindString(17, msg.fileName)
        statement.bindString(18, msg.mimeType)
        statement.bindString(19, msg.mediaType)
        statement.bindLong(20, msg.durationSeconds.toLong())
        statement.bindLong(21, msg.fileSize)
        statement.bindString(22, msg.reactions)
        statement.bindString(23, msg.serviceText)
        statement.bindString(24, msg.encodedLinks)
        statement.bindLong(25, msg.width.toLong())
        statement.bindLong(26, msg.height.toLong())
        statement.bindString(27, msg.albumId)
        statement.bindLong(28, msg.pinnedTarget)
        statement.executeInsert()
    }

    fun createIndicesAndFts(db: SQLiteDatabase): Boolean {
        db.execSQL("CREATE UNIQUE INDEX IF NOT EXISTS idx_messages_tgid ON messages(tg_id);")
        db.execSQL("CREATE INDEX IF NOT EXISTS idx_messages_date ON messages(date_unix);")
        db.execSQL("CREATE INDEX IF NOT EXISTS idx_messages_media ON messages(media_type, seq DESC);")
        db.execSQL("CREATE INDEX IF NOT EXISTS idx_messages_album ON messages(album_id, seq);")
        db.execSQL("CREATE INDEX IF NOT EXISTS idx_messages_pins ON messages(action, pinned_target);")

        var hasFts = false
        try {
            db.execSQL("CREATE VIRTUAL TABLE IF NOT EXISTS messages_fts USING fts5(text, from_name, content='messages', content_rowid='seq');")
            db.execSQL("INSERT INTO messages_fts(rowid, text, from_name) SELECT seq, text, from_name FROM messages;")
            hasFts = true
        } catch (_: Exception) {
            try { db.execSQL("DROP TABLE IF EXISTS messages_fts;") } catch (_: Exception) {}
            try {
                db.execSQL("CREATE VIRTUAL TABLE IF NOT EXISTS messages_fts USING fts4(text, from_name);")
                db.execSQL("INSERT INTO messages_fts(docid, text, from_name) SELECT seq, text, from_name FROM messages;")
                hasFts = true
            } catch (_: Exception) {
                try { db.execSQL("DROP TABLE IF EXISTS messages_fts;") } catch (_: Exception) {}
            }
        }
        return hasFts
    }

    fun setMeta(db: SQLiteDatabase, key: String, value: String) {
        val stmt = db.compileStatement("INSERT OR REPLACE INTO meta(key, value) VALUES(?,?);")
        stmt.bindString(1, key)
        stmt.bindString(2, value)
        stmt.execute()
        stmt.close()
    }

    fun readMeta(db: SQLiteDatabase): ArchiveMeta {
        val map = mutableMapOf<String, String>()
        val cursor: Cursor = db.rawQuery("SELECT key, value FROM meta;", null)
        cursor.use {
            while (it.moveToNext()) {
                map[it.getString(0)] = it.getString(1)
            }
        }
        val count = map["message_count"]?.toLongOrNull() ?: 0L
        return ArchiveMeta(
            name = map["name"] ?: "Чат",
            type = map["type"] ?: "personal_chat",
            chatId = map["chat_id"]?.toLongOrNull() ?: 0L,
            messageCount = count,
            firstSequence = if (count > 0) 0L else -1L,
            lastSequence = if (count > 0) count - 1L else -1L,
            firstDate = map["first_date"] ?: "",
            lastDate = map["last_date"] ?: "",
            hasFts = map["fts"] == "1"
        )
    }
}
