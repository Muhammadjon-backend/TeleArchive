package com.telearchive.app.ui.components

import android.graphics.Outline
import android.view.LayoutInflater
import android.view.View
import android.view.ViewOutlineProvider
import androidx.activity.compose.BackHandler
import androidx.annotation.OptIn
import androidx.compose.animation.core.animateDpAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.gestures.detectDragGestures
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxScope
import androidx.compose.foundation.layout.absoluteOffset
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.relocation.BringIntoViewRequester
import androidx.compose.foundation.relocation.bringIntoViewRequester
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.GenericShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.VolumeOff
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Fullscreen
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.RectangleShape
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.input.pointer.PointerEvent
import androidx.compose.ui.input.pointer.PointerEventPass
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.layout.LayoutCoordinates
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.layout.positionInRoot
import androidx.compose.ui.node.ModifierNodeElement
import androidx.compose.ui.node.PointerInputModifierNode
import androidx.compose.ui.platform.InspectorInfo
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.unit.IntSize
import androidx.compose.ui.unit.dp
import androidx.compose.ui.viewinterop.AndroidView
import androidx.media3.common.util.UnstableApi
import androidx.media3.ui.AspectRatioFrameLayout
import androidx.media3.ui.PlayerView
import com.telearchive.app.R
import com.telearchive.app.media.MediaPlaybackManager
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.isChatVideo
import com.telearchive.app.model.shouldDismissFloatingVideo
import kotlinx.coroutines.delay
import kotlin.math.roundToInt

internal data class InlineVideoAnchor(val sequence: Long, val bounds: Rect, val crop: Boolean)

internal fun LayoutCoordinates.videoBounds(): Rect =
    Rect(positionInRoot(), Size(size.width.toFloat(), size.height.toFloat()))

@Composable
internal fun VideoSlot(
    item: MessageItem,
    active: Boolean,
    expanded: Boolean,
    onPlay: (MessageItem) -> Unit,
    onAnchor: (Long, InlineVideoAnchor?) -> Unit,
    modifier: Modifier = Modifier,
    scale: ContentScale = ContentScale.Fit
) {
    val round = item.mediaType == "video_message"
    val crop = round || scale == ContentScale.Crop
    val anchorCallback by rememberUpdatedState(onAnchor)
    val anchorModifier = if (active) {
        DisposableEffect(item.sequence) {
            onDispose { anchorCallback(item.sequence, null) }
        }
        Modifier.onGloballyPositioned {
            anchorCallback(item.sequence, InlineVideoAnchor(item.sequence, it.videoBounds(), crop))
        }
    } else Modifier

    if (!round) {
        MediaPoster(item, onPlay, modifier.then(anchorModifier), scale, showControls = !active)
        return
    }
    val limit = chatMediaWidth()
    val size by animateDpAsState(
        if (expanded) limit.coerceAtMost(306.dp) else limit.coerceAtMost(212.dp),
        animationSpec = tween(170), label = "roundVideoSize"
    )
    val bringIntoView = remember { BringIntoViewRequester() }
    LaunchedEffect(expanded) {
        if (expanded) {
            delay(175)
            bringIntoView.bringIntoView()
        }
    }
    Box(
        modifier.size(size).then(anchorModifier).bringIntoViewRequester(bringIntoView)
            .clip(CircleShape).background(Color(0xFF172637))
            .clickable(enabled = item.mediaPath.isNotBlank(), onClickLabel = "Воспроизвести видеокружок") { onPlay(item) }
    ) {
        val poster = item.thumbnailPath.ifBlank { item.mediaPath }
        if (poster.isNotBlank()) {
            ArchivePreviewImage(poster, "Видеокружок", Modifier.fillMaxSize())
        }
        if (!active) {
            PlayMark(Modifier.align(Alignment.Center))
            if (item.duration > 0) {
                MediaBadge(durationText(item.duration.toLong()), Modifier.align(Alignment.BottomCenter).padding(bottom = 12.dp))
            }
        }
    }
}

