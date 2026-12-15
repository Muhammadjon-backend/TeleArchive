package com.telearchive.app.data.database

import android.content.Context
import android.util.AtomicFile
import androidx.compose.runtime.mutableStateListOf
import com.telearchive.app.model.ArchiveEntry
import org.json.JSONArray
import org.json.JSONObject
import java.io.File

class AppSettingsStore(context: Context) {

    private val settingsFile = File(context.filesDir, "settings.json")
    private val settings = AtomicFile(settingsFile)
    val dataDir = File(context.filesDir, "archives").apply { mkdirs() }

    var theme: String = "Dark"
    var interfaceScale: Float = 1.0f
    var mediaColumns: Int = 3
    var roundMediaColumns: Int = 2
    var activeArchivePath: String = ""
    var isSavedMessagesTabActive: Boolean = false
    val archives: MutableList<ArchiveEntry> = mutableStateListOf()

    init {
        load()
    }

    @Synchronized
    fun load() {
        if (!settingsFile.exists()) return
        try {
            val jsonStr = settings.readFully().toString(Charsets.UTF_8)
            val obj = JSONObject(jsonStr)
            theme = obj.optString("theme", "Dark")
            interfaceScale = obj.optDouble("interfaceScale", 1.0).toFloat()
            mediaColumns = obj.optInt("mediaColumns", 3)
            roundMediaColumns = obj.optInt("roundMediaColumns", 2)
            activeArchivePath = obj.optString("activeArchivePath", "")
            isSavedMessagesTabActive = obj.optBoolean("isSavedMessagesTabActive", false)

            archives.clear()
            val arr = obj.optJSONArray("archives") ?: JSONArray()
            for (i in 0 until arr.length()) {
                val item = arr.getJSONObject(i)
                archives.add(
                    ArchiveEntry(
                        jsonPath = item.optString("jsonPath", ""),
                        databasePath = item.optString("databasePath", ""),
                        chatName = item.optString("chatName", ""),
                        chatType = item.optString("chatType", ""),
                        displayName = item.optString("displayName", ""),
                        lastSequence = item.optLong("lastSequence", 0L),
                        messageCount = item.optLong("messageCount", 0L),
                        readingSequence = item.optLong("readingSequence", -1L),
                        indexRevision = item.optLong("indexRevision", 0L)
                    )
                )
            }
        } catch (_: Exception) {}
    }

    @Synchronized
    fun save() {
        try {
            val obj = JSONObject().apply {
                put("theme", theme)
                put("interfaceScale", interfaceScale.toDouble())
                put("mediaColumns", mediaColumns)
                put("roundMediaColumns", roundMediaColumns)
                put("activeArchivePath", activeArchivePath)
                put("isSavedMessagesTabActive", isSavedMessagesTabActive)

                val arr = JSONArray()
                for (entry in archives) {
                    arr.put(JSONObject().apply {
                        put("jsonPath", entry.jsonPath)
                        put("databasePath", entry.databasePath)
                        put("chatName", entry.chatName)
                        put("chatType", entry.chatType)
                        put("displayName", entry.displayName)
                        put("lastSequence", entry.lastSequence)
                        put("messageCount", entry.messageCount)
                        put("readingSequence", entry.readingSequence)
                        put("indexRevision", entry.indexRevision)
                    })
                }
                put("archives", arr)
            }
            val output = settings.startWrite()
            try {
                output.write(obj.toString().toByteArray(Charsets.UTF_8))
                settings.finishWrite(output)
            } catch (error: Exception) {
                settings.failWrite(output)
                throw error
            }
        } catch (_: Exception) {}
    }

    fun databaseFileFor(jsonPath: String): File {
        val hash = sha256Hex(jsonPath)
        val name = hash.take(16)
        return File(dataDir, "$name.db")
    }

    private fun sha256Hex(input: String): String {
        val md = java.security.MessageDigest.getInstance("SHA-256")
        val bytes = md.digest(input.toByteArray(Charsets.UTF_8))
        return bytes.joinToString("") { "%02x".format(it) }
    }
}
