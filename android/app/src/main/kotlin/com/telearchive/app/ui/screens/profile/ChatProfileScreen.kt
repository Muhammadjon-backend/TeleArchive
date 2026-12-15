package com.telearchive.app.ui.screens.profile

import androidx.compose.foundation.ExperimentalFoundationApi
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.selection.selectable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.grid.*
import androidx.compose.foundation.lazy.layout.LazyLayoutCacheWindow
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.AudioFile
import androidx.compose.material.icons.filled.Description
import androidx.compose.material.icons.filled.MoreVert
import androidx.compose.material.icons.filled.PlayCircle
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.media.MediaPlaybackManager
import com.telearchive.app.media.PlaybackState
import com.telearchive.app.model.MediaItem
import com.telearchive.app.model.MessageItem
import com.telearchive.app.ui.components.ArchiveLinkCard
import com.telearchive.app.ui.components.ArchiveMessageMenu
import com.telearchive.app.ui.components.ArchivePlaybackBar
import com.telearchive.app.ui.components.InlineAnimation
import com.telearchive.app.ui.components.VoiceWaveformView
import com.telearchive.app.ui.components.archiveGalleryBitmap
import com.telearchive.app.ui.components.archiveMessageAttachments
import com.telearchive.app.ui.components.archiveMessageLongPress
import com.telearchive.app.ui.components.durationText
import com.telearchive.app.ui.components.withoutAttachments
import com.telearchive.app.ui.theme.LocalTelegramColors
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

private val tabs = listOf(
    "visual" to "Медиа", "round" to "Кружки", "voice" to "Голосовые", "animation" to "GIF",
    "audio" to "Музыка", "file" to "Файлы", "link" to "Ссылки", "sticker" to "Стикеры"
)
private val mediaFilters = listOf("visual" to "Все", "photo" to "Фото", "video" to "Видео")
private val inactiveProfilePlayback = PlaybackState()

