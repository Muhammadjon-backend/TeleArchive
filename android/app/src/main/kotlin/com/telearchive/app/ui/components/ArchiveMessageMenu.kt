package com.telearchive.app.ui.components

import android.widget.Toast
import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.ChatBubbleOutline
import androidx.compose.material.icons.filled.ContentCopy
import androidx.compose.material.icons.filled.Download
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.ui.Modifier
import androidx.compose.ui.input.pointer.PointerEventPass
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.semantics.onLongClick
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.LocalLifecycleOwner
import androidx.lifecycle.lifecycleScope
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.media.copyArchiveAttachment
import com.telearchive.app.media.copyArchiveText
import com.telearchive.app.model.MessageItem
import com.telearchive.app.ui.theme.LocalTelegramColors
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

@Composable
internal fun Modifier.archiveMessageLongPress(open: () -> Unit): Modifier {
    val onOpen = rememberUpdatedState(open)
    return semantics {
        onLongClick(label = "Действия с сообщением") { onOpen.value(); true }
    }.pointerInput(Unit) {
        // Observe the hold before nested controls consume the tap. A drag belongs to the list or the control.
        awaitEachGesture {
            val down = awaitFirstDown(requireUnconsumed = false, pass = PointerEventPass.Initial)
            val releasedOrMoved = withTimeoutOrNull(viewConfiguration.longPressTimeoutMillis) {
                while (true) {
                    val event = awaitPointerEvent(PointerEventPass.Initial)
                    val change = event.changes.firstOrNull { it.id == down.id }
                    if (change == null || !change.pressed || event.changes.count { it.pressed } > 1 ||
                        (change.position - down.position).getDistance() > viewConfiguration.touchSlop) break
                }
                true
            }
            if (releasedOrMoved == null) {
                onOpen.value()
                do {
                    val event = awaitPointerEvent(PointerEventPass.Initial)
                    event.changes.forEach { it.consume() }
                } while (event.changes.any { it.pressed })
            }
        }
    }
}

@Composable
internal fun ArchiveMessageMenu(
    expanded: Boolean,
    onDismiss: () -> Unit,
    message: MessageItem,
    repository: ArchiveRepository? = null,
    resolved: MessageItem? = null,
    onJump: (Long) -> Unit,
    onSave: (() -> Unit)? = null
) {
    val colors = LocalTelegramColors.current
    val context = LocalContext.current
    val scope = LocalLifecycleOwner.current.lifecycleScope
    val copyText = message.text.ifBlank { message.serviceText }.ifBlank { message.links.joinToString("\n") { it.url } }
    val attachment = message.mediaPath.isNotBlank() ||
        ((message.mediaType == "photo" || message.mediaType == "sticker") && message.thumbnailPath.isNotBlank())

    DropdownMenu(expanded = expanded, onDismissRequest = onDismiss, shape = RoundedCornerShape(20.dp),
        containerColor = colors.surface2) {
        DropdownMenuItem(
            text = { Text("Показать в чате") },
            leadingIcon = { Icon(Icons.Default.ChatBubbleOutline, null, tint = colors.accentStrong) },
            onClick = { onDismiss(); onJump(message.sequence) }
        )
        if (copyText.isNotBlank()) {
            DropdownMenuItem(
                text = { Text("Скопировать сообщение") },
                leadingIcon = { Icon(Icons.Default.ContentCopy, null, tint = colors.accentStrong) },
                onClick = { onDismiss(); copyArchiveText(context, copyText) }
            )
        }
        if (attachment) {
            val label = when (message.mediaType) {
                "photo" -> "Скопировать фото"
                "video_file", "video_message" -> "Скопировать видео"
                "voice_message", "audio_file" -> "Скопировать аудио"
                "animation" -> "Скопировать GIF"
                else -> "Скопировать файл"
            }
            DropdownMenuItem(
                text = { Text(label) },
                leadingIcon = { Icon(Icons.Default.ContentCopy, null, tint = colors.accentStrong) },
                onClick = {
                    onDismiss()
                    scope.launch {
                        try {
                            val item = resolved ?: withContext(Dispatchers.IO) { repository?.resolveAttachments(message) }
                            if (item == null) throw java.io.IOException("Attachment is missing")
                            copyArchiveAttachment(context, item)
                        } catch (cancelled: CancellationException) {
                            throw cancelled
                        } catch (_: Exception) {
                            Toast.makeText(context, "Файл недоступен для копирования", Toast.LENGTH_SHORT).show()
                        }
                    }
                }
            )
        }
        if (onSave != null) {
            DropdownMenuItem(
                text = { Text("Сохранить") },
                leadingIcon = { Icon(Icons.Default.Download, null, tint = colors.accentStrong) },
                onClick = { onDismiss(); onSave() }
            )
        }
    }
}
