package com.telearchive.app.ui.components

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.combinedClickable
import androidx.compose.foundation.gestures.detectHorizontalDragGestures
import androidx.compose.foundation.gestures.detectTapGestures
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Pause
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.semantics.ProgressBarRangeInfo
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.progressBarRangeInfo
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.semantics.setProgress
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.telearchive.app.media.PlaybackState
import com.telearchive.app.media.WaveformExtractor
import com.telearchive.app.model.MessageItem
import com.telearchive.app.ui.theme.LocalTelegramColors

private val placeholderWave = WaveformExtractor.placeholder(WaveformExtractor.CHAT_BARS)

@Composable
fun VoiceWaveformView(
    message: MessageItem,
    playback: PlaybackState,
    onTogglePlay: () -> Unit,
    onSeek: (Float) -> Unit,
    modifier: Modifier = Modifier,
    loadWaveform: Boolean = true,
    loadingAttachment: Boolean = false,
    onLongPress: (() -> Unit)? = null
) {
    val colors = LocalTelegramColors.current
    val context = LocalContext.current
    val active = playback.activeSequence == message.sequence
    val playing = active && playback.isPlaying
    val available = message.mediaPath.isNotBlank()
    val seek = rememberUpdatedState(onSeek)
    val longPress = rememberUpdatedState(onLongPress)
    val totalMs = if (active && playback.durationMs > 0) playback.durationMs else message.duration.coerceAtLeast(0) * 1000L
    var draft by remember(message.sequence) { mutableStateOf<Float?>(null) }
    val progress = draft ?: if (active) playback.progressFraction else 0f
    val width = chatMediaWidth().coerceAtMost(292.dp)
    val bars by key(message.mediaPath) {
        val cached = remember { WaveformExtractor.cached(message.mediaPath, WaveformExtractor.CHAT_BARS) }
        produceState(cached ?: placeholderWave, loadWaveform) {
            if (available && loadWaveform) {
                value = cached ?: WaveformExtractor.getWaveform(context, message.mediaPath, WaveformExtractor.CHAT_BARS)
            }
        }
    }

    Row(
        modifier.widthIn(max = width).width(width - 18.dp).padding(vertical = 4.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Box(
            modifier = Modifier.size(46.dp).clip(CircleShape).background(colors.accentStrong)
                .combinedClickable(enabled = available || onLongPress != null, role = Role.Button,
                    onLongClickLabel = "Действия с сообщением", onLongClick = onLongPress,
                    onClick = { if (available) onTogglePlay() }),
            contentAlignment = Alignment.Center
        ) {
            val ink = androidx.compose.ui.graphics.Color(0xFF131B31).takeIf { !colors.isLight }
                ?: androidx.compose.ui.graphics.Color.White
            if (active && playback.isBuffering) {
                CircularProgressIndicator(Modifier.size(19.dp), color = ink, strokeWidth = 2.dp)
            } else {
                Icon(if (playing) Icons.Default.Pause else Icons.Default.PlayArrow,
                    if (playing) "Пауза" else "Воспроизвести голосовое", tint = ink, modifier = Modifier.size(26.dp))
            }
        }

        Column(Modifier.weight(1f).padding(start = 11.dp)) {
            Canvas(
                Modifier.fillMaxWidth().height(35.dp)
                    .semantics {
                        contentDescription = "Перемотка голосового сообщения"
                        progressBarRangeInfo = ProgressBarRangeInfo(progress, 0f..1f)
                        if (available) setProgress { seek.value(it); true }
                    }
                    .pointerInput(available, message.sequence, onLongPress != null) {
                        if (!available && onLongPress == null) return@pointerInput
                        detectTapGestures(
                            onLongPress = if (onLongPress != null) ({ longPress.value?.invoke() }) else null,
                            onTap = { offset ->
                                if (available) seek.value((offset.x / size.width.coerceAtLeast(1)).coerceIn(0f, 1f))
                            }
                        )
                    }
                    .pointerInput(available, message.sequence) {
                        if (!available) return@pointerInput
                        fun fraction(x: Float) = (x / size.width.coerceAtLeast(1)).coerceIn(0f, 1f)
                        detectHorizontalDragGestures(
                            onDragStart = { draft = fraction(it.x) },
                            onDragEnd = { draft?.let(seek.value); draft = null },
                            onDragCancel = { draft = null },
                            onHorizontalDrag = { change, _ ->
                                change.consume()
                                draft = fraction(change.position.x)
                            }
                        )
                    }
            ) {
                val step = size.width / bars.size
                val barWidth = minOf(2.4.dp.toPx(), step * .65f)
                val played = size.width * progress
                for (i in bars.indices) {
                    val height = (bars[i] * size.height * .77f).coerceAtLeast(3.dp.toPx())
                    val center = step * (i + .5f)
                    drawRoundRect(
                        color = if (center <= played) colors.accentStrong else colors.textMuted.copy(alpha = .50f),
                        topLeft = Offset(center - barWidth / 2f, (size.height - height) / 2f),
                        size = Size(barWidth, height),
                        cornerRadius = CornerRadius(barWidth / 2f)
                    )
                }
            }
            val position = draft?.let { (totalMs * it).toLong() } ?: (if (active) playback.positionMs else 0)
            val label = if (!available && !loadingAttachment) "Файла нет в экспорте"
                else if (active || draft != null) durationText(position / 1000) + " / " + durationText(totalMs / 1000)
                else durationText(totalMs / 1000)
            Text(label, maxLines = 1, fontSize = 11.sp, color = colors.textMuted)
        }
    }
}
