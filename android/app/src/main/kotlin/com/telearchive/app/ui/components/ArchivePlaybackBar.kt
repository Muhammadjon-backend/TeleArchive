package com.telearchive.app.ui.components

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Pause
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material.icons.filled.SkipNext
import androidx.compose.material.icons.filled.SkipPrevious
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Slider
import androidx.compose.material3.SliderDefaults
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.telearchive.app.media.MediaPlaybackManager
import com.telearchive.app.media.nextPlaybackSpeed
import com.telearchive.app.ui.theme.LocalTelegramColors

@Composable
internal fun ArchivePlaybackBar(manager: MediaPlaybackManager) {
    val state by manager.state.collectAsState()
    if (state.activeSequence < 0L || state.isPreview || state.mediaType == "video_file") return
    val colors = LocalTelegramColors.current
    val round = state.mediaType == "video_message"
    val speedLabel = when (state.speed) {
        1.5f -> "1,5×"
        2f -> "2×"
        else -> "1×"
    }

    Column(Modifier.fillMaxWidth().background(colors.surface).padding(horizontal = 4.dp)) {
        Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
            if (!round) {
                IconButton(onClick = manager::playPreviousInQueue, modifier = Modifier.size(40.dp)) {
                    Icon(Icons.Default.SkipPrevious, "Предыдущая запись", tint = colors.accentStrong, modifier = Modifier.size(21.dp))
                }
            }
            IconButton(onClick = manager::togglePlayPause, modifier = Modifier.size(42.dp)) {
                Icon(if (state.isPlaying) Icons.Default.Pause else Icons.Default.PlayArrow,
                    if (state.isPlaying) "Пауза" else "Воспроизвести", tint = colors.accentStrong)
            }
            if (!round) {
                IconButton(onClick = manager::playNextInQueue, modifier = Modifier.size(40.dp)) {
                    Icon(Icons.Default.SkipNext, "Следующая запись", tint = colors.accentStrong, modifier = Modifier.size(21.dp))
                }
            }
            Column(Modifier.weight(1f).padding(horizontal = 4.dp)) {
                Text(state.title, color = colors.text, fontSize = 13.sp, fontWeight = FontWeight.SemiBold,
                    maxLines = 1, overflow = TextOverflow.Ellipsis)
                Text(state.sender.ifBlank { durationText(state.positionMs / 1000) }, color = colors.textMuted,
                    fontSize = 11.sp, maxLines = 1, overflow = TextOverflow.Ellipsis)
            }
            IconButton(
                onClick = { manager.setSpeed(nextPlaybackSpeed(state.speed)) },
                modifier = Modifier.size(44.dp).semantics { contentDescription = "Скорость воспроизведения $speedLabel" }
            ) {
                Text(speedLabel, color = colors.accentStrong, fontSize = 12.sp, fontWeight = FontWeight.Bold)
            }
            IconButton(onClick = manager::stop, modifier = Modifier.size(40.dp)) {
                Icon(Icons.Default.Close, "Закрыть плеер", tint = colors.textMuted, modifier = Modifier.size(19.dp))
            }
        }
        if (!round) {
            var seekDraft by remember(state.activeSequence) { mutableStateOf<Float?>(null) }
            Slider(
                value = seekDraft ?: state.progressFraction,
                enabled = state.durationMs > 0L,
                onValueChange = { seekDraft = it },
                onValueChangeFinished = {
                    seekDraft?.let(manager::seekToFraction)
                    seekDraft = null
                },
                modifier = Modifier.fillMaxWidth().padding(horizontal = 5.dp).height(25.dp)
                    .semantics { contentDescription = "Перемотка записи" },
                colors = SliderDefaults.colors(
                    thumbColor = colors.accentStrong, activeTrackColor = colors.accentStrong, inactiveTrackColor = colors.line
                )
            )
        }
    }
}
