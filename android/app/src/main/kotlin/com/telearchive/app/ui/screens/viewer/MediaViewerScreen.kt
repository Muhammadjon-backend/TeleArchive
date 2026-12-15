package com.telearchive.app.ui.screens.viewer

import android.view.LayoutInflater
import androidx.annotation.OptIn
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.core.animate
import androidx.compose.animation.core.tween
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.gestures.calculateCentroid
import androidx.compose.foundation.gestures.calculatePan
import androidx.compose.foundation.gestures.calculateZoom
import androidx.compose.foundation.gestures.detectTapGestures
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.Forward5
import androidx.compose.material.icons.filled.MoreVert
import androidx.compose.material.icons.filled.Pause
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material.icons.filled.Replay5
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.clipToBounds
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.input.pointer.PointerEventPass
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.input.pointer.positionChanged
import androidx.compose.ui.input.pointer.util.VelocityTracker
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.layout.onSizeChanged
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.semantics.paneTitle
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.IntSize
import androidx.compose.ui.unit.dp
import androidx.compose.ui.viewinterop.AndroidView
import androidx.media3.common.util.UnstableApi
import androidx.media3.ui.AspectRatioFrameLayout
import androidx.media3.ui.PlayerView
import coil.compose.AsyncImage
import com.telearchive.app.R
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.media.MediaPlaybackManager
import com.telearchive.app.media.nextPlaybackSpeed
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.isChatVideo
import com.telearchive.app.model.isVideoAttachment
import com.telearchive.app.model.toMediaModel
import com.telearchive.app.ui.components.ArchiveMessageMenu
import com.telearchive.app.ui.components.ArchivePreviewImage
import com.telearchive.app.ui.components.RoundVideoFrame
import com.telearchive.app.ui.components.archiveMessageAttachments
import com.telearchive.app.ui.components.chatMediaWidth
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.flow.filterNotNull
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import kotlin.math.abs

private const val VIEWER_PAGE_SIZE = 10
private val viewerChrome = Color(0xE6243040)
private val viewerFadeIn = fadeIn(tween(145))
private val viewerFadeOut = fadeOut(tween(115))

