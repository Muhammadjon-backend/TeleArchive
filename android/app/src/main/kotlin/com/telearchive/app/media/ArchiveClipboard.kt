package com.telearchive.app.media

import android.content.ClipData
import android.content.ClipboardManager
import android.content.Context
import android.net.Uri
import android.os.Build
import android.webkit.MimeTypeMap
import android.widget.Toast
import androidx.core.content.FileProvider
import com.telearchive.app.model.MessageItem
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.withContext
import java.io.File
import java.io.IOException
import java.util.UUID

class ArchiveClipboardProvider : FileProvider()

internal fun copyArchiveText(context: Context, text: String) {
    putClip(context, ClipData.newPlainText("Сообщение", text))
}

internal suspend fun copyArchiveAttachment(context: Context, message: MessageItem) {
    val original = message.mediaPath
    val path = original.ifBlank {
        message.thumbnailPath.takeIf { message.mediaType == "photo" || message.mediaType == "sticker" }.orEmpty()
    }
    if (path.isBlank()) throw IOException("Attachment is missing")

    val uri = withContext(Dispatchers.IO) {
        val source = Uri.parse(path)
        val root = File(context.cacheDir, "clipboard")
        val now = System.currentTimeMillis()
        root.listFiles()?.filter { now - it.lastModified() > 24 * 60 * 60 * 1000L }?.forEach { it.deleteRecursively() }
        val folder = File(root, UUID.randomUUID().toString())
        if (!folder.mkdirs()) throw IOException("Unable to create clipboard directory")
        try {
            val resolver = context.contentResolver
            val mime = when {
                source.scheme == "content" -> resolver.getType(source).orEmpty()
                original.isNotBlank() -> message.mimeType
                else -> ""
            }
            val sourceName = source.lastPathSegment.orEmpty().substringAfterLast('/')
            val name = message.fileName.takeIf { original.isNotBlank() && it.isNotBlank() }.orEmpty()
                .ifBlank { sourceName }.substringAfterLast('/').substringAfterLast('\\')
                .takeIf { it.isNotBlank() && it != "." && it != ".." && '\u0000' !in it } ?: "attachment"
            val extension = MimeTypeMap.getSingleton().getExtensionFromMimeType(mime)
            val destination = File(folder, if ('.' !in name && extension != null) "$name.$extension" else name)
            val input = when (source.scheme) {
                "content", "file" -> resolver.openInputStream(source)
                else -> File(path).inputStream()
            } ?: throw IOException("Unable to open attachment")
            input.use { stream ->
                destination.outputStream().use { output ->
                    val buffer = ByteArray(64 * 1024)
                    while (true) {
                        ensureActive()
                        val read = stream.read(buffer)
                        if (read < 0) break
                        output.write(buffer, 0, read)
                    }
                }
            }
            FileProvider.getUriForFile(context, "${context.packageName}.clipboard", destination)
        } catch (error: Exception) {
            folder.deleteRecursively()
            throw error
        }
    }
    putClip(context, ClipData.newUri(context.contentResolver, "Вложение", uri))
}

private fun putClip(context: Context, clip: ClipData) {
    context.getSystemService(ClipboardManager::class.java).setPrimaryClip(clip)
    if (Build.VERSION.SDK_INT < Build.VERSION_CODES.TIRAMISU) {
        Toast.makeText(context, "Скопировано", Toast.LENGTH_SHORT).show()
    }
}