@OptIn(UnstableApi::class)
@Composable
internal fun BoxScope.ChatVideoLayer(
    manager: MediaPlaybackManager,
    enabled: Boolean,
    rootBounds: () -> Rect,
    viewportBounds: () -> Rect,
    inlineAnchor: () -> InlineVideoAnchor?,
    onDismiss: (Long) -> Unit,
    onJump: (Long) -> Unit,
    onExpand: (Long, Long) -> Unit
) {
    if (!enabled) return
    val state by manager.state.collectAsState()
    if (!state.mediaType.isChatVideo() || state.activeSequence < 0 || state.isEnded) return
    val root = rootBounds()
    if (root.isEmpty) return
    val viewport = viewportBounds()
    val inline = inlineAnchor()?.takeIf { anchor ->
        val bounds = anchor.bounds
        !state.preferFloatingRound && anchor.sequence == state.activeSequence && !viewport.isEmpty && bounds.overlaps(viewport)
    }
    val density = LocalDensity.current
    val round = state.mediaType == "video_message"
    var drag by remember(state.activeSequence) { mutableStateOf(Offset.Zero) }
    val floating = !state.isPreview && (inline == null || drag != Offset.Zero)
    val visible = inline != null || floating
    val shape = if (round) CircleShape else RoundedCornerShape(if (floating) 12.dp else 8.dp)
    val renderSize = with(density) {
        when {
            !visible -> Size(2f, 2f)
            floating -> if (round) Size(126.dp.toPx(), 126.dp.toPx()) else Size(164.dp.toPx(), 100.dp.toPx())
            else -> checkNotNull(inline).bounds.size
        }
    }
    val position = with(density) {
        when {
            !visible -> Offset(1f, 1f)
            floating -> Offset(root.width - renderSize.width - 14.dp.toPx(), root.height - renderSize.height - 16.dp.toPx())
            else -> checkNotNull(inline).bounds.topLeft - root.topLeft
        }
    }
    val sequence = state.activeSequence
    val innerClip = if (visible && !floating && inline != null) {
        val bounds = inline.bounds
        val intersection = viewport.intersect(bounds).translate(-bounds.topLeft)
        if (intersection.size == bounds.size) RectangleShape else remember(intersection) {
            GenericShape { _, _ -> addRect(intersection) }
        }
    } else RectangleShape
    val dismiss by rememberUpdatedState { onDismiss(sequence) }
    val jump by rememberUpdatedState {
        manager.showRoundInChat()
        onJump(sequence)
    }
    BackHandler(enabled = floating, onBack = dismiss)

    // The TextureView stays attached when the video moves between the chat and the floating window.
    Box(
        Modifier.align(Alignment.TopStart)
            .absoluteOffset { IntOffset(position.x.roundToInt(), position.y.roundToInt()) }
            .size(with(density) { renderSize.width.toDp() }, with(density) { renderSize.height.toDp() })
            .graphicsLayer {
                alpha = if (visible) 1f else 0f
                translationX = drag.x
                translationY = drag.y
                this.shape = innerClip
                clip = true
            }
            .then(if (visible && !floating) ShareInlineVideoInput else Modifier)
            .then(
                if (floating) Modifier.pointerInput(sequence, renderSize) {
                    var distance = Offset.Zero
                    var grabX = 0f
                    detectDragGestures(
                        onDragStart = {
                            grabX = it.x
                            distance = Offset.Zero
                        },
                        onDragCancel = { drag = Offset.Zero },
                        onDragEnd = {
                            val reachedRight = position.x + grabX + distance.x >= root.width - 10.dp.toPx()
                            if (shouldDismissFloatingVideo(distance.x, distance.y, renderSize.width, renderSize.height, reachedRight)) dismiss()
                            drag = Offset.Zero
                        },
                        onDrag = { change, delta ->
                            change.consume()
                            distance += delta
                            drag = Offset(distance.x.coerceAtLeast(-12.dp.toPx()), distance.y.coerceAtLeast(-12.dp.toPx()))
                        }
                    )
                } else Modifier
            )
    ) {
        val crop = round || (!floating && inline?.crop == true)
        Box(Modifier.fillMaxSize().clip(shape).background(Color(0xFF172637))) {
            AndroidView(
                factory = { context ->
                    (LayoutInflater.from(context).inflate(R.layout.round_video_surface, null) as PlayerView).apply {
                        isClickable = false
                        isFocusable = false
                        importantForAccessibility = View.IMPORTANT_FOR_ACCESSIBILITY_NO_HIDE_DESCENDANTS
                    }
                },
                update = { view ->
                    view.resizeMode = if (crop) AspectRatioFrameLayout.RESIZE_MODE_ZOOM else AspectRatioFrameLayout.RESIZE_MODE_FIT
                    view.outlineProvider = if (round) RoundVideoOutline else ViewOutlineProvider.BACKGROUND
                    view.clipToOutline = round
                    if (view.player !== manager.exoPlayer) view.player = manager.exoPlayer
                },
                onRelease = { it.player = null },
                modifier = Modifier.fillMaxSize()
            )
            if (!state.hasVideoFrame && visible) {
                val poster = state.message?.thumbnailPath.orEmpty().ifBlank { state.mediaPath }
                if (poster.isNotBlank()) {
                    ArchivePreviewImage(poster, null, Modifier.fillMaxSize(),
                        scale = if (crop) ContentScale.Crop else ContentScale.Fit)
                }
            }
        }
        if (visible) {
            val expand = { onExpand(sequence, 0L) }
            val click = when {
                floating -> jump
                round -> manager::togglePlayPause
                else -> expand
            }
            val label = when {
                floating -> "Вернуться к видео"
                !round -> "Открыть видео со звуком"
                state.isPlaying -> "Пауза"
                else -> "Воспроизвести видео"
            }
            Box(
                Modifier.fillMaxSize().clip(shape).clickable(
                    interactionSource = remember { MutableInteractionSource() },
                    indication = null, onClickLabel = label, onClick = click
                )
            )
            if (round) VideoProgressRing(state.progressFraction)
            if (state.isBuffering && !state.hasVideoFrame) {
                CircularProgressIndicator(Modifier.align(Alignment.Center).size(24.dp), color = Color.White, strokeWidth = 2.dp)
            } else if (!state.isPlaying && !floating) {
                PlayMark(Modifier.align(Alignment.Center))
            }
            val seconds = (state.durationMs - state.positionMs).coerceAtLeast(0L) / 1000L
            if (state.durationMs > 0 && !floating) {
                MediaBadge(
                    durationText(seconds),
                    if (round) Modifier.align(Alignment.BottomCenter).padding(bottom = 12.dp)
                    else Modifier.align(Alignment.TopStart).padding(7.dp)
                )
            }
            if (state.isPreview) {
                Icon(Icons.AutoMirrored.Filled.VolumeOff, null, tint = Color.White,
                    modifier = Modifier.align(Alignment.BottomStart).padding(7.dp).size(24.dp)
                        .background(Color.Black.copy(alpha = .55f), CircleShape).padding(4.dp))
            }
            if (floating || !round) {
                VideoCornerButton(
                    floating = floating,
                    onClick = if (floating) dismiss else expand,
                    modifier = Modifier.align(Alignment.TopEnd)
                )
            }
        }
    }
}