@Composable
internal fun MediaViewerScreen(
    initial: MessageItem,
    repository: ArchiveRepository?,
    pinnedOnly: Boolean,
    onClose: () -> Unit,
    onSave: (MessageItem) -> Unit,
    onJumpToMessage: (Long) -> Unit,
    initialNeedsResolution: Boolean = false
) {
    val context = LocalContext.current
    val scope = rememberCoroutineScope()
    val manager = remember { MediaPlaybackManager(context) }
    DisposableEffect(manager) { onDispose { manager.release() } }

    var pages by remember { mutableStateOf(listOf(initial)) }
    val pager = rememberPagerState { pages.size }
    var selected by remember { mutableLongStateOf(initial.sequence) }
    val current = pages.firstOrNull { it.sequence == selected } ?: initial
    val resolved = resolvedViewerItem(current, repository, initialNeedsResolution || current.sequence != initial.sequence)
    var chromeVisible by remember { mutableStateOf(true) }
    var menuOpen by remember(current.sequence) { mutableStateOf(false) }
    var viewport by remember { mutableStateOf(IntSize.Zero) }
    val motion = remember(current.sequence) { ViewerMotion() }
    val filter = when (initial.mediaType) {
        "photo", "video_file" -> "visual"
        "video_message" -> "round"
        "animation", "sticker" -> initial.mediaType
        else -> null
    }

    LaunchedEffect(pager) {
        snapshotFlow {
            if (pager.isScrollInProgress) null else
                pager.layoutInfo.visiblePagesInfo.firstOrNull { it.index == pager.settledPage }?.key as? Long
        }.filterNotNull().collect { selected = it }
    }

    LaunchedEffect(repository, filter, pinnedOnly, initial.albumId) {
        if (repository == null || filter == null) return@LaunchedEffect
        if (filter == "visual" && initial.albumId.isNotBlank()) {
            val album = withContext(Dispatchers.IO) { repository.viewerAlbum(initial.albumId) }
            val position = album.indexOfFirst { it.sequence == initial.sequence }
            if (position >= 0 && album.size > 1) {
                pages = album.toMutableList().apply { this[position] = initial }
                pager.requestScrollToPage(position)
                return@LaunchedEffect
            }
        }
        suspend fun page(boundary: Long, older: Boolean) = withContext(Dispatchers.IO) {
            repository.viewerPage(boundary, older, filter, pinnedOnly, VIEWER_PAGE_SIZE)
        }
        val older = page(initial.sequence, true)
        val newer = page(initial.sequence, false)
        var olderDone = older.size < VIEWER_PAGE_SIZE
        var newerDone = newer.size < VIEWER_PAGE_SIZE
        pages = newer.asReversed() + initial + older
        if (newer.isNotEmpty()) pager.requestScrollToPage(newer.size)

        snapshotFlow {
            if (pager.isScrollInProgress || pager.layoutInfo.visiblePagesInfo.isEmpty()) return@snapshotFlow null
            val index = pages.indexOfFirst { it.sequence == selected }
            when {
                index < 0 -> null
                index < 3 && !newerDone -> false to pages.first().sequence
                index >= pages.lastIndex - 2 && !olderDone -> true to pages.last().sequence
                else -> null
            }
        }.filterNotNull().collect { (towardOlder, edge) ->
            val added = page(edge, towardOlder)
            if (towardOlder) {
                olderDone = added.size < VIEWER_PAGE_SIZE
                if (added.isNotEmpty()) {
                    val merged = pages + added
                    if (merged.size > 90) newerDone = false
                    pages = merged.takeLast(90)
                }
            } else {
                newerDone = added.size < VIEWER_PAGE_SIZE
                if (added.isNotEmpty()) {
                    val merged = added.asReversed() + pages
                    if (merged.size > 90) olderDone = false
                    pages = merged.take(90)
                }
            }
        }
    }

    LaunchedEffect(resolved?.sequence, resolved?.mediaPath) {
        manager.stop()
        val item = resolved ?: return@LaunchedEffect
        if (item.mediaPath.isBlank() || !item.isViewerVideo()) return@LaunchedEffect
        if (item.mediaType == "animation") manager.previewVideo(item.copy(mediaType = "video_file"))
        else manager.play(item)
    }

    Box(
        Modifier.fillMaxSize().clipToBounds().onSizeChanged { viewport = it }
            .drawBehind {
                val reveal = (abs(motion.dragY) / (size.height * .57f).coerceAtLeast(1f)).coerceIn(0f, 1f)
                drawRect(Color.Black.copy(alpha = 1f - reveal))
            }.semantics { paneTitle = "Просмотр медиа" }
    ) {
        HorizontalPager(
            state = pager,
            key = { pages[it].sequence },
            userScrollEnabled = motion.scale <= 1.01f && motion.dragY == 0f && !motion.dismissing,
            beyondViewportPageCount = 1,
            modifier = Modifier.fillMaxSize()
        ) { index ->
            val item = pages[index]
            val isCurrent = item.sequence == current.sequence
            val needsResolution = initialNeedsResolution || item.sequence != initial.sequence
            val previewRepository = repository.takeIf { needsResolution && item.mediaType == "photo" }
            val attachment = when {
                isCurrent -> resolved
                previewRepository != null -> null
                else -> resolvedViewerItem(item, repository, needsResolution)
            }
            ViewerPage(
                item, attachment, if (isCurrent) motion else null, manager, viewport, previewRepository,
                onTap = { tap, edge ->
                    if (!motion.dismissing && !pager.isScrollInProgress) {
                        val direction = when {
                            motion.scale > 1.01f -> 0
                            tap.x <= edge -> -1
                            tap.x >= viewport.width - edge -> 1
                            else -> 0
                        }
                        val target = pager.settledPage + direction
                        if (direction != 0 && target in pages.indices) {
                            scope.launch { pager.animateScrollToPage(target, animationSpec = tween(205)) }
                        } else {
                            chromeVisible = !chromeVisible
                        }
                    }
                },
                onLongPress = {
                    if (!motion.dismissing && !pager.isScrollInProgress) {
                        chromeVisible = true
                        menuOpen = true
                    }
                },
                onDismissMedia = onClose
            )
        }

        AnimatedVisibility(chromeVisible && abs(motion.dragY) < 0.5f && !motion.dismissing,
            enter = viewerFadeIn, exit = viewerFadeOut, modifier = Modifier.align(Alignment.TopCenter)) {
            Row(
                Modifier.fillMaxWidth().windowInsetsPadding(WindowInsets.safeDrawing.only(WindowInsetsSides.Top))
                    .padding(horizontal = 11.dp, vertical = 7.dp),
                horizontalArrangement = Arrangement.spacedBy(7.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                IconButton(onClick = onClose, modifier = Modifier.background(viewerChrome, CircleShape)) {
                    Icon(Icons.AutoMirrored.Filled.ArrowBack, "Назад", tint = Color.White)
                }
                Column(Modifier.weight(1f).clip(RoundedCornerShape(22.dp)).background(viewerChrome)
                    .clickable(onClickLabel = "Скрыть элементы просмотра") { chromeVisible = false }
                    .padding(horizontal = 13.dp, vertical = 7.dp)) {
                    Text(current.displaySender.ifBlank { current.fromName }.ifBlank { current.fileName }, color = Color.White,
                        style = MaterialTheme.typography.titleSmall, maxLines = 1, overflow = TextOverflow.Ellipsis)
                    Text(current.dateText.replace('T', ' ').take(16), color = Color(0xFFC4D1E0),
                        style = MaterialTheme.typography.bodySmall, maxLines = 1)
                }
                Box {
                    IconButton(onClick = { menuOpen = true }, modifier = Modifier.background(viewerChrome, CircleShape)) {
                        Icon(Icons.Default.MoreVert, "Действия с медиа", tint = Color.White)
                    }
                    ArchiveMessageMenu(
                        menuOpen, { menuOpen = false }, current, repository, resolved, onJumpToMessage,
                        onSave = resolved?.let { attachment -> { onSave(attachment) } }
                    )
                }
            }
        }
        if (current.isViewerVideo() && current.mediaType != "animation") {
            AnimatedVisibility(chromeVisible, enter = viewerFadeIn, exit = viewerFadeOut,
                modifier = Modifier.align(Alignment.BottomCenter).windowInsetsPadding(WindowInsets.safeDrawing.only(WindowInsetsSides.Bottom))) {
                ViewerControls(manager, current.sequence, current.mediaType == "video_message")
            }
        }
    }
}

@Composable
private fun resolvedViewerItem(item: MessageItem, repository: ArchiveRepository?, needsResolution: Boolean): MessageItem? {
    if (!needsResolution || repository == null) return item
    val resolved by archiveMessageAttachments(repository, item)
    return resolved
}

@Stable
private class ViewerMotion {
    var scale by mutableFloatStateOf(1f)
    var offset by mutableStateOf(Offset.Zero)
    var dragY by mutableFloatStateOf(0f)
    var dismissing by mutableStateOf(false)
}

@OptIn(UnstableApi::class)
@Composable
private fun ViewerPage(
    raw: MessageItem,
    item: MessageItem?,
    motion: ViewerMotion?,
    manager: MediaPlaybackManager,
    viewport: IntSize,
    previewRepository: ArchiveRepository?,
    onTap: (Offset, Float) -> Unit,
    onLongPress: () -> Unit,
    onDismissMedia: () -> Unit
) {
    val playback by manager.state.collectAsState()
    val active = motion != null && playback.activeSequence == raw.sequence
    val round = raw.mediaType == "video_message"
    val video = raw.isViewerVideo()
    val path = item?.mediaPath.orEmpty()
    val poster = item?.thumbnailPath.orEmpty().ifBlank { path }
    var decodedAspect by remember(raw.sequence) { mutableFloatStateOf(0f) }
    val zoomedPhoto by remember(motion) { derivedStateOf { (motion?.scale ?: 1f) >= 1.45f } }
    val aspect = when {
        round -> 1f
        video && active && playback.videoAspect > 0f -> playback.videoAspect
        decodedAspect > 0f -> decodedAspect
        raw.mediaWidth > 0 && raw.mediaHeight > 0 -> raw.mediaWidth.toFloat() / raw.mediaHeight
        else -> 0f
    }
    val scope = rememberCoroutineScope()
    val tap by rememberUpdatedState(onTap)
    val hold by rememberUpdatedState(onLongPress)
    val dismiss by rememberUpdatedState(onDismissMedia)
    val currentAspect by rememberUpdatedState(aspect)
    var animation by remember(motion) { mutableStateOf<Job?>(null) }
    val roundWidth = chatMediaWidth()
    val gestures = if (motion == null) Modifier else Modifier
        .pointerInput(raw.sequence, motion) {
            detectTapGestures(
                onTap = { tap(it, minOf(size.width * .145f, 64.dp.toPx())) },
                onLongPress = { hold() },
                onDoubleTap = { point ->
                    if (motion.dismissing || motion.dragY != 0f) return@detectTapGestures
                    animation?.cancel()
                    val startScale = motion.scale
                    val startOffset = motion.offset
                    val scale = if (startScale > 1.01f) 1f else 2.55f
                    val offset = zoomOffset(size, currentAspect, if (round) roundWidth.toPx() else Float.POSITIVE_INFINITY,
                        startScale, scale, startOffset, point, Offset.Zero)
                    animation = scope.launch {
                        animate(0f, 1f, animationSpec = tween(165)) { fraction, _ ->
                            motion.scale = startScale + (scale - startScale) * fraction
                            motion.offset = startOffset + (offset - startOffset) * fraction
                        }
                    }
                }
            )
        }
        .pointerInput(raw.sequence, motion) {
            awaitEachGesture {
                val down = awaitFirstDown(requireUnconsumed = false, pass = PointerEventPass.Initial)
                if (motion.dismissing) return@awaitEachGesture
                val tracker = VelocityTracker()
                tracker.addPosition(down.uptimeMillis, down.position)
                var verticalDrag = false
                var horizontalDrag = false
                var transformStarted = false
                val canDismiss = raw.mediaType == "photo" || video
                do {
                    val event = awaitPointerEvent(PointerEventPass.Initial)
                    val change = event.changes.firstOrNull { it.id == down.id } ?: event.changes.first()
                    val displacement = change.position - down.position
                    val pinching = event.changes.count { it.pressed && it.previousPressed } > 1
                    tracker.addPosition(change.uptimeMillis, change.position)

                    if (pinching || transformStarted ||
                        (motion.scale > 1.01f && displacement.getDistance() > viewConfiguration.touchSlop)) {
                        animation?.cancel()
                        transformStarted = true
                        verticalDrag = false
                        motion.dragY = 0f
                        val scale = (motion.scale * event.calculateZoom()).coerceIn(1f, 5f)
                        val center = event.calculateCentroid(useCurrent = false)
                        if (center != Offset.Unspecified) {
                            motion.offset = zoomOffset(size, currentAspect, if (round) roundWidth.toPx() else Float.POSITIVE_INFINITY,
                                motion.scale, scale, motion.offset, center, event.calculatePan())
                            motion.scale = scale
                        }
                        event.changes.filter { it.positionChanged() }.forEach { it.consume() }
                    } else if (canDismiss && !horizontalDrag && motion.scale <= 1.01f && change.pressed) {
                        if (!verticalDrag && displacement.getDistance() > viewConfiguration.touchSlop) {
                            verticalDrag = abs(displacement.y) > abs(displacement.x)
                            horizontalDrag = !verticalDrag
                            if (verticalDrag) animation?.cancel()
                        }
                        if (verticalDrag) {
                            motion.dragY = displacement.y
                            change.consume()
                        }
                    } else if (verticalDrag) {
                        change.consume()
                    }
                } while (event.changes.any { it.pressed })

                if (verticalDrag && !transformStarted) {
                    val distance = motion.dragY
                    val velocityY = tracker.calculateVelocity().y
                    val largeDrag = abs(distance) > size.height * .15f
                    val quickFling = abs(distance) > 42.dp.toPx() && abs(velocityY) > 900.dp.toPx() && velocityY * distance > 0f
                    val shouldDismiss = largeDrag || quickFling
                    val target = if (!shouldDismiss) 0f else if (distance > 0) size.height.toFloat() else -size.height.toFloat()
                    motion.dismissing = shouldDismiss
                    animation = scope.launch {
                        animate(distance, target, animationSpec = tween(165)) { y, _ -> motion.dragY = y }
                        if (shouldDismiss) dismiss()
                    }
                }
            }
        }

    Box(Modifier.fillMaxSize().then(gestures), contentAlignment = Alignment.Center) {
        Box(
            Modifier.fillMaxSize().graphicsLayer {
                scaleX = motion?.scale ?: 1f
                scaleY = scaleX
                translationX = motion?.offset?.x ?: 0f
                translationY = (motion?.offset?.y ?: 0f) + (motion?.dragY ?: 0f)
            }, contentAlignment = Alignment.Center
        ) {
            when {
                active && round -> RoundVideoFrame(
                    preview = if (playback.hasVideoFrame) "" else poster,
                    player = manager.exoPlayer,
                    progress = playback.progressFraction,
                    size = roundWidth
                )
                active && video -> {
                    AndroidView(
                        factory = { context ->
                            (LayoutInflater.from(context).inflate(R.layout.round_video_surface, null) as PlayerView).apply {
                                resizeMode = AspectRatioFrameLayout.RESIZE_MODE_FIT
                                isClickable = false
                                isFocusable = false
                            }
                        },
                        update = { if (it.player !== manager.exoPlayer) it.player = manager.exoPlayer },
                        onRelease = { it.player = null },
                        modifier = Modifier.fillMaxSize()
                    )
                    if (!playback.hasVideoFrame) ArchivePreviewImage(poster, null, Modifier.fillMaxSize(), ContentScale.Fit)
                }
                video -> ArchivePreviewImage(poster, null, Modifier.fillMaxSize(), ContentScale.Fit)
                raw.mediaType == "photo" -> ViewerPhoto(raw, item, previewRepository, motion != null, zoomedPhoto, viewport) {
                    decodedAspect = it
                }
                poster.isNotBlank() -> AsyncImage(
                    toMediaModel(path.ifBlank { poster }), "Фото", Modifier.fillMaxSize(), contentScale = ContentScale.Fit,
                    onSuccess = { state ->
                        val drawable = state.result.drawable
                        if (drawable.intrinsicHeight > 0) decodedAspect = drawable.intrinsicWidth.toFloat() / drawable.intrinsicHeight
                    }
                )
                item != null -> Text("Файла нет в экспорте", color = Color.LightGray)
            }
        }
    }
}

internal fun zoomOffset(
    viewport: IntSize,
    aspect: Float,
    widthLimit: Float,
    oldScale: Float,
    scale: Float,
    offset: Offset,
    point: Offset,
    pan: Offset
): Offset {
    if (scale <= 1f) return Offset.Zero
    val width = viewport.width.toFloat()
    val height = viewport.height.toFloat()
    val fitWidth = if (aspect > 0f) minOf(width, height * aspect, widthLimit) else width
    val fitHeight = if (aspect > 0f) fitWidth / aspect else height
    val pivot = point - Offset(width / 2f, height / 2f)
    val translated = (offset - pivot) * (scale / oldScale) + pivot + pan
    val boundX = fitWidth * (scale - 1f) / 2f
    val boundY = fitHeight * (scale - 1f) / 2f
    return Offset(translated.x.coerceIn(-boundX, boundX), translated.y.coerceIn(-boundY, boundY))
}

@Composable
private fun ViewerControls(manager: MediaPlaybackManager, sequence: Long, round: Boolean) {
    val state by manager.state.collectAsState()
    if (state.activeSequence != sequence) return
    val panelWidth = if (round) 174.dp else 460.dp
    Column(
        Modifier.padding(horizontal = 16.dp, vertical = 12.dp).widthIn(max = panelWidth)
            .fillMaxWidth().background(viewerChrome, RoundedCornerShape(26.dp)).padding(horizontal = 12.dp, vertical = 4.dp),
        horizontalAlignment = Alignment.CenterHorizontally
    ) {
        if (!round) {
            var seek by remember(sequence) { mutableStateOf<Float?>(null) }
            Slider(
                value = seek ?: state.progressFraction,
                enabled = state.durationMs > 0L,
                onValueChange = { seek = it },
                onValueChangeFinished = {
                    seek?.let(manager::seekToFraction)
                    seek = null
                },
                modifier = Modifier.fillMaxWidth().height(28.dp),
                colors = SliderDefaults.colors(thumbColor = Color.White, activeTrackColor = Color.White,
                    inactiveTrackColor = Color(0xFF63758A))
            )
        }
        Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.Center, verticalAlignment = Alignment.CenterVertically) {
            if (!round) IconButton(onClick = { manager.seekBy(-5000L) }) {
                Icon(Icons.Default.Replay5, "Назад на 5 секунд", tint = Color.White)
            }
            IconButton(onClick = manager::togglePlayPause) {
                Icon(if (state.isPlaying) Icons.Default.Pause else Icons.Default.PlayArrow,
                    if (state.isPlaying) "Пауза" else "Воспроизвести", tint = Color.White, modifier = Modifier.size(30.dp))
            }
            if (!round) IconButton(onClick = { manager.seekBy(5000L) }) {
                Icon(Icons.Default.Forward5, "Вперёд на 5 секунд", tint = Color.White)
            }
            if (round) IconButton(onClick = { manager.setSpeed(nextPlaybackSpeed(state.speed)) }) {
                Text(when (state.speed) { 1.5f -> "1,5×"; 2f -> "2×"; else -> "1×" }, color = Color.White)
            }
        }
    }
}

private fun MessageItem.isViewerVideo(): Boolean = mediaType.isChatVideo() ||
    isVideoAttachment(mimeType, mediaPath, fileName)
