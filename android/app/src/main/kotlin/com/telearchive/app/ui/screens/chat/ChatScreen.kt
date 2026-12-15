package com.telearchive.app.ui.screens.chat

import androidx.activity.compose.ReportDrawnWhen
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.core.tween
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.ExperimentalFoundationApi
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.lazy.layout.LazyLayoutCacheWindow
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.CalendarMonth
import androidx.compose.material.icons.automirrored.filled.List
import androidx.compose.material.icons.filled.Menu
import androidx.compose.material.icons.filled.PushPin
import androidx.compose.material.icons.filled.Search
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.derivedStateOf
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateSetOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.setValue
import androidx.compose.runtime.snapshotFlow
import androidx.compose.runtime.withFrameNanos
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.zIndex
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LocalLifecycleOwner
import androidx.lifecycle.compose.currentStateAsState
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.data.repository.InitialChatPage
import com.telearchive.app.media.MediaPlaybackManager
import com.telearchive.app.media.PlaybackState
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.TelegramDate
import com.telearchive.app.model.isChatVideo
import com.telearchive.app.ui.components.ArchivePlaybackBar
import com.telearchive.app.ui.components.ArchivePreviewImage
import com.telearchive.app.ui.components.ChatVideoLayer
import com.telearchive.app.ui.components.InlineVideoAnchor
import com.telearchive.app.ui.components.MessageBubble
import com.telearchive.app.ui.components.PrefetchChatAttachments
import com.telearchive.app.ui.components.archiveMessageAttachments
import com.telearchive.app.ui.components.hasAttachments
import com.telearchive.app.ui.components.videoBounds
import com.telearchive.app.ui.components.withoutAttachments
import com.telearchive.app.ui.theme.LocalTelegramColors
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Deferred
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.time.LocalDate
import java.time.LocalDateTime
import kotlin.math.abs
import kotlin.math.roundToInt