@Composable
internal fun VideoCornerButton(floating: Boolean, onClick: () -> Unit, modifier: Modifier) {
    IconButton(onClick = onClick, modifier = modifier.size(if (floating) 44.dp else 56.dp)) {
        Box(Modifier.size(if (floating) 30.dp else 40.dp).background(Color.Black.copy(alpha = .68f), CircleShape),
            contentAlignment = Alignment.Center) {
            Icon(
                if (floating) Icons.Default.Close else Icons.Default.Fullscreen,
                if (floating) "Закрыть мини-плеер" else "Развернуть видео",
                tint = Color.White, modifier = Modifier.size(if (floating) 18.dp else 23.dp)
            )
        }
    }
}

@Composable
internal fun VideoProgressRing(progress: Float) {
    Canvas(Modifier.fillMaxSize().padding(2.dp)) {
        val width = 2.dp.toPx()
        drawArc(Color.White.copy(alpha = 0.28f), -90f, 360f, false, style = Stroke(width))
        if (progress > 0f) {
            drawArc(Color.White, -90f, progress * 360f, false, style = Stroke(width, cap = StrokeCap.Round))
        }
    }
}

internal object RoundVideoOutline : ViewOutlineProvider() {
    override fun getOutline(view: View, outline: Outline) {
        outline.setOval(0, 0, view.width, view.height)
    }
}

// The inline controls also let the LazyColumn receive the gesture if it becomes a scroll.
private data object ShareInlineVideoInput : ModifierNodeElement<InlineVideoInputNode>() {
    override fun create() = InlineVideoInputNode()
    override fun update(node: InlineVideoInputNode) = Unit
    override fun InspectorInfo.inspectableProperties() { name = "shareInlineVideoInput" }
}

private class InlineVideoInputNode : Modifier.Node(), PointerInputModifierNode {
    override fun sharePointerInputWithSiblings() = true
    override fun onPointerEvent(pointerEvent: PointerEvent, pass: PointerEventPass, bounds: IntSize) = Unit
    override fun onCancelPointerInput() = Unit
}
