package com.telearchive.app.ui.screens.chat

import androidx.compose.foundation.background
import androidx.compose.foundation.gestures.scrollBy
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.derivedStateOf
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.produceState
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.runtime.snapshotFlow
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.media.MediaPlaybackManager
import com.telearchive.app.media.PlaybackState
import com.telearchive.app.model.MessageItem
import com.telearchive.app.ui.components.ArchivePlaybackBar
import com.telearchive.app.ui.components.MessageBubble
import com.telearchive.app.ui.components.archiveMessageAttachments
import com.telearchive.app.ui.components.withoutAttachments
import com.telearchive.app.ui.theme.LocalTelegramColors
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.filterNotNull
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.time.LocalDateTime
import java.time.temporal.ChronoUnit
import kotlin.math.abs

private val inactivePinPlayback = PlaybackState()

@Composable
internal fun PinnedMessagesScreen(
    repository: ArchiveRepository,
    manager: MediaPlaybackManager,
    onBack: () -> Unit,
    onJump: (Long) -> Unit,
    onMedia: (MessageItem) -> Unit,
    onAudio: (MessageItem, Float?) -> Unit,
    anchor: MessageItem? = null
) {
    val colors = LocalTelegramColors.current
    val scope = rememberCoroutineScope()
    val playback by manager.state.collectAsState()
    val pins by produceState(repository.cachedPinnedRows(), repository) {
        if (value == null) value = withContext(Dispatchers.IO) { repository.pinnedRows() }
    }
    Column(Modifier.fillMaxSize().background(colors.chatBackground)) {
        Row(Modifier.fillMaxWidth().heightIn(min = 60.dp).padding(horizontal = 8.dp, vertical = 6.dp),
            horizontalArrangement = Arrangement.spacedBy(7.dp), verticalAlignment = Alignment.CenterVertically) {
            IconButton(onClick = onBack, modifier = Modifier.background(colors.surface, CircleShape)) {
                Icon(Icons.AutoMirrored.Filled.ArrowBack, "Назад", tint = colors.text)
            }
            Box(Modifier.weight(1f).heightIn(min = 48.dp).background(colors.surface, RoundedCornerShape(20.dp))
                .padding(horizontal = 14.dp), contentAlignment = Alignment.CenterStart) {
                Text("Закреплённые сообщения", style = MaterialTheme.typography.titleMedium, color = colors.text)
            }
        }
        ArchivePlaybackBar(manager)
        val messages = pins
        if (messages.isNullOrEmpty()) {
            Box(Modifier.fillMaxSize(), contentAlignment = Alignment.Center) {
                if (messages == null) CircularProgressIndicator(Modifier.size(24.dp), strokeWidth = 2.dp)
                else Text("В архиве нет закреплённых сообщений", color = colors.textMuted)
            }
        } else {
            val target = remember(messages, anchor) { nearestPinnedIndex(messages, anchor) }
            val listState = key(target) { rememberLazyListState(initialFirstVisibleItemIndex = target) }
            var highlight by remember(target) { mutableStateOf(true) }
            LaunchedEffect(listState, target) {
                val distance = snapshotFlow {
                    val layout = listState.layoutInfo
                    val row = layout.visibleItemsInfo.firstOrNull { it.index == target } ?: return@snapshotFlow null
                    val center = (layout.viewportStartOffset + layout.viewportEndOffset) / 2f
                    row.offset + row.size / 2f - center
                }.filterNotNull().first()
                listState.scrollBy(distance)
                delay(1050)
                highlight = false
            }
            LazyColumn(
                state = listState,
                modifier = Modifier.fillMaxSize(),
                contentPadding = PaddingValues(vertical = 8.dp),
                verticalArrangement = Arrangement.spacedBy(7.dp)
            ) {
                items(messages, key = { it.sequence }, contentType = { it.mediaType }) { raw ->
                    val attachments by archiveMessageAttachments(repository, raw)
                    val item = attachments ?: remember(raw) { raw.withoutAttachments() }
                    val rowPlayback by remember(raw.sequence) {
                        derivedStateOf { if (playback.activeSequence == raw.sequence) playback else inactivePinPlayback }
                    }
                    MessageBubble(
                        message = item,
                        playbackState = rowPlayback,
                        activeVideo = -1L,
                        expandRound = false,
                        highlighted = highlight && raw.sequence == messages[target].sequence,
                        resolvingAttachments = attachments == null,
                        actionMessage = raw,
                        repository = repository,
                        onJump = onJump,
                        onReplyClick = { telegramId ->
                            scope.launch {
                                val sequence = withContext(Dispatchers.IO) { repository.sequenceForTelegramId(telegramId) }
                                if (sequence >= 0) onJump(sequence)
                            }
                        },
                        onOpenMedia = onMedia,
                        onToggleVoice = { onAudio(it, null) },
                        onSeekVoice = { message, fraction -> onAudio(message, fraction) },
                        onToggleVideo = onMedia,
                        onVideoAnchor = { _, _ -> }
                    )
                }
            }
        }
    }
}

internal fun nearestPinnedIndex(messages: List<MessageItem>, anchor: MessageItem?): Int {
    if (anchor == null) return messages.lastIndex.coerceAtLeast(0)
    val dated = messages.indices.filter { messages[it].date != LocalDateTime.MIN }
    if (anchor.date == LocalDateTime.MIN || dated.isEmpty()) {
        return messages.indices.minByOrNull { abs(messages[it].sequence - anchor.sequence) } ?: 0
    }
    return dated.minWith(compareBy<Int> { abs(ChronoUnit.SECONDS.between(anchor.date, messages[it].date)) }
        .thenBy { abs(messages[it].sequence - anchor.sequence) })
}