@OptIn(ExperimentalMaterial3Api::class, ExperimentalCoroutinesApi::class, ExperimentalFoundationApi::class)
@Composable
fun ChatScreen(
    repository: ArchiveRepository,
    playbackManager: MediaPlaybackManager,
    title: String,
    messageCount: Long,
    showAuthorNames: Boolean,
    allowInlinePlayback: Boolean,
    initialSequence: Long,
    firstPage: Deferred<InitialChatPage>? = null,
    onFirstChatLayout: () -> Unit = {},
    onReadingPosition: (MessageItem) -> Unit,
    onOpenDrawer: () -> Unit,
    onOpenSearch: () -> Unit,
    onOpenCalendar: (LocalDate?) -> Unit,
    onOpenProfile: () -> Unit,
    onOpenPinned: (MessageItem?) -> Unit = {},
    onOpenMedia: (MessageItem) -> Unit,
    onExpandVideo: (Long, Long) -> Unit,
    targetSequence: Long? = null,
    onTargetSequenceConsumed: () -> Unit = {},
    modifier: Modifier = Modifier
) {
    val colors = LocalTelegramColors.current
    val scope = rememberCoroutineScope()
    val prefetched = remember(repository) {
        firstPage?.takeIf { it.isCompleted && !it.isCancelled }?.getCompleted()
    }
    var messages by remember { mutableStateOf(prefetched?.messages.orEmpty()) }
    val rows by remember { derivedStateOf { messages.filterNot { it.isAlbumContinuation } } }
    val cacheWindow = remember { LazyLayoutCacheWindow(aheadFraction = .65f, behindFraction = .35f) }
    val listState = rememberLazyListState(cacheWindow, initialFirstVisibleItemIndex = prefetched?.messages?.readingRowIndex(initialSequence) ?: 0)
    var initialPin by remember { mutableStateOf(prefetched?.pinned) }
    var pinnedRows by remember(repository) { mutableStateOf(repository.cachedPinnedRows()) }
    var scrollingPin by remember(repository) { mutableStateOf<MessageItem?>(null) }
    var pinJump by remember(repository) { mutableStateOf<Pair<Int, MessageItem>?>(null) }
    var highlight by remember { mutableStateOf(-1L) }
    var jumpJob by remember { mutableStateOf<Job?>(null) }
    var jumpPending by remember { mutableStateOf(false) }
    var pageGeneration by remember { mutableStateOf(0) }
    var queueJob by remember { mutableStateOf<Job?>(null) }
    var ready by remember { mutableStateOf(prefetched != null) }
    var reportedLayout by remember { mutableStateOf(false) }
    var mediaReady by remember { mutableStateOf(false) }
    var rootBounds by remember { mutableStateOf(Rect.Zero) }
    var viewportBounds by remember { mutableStateOf(Rect.Zero) }
    var inlineAnchor by remember { mutableStateOf<InlineVideoAnchor?>(null) }
    val dismissedVideos = remember { mutableStateSetOf<Long>() }

    val playbackState by playbackManager.state.collectAsState()
    val currentReadingCallback by rememberUpdatedState(onReadingPosition)
    val currentMessageCount by rememberUpdatedState(messageCount)
    val lifecycle by LocalLifecycleOwner.current.lifecycle.currentStateAsState()
    val canPreview = mediaReady && allowInlinePlayback && lifecycle.isAtLeast(Lifecycle.State.RESUMED)
    val activeVideo by remember {
        derivedStateOf { playbackState.activeSequence.takeIf { playbackState.mediaType.isChatVideo() && !playbackState.isEnded } ?: -1L }
    }
    val expandedRound by remember {
        derivedStateOf {
            activeVideo.takeIf { playbackState.mediaType == "video_message" && !playbackState.preferFloatingRound } ?: -1L
        }
    }
    val previewBlocked by remember {
        derivedStateOf { playbackState.activeSequence >= 0L && !playbackState.isPreview && !playbackState.isEnded }
    }
    val excludePreviewSequence by remember {
        derivedStateOf { if (playbackState.isPreview) -1L else playbackState.activeSequence }
    }

    ReportDrawnWhen { ready && (messages.isEmpty() || listState.layoutInfo.visibleItemsInfo.isNotEmpty()) }

    LaunchedEffect(repository) {
        if (prefetched == null) {
            val page = firstPage?.await() ?: withContext(Dispatchers.IO) {
                repository.initialChatPage(initialSequence)
            }
            messages = page.messages
            initialPin = page.pinned
            if (messages.isNotEmpty()) listState.requestScrollToItem(messages.readingRowIndex(initialSequence))
            ready = true
        }
        // Let the first chat frame finish before launching attachment lookups and decoders.
        withFrameNanos { }
        withFrameNanos { }
        mediaReady = true
    }
    LaunchedEffect(repository, mediaReady) {
        if (mediaReady && pinnedRows == null) pinnedRows = withContext(Dispatchers.IO) { repository.pinnedRows() }
    }

    fun toggleMedia(item: MessageItem, seek: Float? = null) {
        if (playbackManager.state.value.activeSequence == item.sequence) {
            if (seek == null) playbackManager.togglePlayPause() else playbackManager.seekToFraction(seek)
            return
        }
        if (item.mediaPath.isBlank()) return
        queueJob?.cancel()
        playbackManager.play(item, startFraction = seek)
        queueJob = scope.launch {
            val queue = withContext(Dispatchers.IO) { repository.playbackAround(item.sequence, 20) }
            playbackManager.attachQueue(item.sequence, queue)
        }
    }

    fun toggleVideo(item: MessageItem) {
        if (item.mediaType == "video_file") {
            onOpenMedia(item)
            return
        }
        if (item.mediaPath.isBlank()) return
        dismissedVideos.remove(item.sequence)
        queueJob?.cancel()
        if (playbackManager.state.value.activeSequence == item.sequence) playbackManager.togglePlayPause()
        else playbackManager.play(item)
    }

    LaunchedEffect(listState, repository) {
        snapshotFlow {
            if (!mediaReady || jumpPending || rows.isEmpty()) return@snapshotFlow null
            val info = listState.layoutInfo
            if (info.totalItemsCount != rows.size) return@snapshotFlow null
            val layout = info.visibleItemsInfo
            val first = layout.firstOrNull()?.index ?: return@snapshotFlow null
            val last = layout.last().index
            val oldest = messages.first().sequence
            val newest = messages.last().sequence
            val before = first
            val after = rows.lastIndex - last
            val needOlder = before < 42 && oldest > 0
            val needNewer = after < 42 && newest < currentMessageCount - 1
            when {
                needOlder && (!needNewer || before <= after) -> ChatPageRequest(oldest, true, pageGeneration)
                needNewer -> ChatPageRequest(newest, false, pageGeneration)
                else -> null
            }
        }.collect { request ->
            if (request == null) return@collect
            val added = withContext(Dispatchers.IO) {
                if (request.older) repository.before(request.boundary, 84, resolveAttachments = false)
                else repository.after(request.boundary, 84, resolveAttachments = false)
            }
            if (added.isEmpty() || jumpPending || request.generation != pageGeneration) return@collect
            val current = messages
            val edge = if (request.older) current.firstOrNull() else current.lastOrNull()
            if (edge?.sequence != request.boundary) return@collect
            val merged = if (request.older) repository.joinChatPages(added, current) else repository.joinChatPages(current, added)
            val visible = listState.layoutInfo.visibleItemsInfo.mapNotNull { it.key as? Long }
            messages = merged.trimChatWindow(request.older, visible.firstOrNull(), visible.lastOrNull())
            // The list holds the visible message's stable key and offset through small page changes.
        }
    }

    LaunchedEffect(listState, repository) {
        snapshotFlow {
            if (ready && !jumpPending && !listState.isScrollInProgress) {
                val firstKey = listState.layoutInfo.visibleItemsInfo.firstOrNull()?.key as? Long
                rows.firstOrNull { it.sequence == firstKey }
            } else null
        }.collectLatest { item ->
            if (item != null) {
                delay(180)
                currentReadingCallback(item)
            }
        }
    }

    val visibleDate by remember {
        derivedStateOf {
            val current = rows
            listState.layoutInfo.visibleItemsInfo.firstNotNullOfOrNull { info ->
                val sequence = info.key as? Long ?: return@firstNotNullOfOrNull null
                val item = current.getOrNull(info.index)?.takeIf { it.sequence == sequence }
                    ?: current.firstOrNull { it.sequence == sequence }
                item?.date?.takeUnless { it == LocalDateTime.MIN }
            }
        }
    }
    val visibleAnchor by remember(listState) {
        derivedStateOf {
            val layout = listState.layoutInfo
            val center = (layout.viewportStartOffset + layout.viewportEndOffset) / 2
            val item = layout.visibleItemsInfo.minByOrNull { row ->
                abs(center - center.coerceIn(row.offset, row.offset + row.size))
            } ?: return@derivedStateOf null
            rows.getOrNull(item.index)?.takeIf { it.sequence == item.key }
                ?: rows.firstOrNull { it.sequence == item.key }
        }
    }
    val nearestPin by remember {
        derivedStateOf {
            val pins = pinnedRows
            if (pins == null) initialPin else pins.getOrNull(nearestPinnedIndex(pins, visibleAnchor))
        }
    }
    val pins = pinnedRows
    LaunchedEffect(listState, pins) {
        if (pins.isNullOrEmpty()) return@LaunchedEffect
        val cursor = PinnedMessageCursor(pins)
        var handledJump = -1
        var wasScrolling = false
        snapshotFlow {
            if (jumpPending) return@snapshotFlow null
            val anchor = visibleAnchor ?: return@snapshotFlow null
            val layout = listState.layoutInfo
            val visible = layout.visibleItemsInfo
            val first = visible.firstOrNull { it.offset + it.size > layout.viewportStartOffset }?.key as? Long
                ?: return@snapshotFlow null
            val last = visible.lastOrNull { it.offset < layout.viewportEndOffset }?.key as? Long
                ?: return@snapshotFlow null
            PinViewport(first..last, anchor, listState.isScrollInProgress, pinJump)
        }.collect { viewport ->
            if (viewport != null) {
                val jump = viewport.jump?.takeIf { it.first != handledJump }
                if (jump != null) handledJump = jump.first
                scrollingPin = cursor.update(viewport.range, viewport.anchor, viewport.scrolling || wasScrolling, jump?.second)
                wasScrolling = viewport.scrolling
            } else wasScrolling = false
        }
    }
    var showScrollDate by remember { mutableStateOf(false) }
    LaunchedEffect(listState, allowInlinePlayback) {
        if (!allowInlinePlayback) {
            showScrollDate = false
            return@LaunchedEffect
        }
        snapshotFlow { listState.isScrollInProgress }.collectLatest { scrolling ->
            if (scrolling) showScrollDate = true
            else if (showScrollDate) {
                delay(2800)
                showScrollDate = false
            }
        }
    }

    // Function to jump to a specific sequence
    fun jumpToSequence(seq: Long) {
        if (seq < 0) return
        jumpJob?.cancel()
        val generation = ++pageGeneration
        jumpPending = true
        jumpJob = scope.launch {
            try {
                val windowList = withContext(Dispatchers.IO) { repository.window(seq, 66, 66, resolveAttachments = false) }
                val target = windowList.firstOrNull { it.sequence == seq } ?: return@launch
                val index = windowList.readingRowIndex(seq)
                messages = windowList
                highlight = rows.getOrNull(index)?.sequence ?: seq
                pinJump = generation to target
                listState.requestScrollToItem(index)
            } finally {
                if (generation == pageGeneration) jumpPending = false
            }
        }
    }

    LaunchedEffect(highlight) {
        if (highlight >= 0L) {
            delay(1200)
            highlight = -1
        }
    }

    LaunchedEffect(targetSequence) {
        if (targetSequence != null) {
            jumpToSequence(targetSequence)
            onTargetSequenceConsumed()
        }
    }

    val animatedSequence by remember {
        derivedStateOf {
            val layout = listState.layoutInfo
            val center = (layout.viewportStartOffset + layout.viewportEndOffset) / 2
            layout.visibleItemsInfo.asSequence()
                .filter { info ->
                    val shown = minOf(info.offset + info.size, layout.viewportEndOffset) - maxOf(info.offset, layout.viewportStartOffset)
                    info.size > 0 && shown >= info.size / 2 && rows.getOrNull(info.index)?.mediaType == "animation"
                }
                .minByOrNull { kotlin.math.abs(it.offset + it.size / 2 - center) }
                ?.let { rows.getOrNull(it.index)?.sequence }
        }
    }

    val previewCandidate by remember {
        derivedStateOf {
            if (listState.isScrollInProgress) return@derivedStateOf null
            val layout = listState.layoutInfo
            val center = (layout.viewportStartOffset + layout.viewportEndOffset) / 2
            layout.visibleItemsInfo.asSequence().mapNotNull { info ->
                val visible = minOf(info.offset + info.size, layout.viewportEndOffset) - maxOf(info.offset, layout.viewportStartOffset)
                if (info.size <= 0 || visible * 2 < info.size) return@mapNotNull null
                val message = rows.getOrNull(info.index) ?: return@mapNotNull null
                val video = message.albumItems.orEmpty().firstOrNull { it.mediaType == "video_file" }
                    ?: message.takeIf { it.mediaType == "video_file" }
                    ?: return@mapNotNull null
                if (video.mediaPath.isBlank() || video.sequence in dismissedVideos ||
                    video.sequence == excludePreviewSequence) return@mapNotNull null
                video to abs(info.offset + info.size / 2 - center)
            }.minByOrNull { it.second }?.first
        }
    }
    LaunchedEffect(previewCandidate?.sequence, canPreview, previewBlocked) {
        if (!canPreview || previewBlocked) {
            playbackManager.finishPreview()
            return@LaunchedEffect
        }
        val candidate = previewCandidate
        if (candidate?.sequence == playbackManager.state.value.activeSequence) return@LaunchedEffect
        delay(135)
        if (candidate == null) {
            playbackManager.finishPreview()
        } else {
            val resolved = withContext(Dispatchers.IO) { repository.resolveAttachments(candidate) }
            if (resolved.mediaPath.isNotBlank()) playbackManager.previewVideo(resolved)
            else playbackManager.finishPreview()
        }
    }

    PrefetchChatAttachments(repository, listState, rows, mediaReady && allowInlinePlayback)

    Box(
        modifier = modifier
            .fillMaxSize()
            .onGloballyPositioned { rootBounds = it.videoBounds() }
            .background(colors.chatBackground)
    ) {
        Column(modifier = Modifier.fillMaxSize()) {
            Surface(color = colors.chatBackground) {
                Row(
                    Modifier.fillMaxWidth().heightIn(min = 62.dp).padding(horizontal = 8.dp, vertical = 5.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(6.dp)
                ) {
                    IconButton(onClick = onOpenDrawer, modifier = Modifier.background(colors.surface, RoundedCornerShape(20.dp))) {
                        Icon(Icons.Default.Menu, "Меню архивов", tint = colors.text)
                    }
                    Row(
                        Modifier.weight(1f).clip(RoundedCornerShape(19.dp)).background(colors.surface)
                            .clickable(onClickLabel = "Профиль чата", onClick = onOpenProfile)
                            .padding(horizontal = 8.dp, vertical = 5.dp),
                        verticalAlignment = Alignment.CenterVertically,
                        horizontalArrangement = Arrangement.spacedBy(9.dp)
                    ) {
                        Box(
                            Modifier.size(36.dp).background(colors.surfaceHover, RoundedCornerShape(12.dp)),
                            contentAlignment = Alignment.Center
                        ) {
                            Text(title.trim().take(1).uppercase(), color = colors.accent,
                                fontWeight = FontWeight.Bold, fontSize = 15.sp)
                        }
                        Column(Modifier.weight(1f)) {
                            Text(title, color = colors.text, style = MaterialTheme.typography.titleMedium,
                                maxLines = 1, overflow = TextOverflow.Ellipsis)
                            Text("$messageCount сообщений", color = colors.textMuted, style = MaterialTheme.typography.bodySmall,
                                maxLines = 1, overflow = TextOverflow.Ellipsis)
                        }
                    }
                    Row(Modifier.background(colors.surface, RoundedCornerShape(20.dp))) {
                        IconButton(onClick = onOpenSearch, modifier = Modifier.width(42.dp)) {
                            Icon(Icons.Default.Search, "Поиск", tint = colors.text, modifier = Modifier.size(21.dp))
                        }
                        IconButton(onClick = { onOpenCalendar(visibleDate?.toLocalDate()) }, modifier = Modifier.width(42.dp)) {
                            Icon(Icons.Default.CalendarMonth, "Календарь", tint = colors.text, modifier = Modifier.size(21.dp))
                        }
                    }
                }
            }
            HorizontalDivider(color = colors.line)

            (scrollingPin ?: nearestPin)?.let { pin ->
                val bannerItem = remember(pin) { pin.copy(albumItems = null) }
                val attachment by archiveMessageAttachments(repository, bannerItem, mediaReady)
                val thumbnail = attachment?.thumbnailPath.orEmpty().ifBlank {
                    attachment?.mediaPath.orEmpty().takeIf { pin.mediaType == "photo" }.orEmpty()
                }
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(horizontal = 8.dp, vertical = 4.dp)
                        .clip(RoundedCornerShape(14.dp))
                        .background(colors.surface2)
                        .clickable(onClickLabel = "Перейти к ближайшему закрепу") {
                            if (pinnedRows != null) jumpToSequence(pin.sequence) else {
                                val anchor = visibleAnchor
                                scope.launch {
                                    val pins = withContext(Dispatchers.IO) { repository.pinnedRows() }
                                    jumpToSequence(pins.getOrNull(nearestPinnedIndex(pins, anchor))?.sequence ?: pin.sequence)
                                }
                            }
                        }
                        .padding(horizontal = 9.dp, vertical = 2.dp),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Icon(
                        imageVector = Icons.Default.PushPin,
                        contentDescription = "Закреплено",
                        tint = colors.accentStrong,
                        modifier = Modifier.size(16.dp)
                    )
                    Spacer(modifier = Modifier.width(8.dp))
                    if (pin.thumbnailPath.isNotBlank() || (pin.mediaType == "photo" && pin.mediaPath.isNotBlank())) {
                        Box(Modifier.size(34.dp).clip(RoundedCornerShape(6.dp)).background(colors.surface)) {
                            ArchivePreviewImage(thumbnail, null, Modifier.fillMaxSize(), edgeDp = 48)
                        }
                        Spacer(Modifier.width(8.dp))
                    }
                    Column(modifier = Modifier.weight(1f)) {
                        Text(
                            text = "Закреплённое сообщение",
                            fontSize = 11.sp,
                            fontWeight = FontWeight.Bold,
                            color = colors.accentStrong
                        )
                        Text(
                            text = pin.pinLabel(),
                            fontSize = 12.sp,
                            color = colors.text,
                            maxLines = 1,
                            overflow = TextOverflow.Ellipsis
                        )
                    }
                    IconButton(onClick = { onOpenPinned(if (pinnedRows != null) pin else visibleAnchor) }) {
                        Icon(Icons.AutoMirrored.Filled.List, contentDescription = "Все закреплённые сообщения", tint = colors.accentStrong)
                    }
                }
            }

            ArchivePlaybackBar(playbackManager)

            // Chat Feed LazyColumn
            LazyColumn(
                state = listState,
                modifier = Modifier
                    .weight(1f)
                    .fillMaxWidth()
                    .onGloballyPositioned {
                        viewportBounds = it.videoBounds()
                        if (!reportedLayout && ready && (messages.isEmpty() || listState.layoutInfo.visibleItemsInfo.isNotEmpty())) {
                            reportedLayout = true
                            onFirstChatLayout()
                        }
                    },
                contentPadding = androidx.compose.foundation.layout.PaddingValues(vertical = 8.dp)
            ) {
                itemsIndexed(
                    rows,
                    key = { _, item -> item.sequence },
                    contentType = { _, item -> if (item.isService) "service" else item.mediaType }
                ) { index, item ->
                    val hasAttachments = remember(item) { item.hasAttachments() }
                    val resolved by archiveMessageAttachments(repository, item, mediaReady)
                    val row = resolved ?: if (hasAttachments) remember(item) { item.withoutAttachments() } else item
                    val rowPlayback by remember(item.sequence) {
                        derivedStateOf {
                            if ((item.mediaType == "voice_message" || item.mediaType == "audio_file") &&
                                playbackState.activeSequence == item.sequence) playbackState else idlePlayback
                        }
                    }
                    val previous = rows.getOrNull(index - 1)
                    val next = rows.getOrNull(index + 1)
                    val joinsPrevious = previous?.let { canGroupMessages(it, item) } == true
                    val joinsNext = next?.let { canGroupMessages(item, it) } == true
                    val video = activeVideo.takeIf { it == item.sequence || item.albumItems.orEmpty().any { tile -> tile.sequence == it } } ?: -1L
                    MessageBubble(
                        message = row,
                        resolvingAttachments = resolved == null && hasAttachments,
                        showSender = showAuthorNames && !joinsPrevious,
                        joinsPrevious = joinsPrevious,
                        joinsNext = joinsNext,
                        autoplayAnimation = canPreview && item.sequence == animatedSequence,
                        highlighted = item.sequence == highlight,
                        playbackState = rowPlayback,
                        activeVideo = video,
                        expandRound = expandedRound == item.sequence,
                        actionMessage = item,
                        repository = repository,
                        onJump = ::jumpToSequence,
                        onReplyClick = { telegramId ->
                            scope.launch { jumpToSequence(withContext(Dispatchers.IO) { repository.sequenceForTelegramId(telegramId) }) }
                        },
                        onOpenMedia = onOpenMedia,
                        onToggleVoice = { toggleMedia(it) },
                        onSeekVoice = { message, progress -> toggleMedia(message, progress) },
                        onToggleVideo = ::toggleVideo,
                        onVideoAnchor = { sequence, anchor ->
                            if (anchor != null || inlineAnchor?.sequence == sequence) inlineAnchor = anchor
                        }
                    )
                }
            }
        }

        AnimatedVisibility(
            visible = showScrollDate && visibleDate != null && allowInlinePlayback,
            enter = fadeIn(tween(120)),
            exit = fadeOut(tween(145)),
            modifier = Modifier
                .align(Alignment.TopCenter)
                .offset { IntOffset(0, (viewportBounds.top - rootBounds.top).roundToInt().coerceAtLeast(0) + 7.dp.roundToPx()) }
                .zIndex(2f)
        ) {
            val date = visibleDate ?: return@AnimatedVisibility
            val displayed = TelegramDate.formatDay(date)
            Row(
                modifier = Modifier.heightIn(min = 40.dp)
                    .clip(RoundedCornerShape(22.dp))
                    .background(colors.datePillBackground)
                    .semantics { contentDescription = "Дата переписки $displayed" }
                    .clickable(role = Role.Button, onClickLabel = "Открыть календарь") { onOpenCalendar(date.toLocalDate()) }
                    .padding(horizontal = 13.dp),
                horizontalArrangement = Arrangement.spacedBy(7.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Icon(Icons.Default.CalendarMonth, null, tint = Color.White, modifier = Modifier.size(15.dp))
                Text(
                    text = displayed,
                    color = Color.White,
                    fontSize = 13.sp,
                    fontWeight = FontWeight.Medium
                )
            }
        }

        ChatVideoLayer(
            manager = playbackManager,
            enabled = allowInlinePlayback,
            rootBounds = { rootBounds },
            viewportBounds = { viewportBounds },
            inlineAnchor = { inlineAnchor },
            onDismiss = { sequence ->
                dismissedVideos.add(sequence)
                queueJob?.cancel()
                playbackManager.stop()
            },
            onJump = ::jumpToSequence,
            onExpand = onExpandVideo
        )
    }
}

private val idlePlayback = PlaybackState()
private data class ChatPageRequest(val boundary: Long, val older: Boolean, val generation: Int)
private data class PinViewport(
    val range: LongRange,
    val anchor: MessageItem,
    val scrolling: Boolean,
    val jump: Pair<Int, MessageItem>?
)

private fun List<MessageItem>.readingRowIndex(sequence: Long): Int {
    var index = indexOfFirst { it.sequence == sequence }.takeIf { it >= 0 } ?: lastIndex.coerceAtLeast(0)
    while (index > 0 && this[index].isAlbumContinuation) index--
    return take(index).count { !it.isAlbumContinuation }
}

internal fun List<MessageItem>.trimChatWindow(olderAdded: Boolean, firstVisible: Long?, lastVisible: Long?): List<MessageItem> {
    if (size <= 480 || firstVisible == null || lastVisible == null) return this
    if (olderAdded) {
        var end = maxOf(480, indexOfLast { it.sequence <= lastVisible } + 1)
        while (end < size && this[end].isAlbumContinuation) end++
        return subList(0, end)
    }
    val first = indexOfFirst { it.sequence >= firstVisible }.coerceAtLeast(0)
    var start = minOf(size - 480, first)
    while (start > 0 && this[start].isAlbumContinuation) start--
    return subList(start, size)
}

private fun canGroupMessages(first: MessageItem, next: MessageItem): Boolean =
    !first.isService && !next.isService && next.dayHeader.isBlank() &&
        first.outgoing == next.outgoing && first.fromId == next.fromId && first.fromName == next.fromName &&
        next.dateUnix - first.dateUnix in 0L..180L

private fun MessageItem.pinLabel(): String = text.ifBlank {
    fileName.ifBlank {
        when (mediaType) {
            "photo" -> "Фото"
            "video_file" -> "Видео"
            "video_message" -> "Видеосообщение"
            "voice_message" -> "Голосовое сообщение"
            "animation" -> "GIF"
            else -> "Вложение"
        }
    }
}
