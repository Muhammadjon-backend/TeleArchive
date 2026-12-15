package com.telearchive.app.ui.components

import android.net.Uri
import android.view.LayoutInflater
import androidx.annotation.OptIn
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.viewinterop.AndroidView
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LocalLifecycleOwner
import androidx.lifecycle.compose.currentStateAsState
import androidx.media3.common.MediaItem as PlayerMediaItem
import androidx.media3.common.Player
import androidx.media3.common.util.UnstableApi
import androidx.media3.exoplayer.ExoPlayer
import androidx.media3.ui.AspectRatioFrameLayout
import androidx.media3.ui.PlayerView
import coil.compose.AsyncImage
import coil.decode.BitmapFactoryDecoder
import coil.request.ImageRequest
import coil.request.repeatCount
import com.telearchive.app.R
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.isVideoAttachment
import com.telearchive.app.model.previewDimensions
import com.telearchive.app.model.toMediaModel
import com.telearchive.app.ui.theme.LocalTelegramColors
import kotlinx.coroutines.delay
import java.io.File

@Composable
fun ChatMediaPreview(
    item: MessageItem,
    maxWidth: Dp,
    playAnimation: Boolean,
    onOpen: (MessageItem) -> Unit,
    modifier: Modifier = Modifier,
    previewVideo: (@Composable (MessageItem, Modifier, ContentScale) -> Unit)? = null
) {
    val maxHeight = if (item.mediaType == "sticker") 168.dp else 340.dp
    val bounds = previewDimensions(item.mediaWidth, item.mediaHeight, maxWidth.value, maxHeight.value)
    val sized = modifier.size(bounds.width.dp, bounds.height.dp)
    when {
        item.mediaType == "animation" -> InlineAnimation(item, playAnimation, onOpen, sized, ContentScale.Fit)
        item.mediaType == "video_file" && previewVideo != null -> previewVideo(item, sized, ContentScale.Fit)
        else -> MediaPoster(item, onOpen, sized, ContentScale.Fit)
    }
}

@Composable
fun MediaPoster(
    item: MessageItem,
    onOpen: (MessageItem) -> Unit,
    modifier: Modifier = Modifier,
    scale: ContentScale = ContentScale.Crop,
    showControls: Boolean = true
) {
    val colors = LocalTelegramColors.current
    val poster = item.thumbnailPath.ifBlank { item.mediaPath }
    val isVideo = item.mediaType == "video_file"
    Box(modifier.background(colors.surface2).clickable(enabled = item.mediaPath.isNotBlank()) { onOpen(item) }) {
        if (poster.isNotBlank()) {
            ArchivePreviewImage(
                poster,
                if (isVideo) "Открыть видео" else "Открыть изображение",
                Modifier.fillMaxSize(), scale
            )
        }
        if (isVideo && showControls) {
            PlayMark(Modifier.align(Alignment.Center))
            if (item.mediaPath.isNotBlank()) {
                VideoCornerButton(floating = false, onClick = { onOpen(item) }, modifier = Modifier.align(Alignment.TopEnd))
            }
            if (item.duration > 0) {
                MediaBadge(durationText(item.duration.toLong()), Modifier.align(Alignment.BottomEnd).padding(7.dp))
            }
        }
    }
}

@Composable
fun InlineAnimation(
    item: MessageItem,
    visible: Boolean,
    onOpen: (MessageItem) -> Unit,
    modifier: Modifier = Modifier,
    scale: ContentScale = ContentScale.Crop
) {
    val context = LocalContext.current
    val lifecycle by LocalLifecycleOwner.current.lifecycle.currentStateAsState()
    val path = item.mediaPath
    val isVideo = isVideoAttachment(item.mimeType, path, item.fileName)
    val foreground = lifecycle.isAtLeast(Lifecycle.State.RESUMED)
    var play by remember(path) { mutableStateOf(false) }
    LaunchedEffect(visible, foreground, path) {
        play = false
        if (visible && foreground && path.isNotBlank()) {
            delay(90)
            play = true
        }
    }
    val poster = item.thumbnailPath.ifBlank { path }
    val model = remember(path, poster, play, isVideo) {
        val source = if (play && !isVideo) path else poster
        if (source.isBlank()) null else ImageRequest.Builder(context)
            .data(toMediaModel(source))
            .apply {
                if (!isVideo && play) repeatCount(-1)
                if (!isVideo && !play && source == path) decoderFactory(BitmapFactoryDecoder.Factory())
            }
            .build()
    }
    Box(modifier.clickable(enabled = path.isNotBlank(), onClickLabel = "Открыть GIF") { onOpen(item) }) {
        AsyncImage(model, "GIF", Modifier.fillMaxSize(), contentScale = scale)
        if (play && visible && foreground && isVideo) {
            MutedLoop(path, Modifier.fillMaxSize(), crop = scale == ContentScale.Crop)
        }
    }
}

@OptIn(UnstableApi::class)
@Composable
private fun MutedLoop(path: String, modifier: Modifier, crop: Boolean) {
    val context = LocalContext.current
    var player by remember(path) { mutableStateOf<ExoPlayer?>(null) }
    DisposableEffect(path) {
        val uri = if (path.startsWith("content:") || path.startsWith("file:")) Uri.parse(path) else Uri.fromFile(File(path))
        val playback = ExoPlayer.Builder(context.applicationContext).build().apply {
            volume = 0f
            setAudioAttributes(androidx.media3.common.AudioAttributes.DEFAULT, false)
            repeatMode = Player.REPEAT_MODE_ONE
            setMediaItem(PlayerMediaItem.fromUri(uri))
            prepare()
            playWhenReady = true
        }
        player = playback
        onDispose { playback.release() }
    }
    val active = player
    if (active != null) {
        AndroidView(
            factory = { ctx ->
                (LayoutInflater.from(ctx).inflate(R.layout.round_video_surface, null) as PlayerView).apply {
                    resizeMode = if (crop) AspectRatioFrameLayout.RESIZE_MODE_ZOOM else AspectRatioFrameLayout.RESIZE_MODE_FIT
                    isClickable = false
                    isFocusable = false
                }
            },
            update = { it.player = active },
            onRelease = { it.player = null },
            modifier = modifier
        )
    }
}

@Composable
internal fun PlayMark(modifier: Modifier) {
    Box(modifier.size(47.dp).clip(CircleShape).background(Color.Black.copy(alpha = .53f)), contentAlignment = Alignment.Center) {
        Icon(Icons.Default.PlayArrow, null, tint = Color.White, modifier = Modifier.size(27.dp))
    }
}

@Composable
internal fun MediaBadge(label: String, modifier: Modifier) {
    Text(label, color = Color.White, fontSize = 10.sp,
        modifier = modifier.clip(RoundedCornerShape(6.dp)).background(Color.Black.copy(alpha = .58f))
            .padding(horizontal = 6.dp, vertical = 3.dp))
}

internal fun durationText(seconds: Long): String =
    "${seconds / 60}:${(seconds % 60).toString().padStart(2, '0')}"