@OptIn(ExperimentalFoundationApi::class)
@Composable
internal fun ChatProfileScreen(
    repository: ArchiveRepository,
    manager: MediaPlaybackManager,
    title: String,
    messageCount: Long,
    initialColumns: Int,
    onColumnsChanged: (Int) -> Unit,
    onRename: (String) -> Unit,
    onClose: () -> Unit,
    onOpenMedia: (MessageItem) -> Unit,
    onAudio: (MessageItem, Float?) -> Unit,
    onJumpToMessage: (Long) -> Unit,
    visible: Boolean = true,
    initialRoundColumns: Int = 2,
    onRoundColumnsChanged: (Int) -> Unit = {},
    onOpenPhoto: ((MessageItem) -> Unit)? = null
) {
    val colors = LocalTelegramColors.current
    val scope = rememberCoroutineScope()
    var tab by remember { mutableIntStateOf(0) }
    var visualFilter by remember { mutableStateOf("visual") }
    var columns by remember { mutableIntStateOf(initialColumns.coerceIn(2, 6)) }
    var roundColumns by remember { mutableIntStateOf(initialRoundColumns.coerceIn(2, 6)) }
    var editing by remember { mutableStateOf(false) }
    var options by remember { mutableStateOf(false) }
    val category = if (tab == 0) visualFilter else tabs[tab].first
    val list = category == "voice" || category == "audio" || category == "file" || category == "link"
    val gridStates = remember(repository) { mutableMapOf<String, LazyGridState>() }
    val grid = remember(repository, category) {
        gridStates.getOrPut(category) {
            if (list) LazyGridState()
            else LazyGridState(LazyLayoutCacheWindow(aheadFraction = 1.05f, behindFraction = .45f))
        }
    }
    val gridColumns = if (list) 1 else if (category == "round") roundColumns else columns
    val playback by manager.state.collectAsState()

    fun resize(next: Int, focus: Offset? = null) {
        if (next == gridColumns || next !in 2..6) return
        preserveGalleryFocus(grid, gridColumns, next, focus)
        if (category == "round") {
            roundColumns = next
            onRoundColumnsChanged(next)
        } else {
            columns = next
            onColumnsChanged(next)
        }
    }
    LaunchedEffect(repository) {
        delay(180)
        withContext(Dispatchers.IO) {
            for (filter in listOf("round", "voice")) repository.galleryFirstPage(filter)
        }
    }

    fun open(item: MediaItem) {
        if (item.mediaType == "photo" && onOpenPhoto != null && (item.mediaPath.isNotBlank() || item.thumbnailPath.isNotBlank())) {
            onOpenPhoto(item.asMessage())
            return
        }
        scope.launch {
            val resolved = withContext(Dispatchers.IO) { repository.resolveGalleryItem(item).asMessage() }
            onOpenMedia(resolved)
        }
    }

    Column(Modifier.fillMaxSize().background(colors.window)) {
        Row(
            Modifier.fillMaxWidth().heightIn(min = 84.dp).padding(horizontal = 8.dp, vertical = 6.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            IconButton(onClick = onClose, modifier = Modifier.background(colors.surface, CircleShape)) {
                Icon(Icons.AutoMirrored.Filled.ArrowBack, "Назад", tint = colors.text)
            }
            Row(Modifier.weight(1f).padding(horizontal = 7.dp)
                .background(colors.surface, RoundedCornerShape(26.dp)).padding(9.dp),
                verticalAlignment = Alignment.CenterVertically) {
                Box(Modifier.size(43.dp).background(colors.surfaceHover, RoundedCornerShape(15.dp)), contentAlignment = Alignment.Center) {
                    Text(title.trim().take(2).uppercase(), style = MaterialTheme.typography.titleMedium,
                        fontWeight = FontWeight.Bold, color = colors.accentStrong)
                }
                Column(Modifier.weight(1f).padding(start = 10.dp)) {
                    Text(title, style = MaterialTheme.typography.titleMedium, color = colors.text,
                        maxLines = 1, overflow = TextOverflow.Ellipsis)
                    Text("$messageCount сообщений", style = MaterialTheme.typography.bodySmall, color = colors.textMuted)
                }
            }
            Box {
                IconButton(onClick = { options = true }, modifier = Modifier.background(colors.surface, CircleShape)) {
                    Icon(Icons.Default.MoreVert, "Действия профиля", tint = colors.text)
                }
                DropdownMenu(expanded = options, onDismissRequest = { options = false }) {
                    DropdownMenuItem(text = { Text("Переименовать архив") }, onClick = { options = false; editing = true })
                    if (!list) {
                        DropdownMenuItem(
                            text = { Text("Увеличить миниатюры") }, enabled = gridColumns > 2,
                            onClick = { options = false; resize(gridColumns - 1) }
                        )
                        DropdownMenuItem(
                            text = { Text("Уменьшить миниатюры") }, enabled = gridColumns < 6,
                            onClick = { options = false; resize(gridColumns + 1) }
                        )
                    }
                }
            }
        }
        Row(Modifier.fillMaxWidth().padding(horizontal = 9.dp, vertical = 3.dp)
            .clip(RoundedCornerShape(22.dp)).background(colors.surface)
            .horizontalScroll(rememberScrollState()).padding(horizontal = 4.dp, vertical = 3.dp),
            horizontalArrangement = Arrangement.spacedBy(3.dp)) {
            tabs.forEachIndexed { index, (_, name) ->
                val selected = index == tab
                Box(Modifier.heightIn(min = 42.dp).clip(RoundedCornerShape(18.dp))
                    .background(if (selected) colors.surfaceHover else Color.Transparent)
                    .selectable(selected, role = Role.Tab, onClick = { tab = index }).padding(horizontal = 14.dp),
                    contentAlignment = Alignment.Center) {
                    Text(name, style = MaterialTheme.typography.labelLarge,
                        color = if (selected) colors.accentStrong else colors.textMuted)
                }
            }
        }
        if (tab == 0) {
            Row(Modifier.fillMaxWidth().padding(horizontal = 12.dp, vertical = 2.dp), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                for ((filter, label) in mediaFilters) {
                    FilterChip(selected = category == filter, onClick = { visualFilter = filter }, label = { Text(label) })
                }
            }
        }
        ArchivePlaybackBar(manager)

        key(repository, category) {
            ArchiveGallery(repository, category, grid, gridColumns, list, visible, ::resize) { item, animate ->
                if (category == "voice") {
                    val voiceState by remember(item.sequence) {
                        derivedStateOf { if (playback.activeSequence == item.sequence) playback else inactiveProfilePlayback }
                    }
                    VoiceArchiveRow(repository, item, voiceState, onAudio, onJumpToMessage)
                } else if (list) {
                    ProfileFileRow(repository, item, tabs[tab].second, { open(item) }, onJumpToMessage)
                } else {
                    ProfileMediaTile(repository, item, animate, onOpen = { open(item) }, onJump = onJumpToMessage)
                }
            }
        }
    }
    if (editing) {
        var name by remember { mutableStateOf(title) }
        AlertDialog(
            onDismissRequest = { editing = false },
            title = { Text("Название архива") },
            text = { OutlinedTextField(name, { name = it }, singleLine = true) },
            confirmButton = { TextButton(onClick = { onRename(name); editing = false }) { Text("Сохранить") } },
            dismissButton = { TextButton(onClick = { editing = false }) { Text("Отмена") } }
        )
    }
}

@Composable
private fun VoiceArchiveRow(
    repository: ArchiveRepository,
    media: MediaItem,
    playback: PlaybackState,
    onAudio: (MessageItem, Float?) -> Unit,
    onJump: (Long) -> Unit
) {
    val colors = LocalTelegramColors.current
    val raw = remember(media) { media.asMessage() }
    val resolved by archiveMessageAttachments(repository, raw)
    val message = resolved ?: remember(raw) { raw.withoutAttachments() }
    var menu by remember { mutableStateOf(false) }
    Surface(color = colors.surface, shape = RoundedCornerShape(14.dp)) {
        Column(
            Modifier.fillMaxWidth().archiveMessageLongPress { menu = true }
                .padding(horizontal = 12.dp, vertical = 5.dp)
        ) {
            VoiceWaveformView(message, playback, { onAudio(message, null) }, { onAudio(message, it) },
                loadingAttachment = resolved == null)
            Text(media.dateText.replace('T', ' ').take(16), color = colors.textMuted, style = MaterialTheme.typography.labelSmall)
            ArchiveMessageMenu(menu, { menu = false }, raw, repository, resolved, onJump)
        }
    }
}

@Composable
private fun ProfileFileRow(repository: ArchiveRepository, media: MediaItem, title: String, onOpen: () -> Unit, onJump: (Long) -> Unit) {
    val colors = LocalTelegramColors.current
    var menu by remember { mutableStateOf(false) }
    val raw = remember(media) { media.asMessage() }
    Surface(color = colors.surface, shape = RoundedCornerShape(14.dp)) {
        Box(Modifier.archiveMessageLongPress { menu = true }) {
            if (media.links.isNotEmpty()) {
                Column(Modifier.fillMaxWidth().padding(4.dp)) {
                    for (link in media.links) ArchiveLinkCard(link)
                }
            } else {
                ListItem(
                    headlineContent = { Text(media.fileName.ifBlank { title }, maxLines = 2, overflow = TextOverflow.Ellipsis) },
                    supportingContent = {
                        val date = media.dateText.replace('T', ' ').take(16)
                        Text(if (media.duration > 0) durationText(media.duration.toLong()) + "  ·  " + date else date)
                    },
                    leadingContent = {
                        Icon(if (media.mediaType == "audio_file") Icons.Default.AudioFile else Icons.Default.Description,
                            null, tint = colors.accentStrong)
                    },
                    colors = ListItemDefaults.colors(containerColor = colors.surface),
                    modifier = Modifier.clickable(onClick = onOpen)
                )
            }
            ArchiveMessageMenu(menu, { menu = false }, raw, repository, onJump = onJump)
        }
    }
}

@Composable
private fun ProfileMediaTile(repository: ArchiveRepository, item: MediaItem, animate: Boolean, onOpen: () -> Unit, onJump: (Long) -> Unit) {
    val colors = LocalTelegramColors.current
    val raw = remember(item) { item.asMessage() }
    val bitmap by archiveGalleryBitmap(repository, item.mediaPath, item.thumbnailPath)
    val round = item.mediaType == "video_message"
    val video = round || item.mediaType == "video_file"
    var menu by remember { mutableStateOf(false) }
    Box(
        Modifier.aspectRatio(1f).padding(if (round) 4.dp else 0.dp)
            .clip(if (round) CircleShape else RoundedCornerShape(8.dp)).background(colors.surface2)
            .archiveMessageLongPress { menu = true }.clickable(onClick = onOpen)
    ) {
        val animation = if (animate && item.mediaType == "animation") archiveMessageAttachments(repository, raw).value else null
        if (animation != null) {
            InlineAnimation(animation, true, { onOpen() }, Modifier.fillMaxSize())
        } else {
            bitmap?.let { cached ->
                Image(remember(cached) { cached.asImageBitmap() }, if (video) "Видео" else "Изображение",
                    Modifier.fillMaxSize(), contentScale = ContentScale.Crop)
            }
        }
        if (video) {
            Icon(Icons.Default.PlayCircle, null, tint = Color.White,
                modifier = Modifier.align(Alignment.Center).size(39.dp))
            if (item.duration > 0) {
                Text(durationText(item.duration.toLong()), color = Color.White, style = MaterialTheme.typography.labelSmall,
                    modifier = Modifier.align(Alignment.BottomCenter).padding(bottom = if (round) 12.dp else 5.dp)
                        .background(Color.Black.copy(alpha = .64f), RoundedCornerShape(5.dp)).padding(horizontal = 5.dp, vertical = 2.dp))
            }
        }
        ArchiveMessageMenu(menu, { menu = false }, raw, repository, onJump = onJump)
    }
}
