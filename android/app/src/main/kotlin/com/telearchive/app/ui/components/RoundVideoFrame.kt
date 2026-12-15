package com.telearchive.app.ui.components

import android.view.LayoutInflater
import androidx.annotation.OptIn
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxScope
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.viewinterop.AndroidView
import androidx.media3.common.Player
import androidx.media3.common.util.UnstableApi
import androidx.media3.ui.PlayerView
import coil.compose.AsyncImage
import com.telearchive.app.R
import com.telearchive.app.model.toMediaModel

@OptIn(UnstableApi::class)
@Composable
fun RoundVideoFrame(
    preview: String,
    player: Player?,
    progress: Float,
    size: Dp,
    modifier: Modifier = Modifier,
    controls: @Composable BoxScope.() -> Unit = {}
) {
    Box(modifier.size(size).clip(CircleShape).background(Color(0xFF172637))) {
        if (preview.isNotBlank()) {
            AsyncImage(
                model = toMediaModel(preview),
                contentDescription = "Видеокружок",
                contentScale = ContentScale.Crop,
                modifier = Modifier.fillMaxSize()
            )
        }
        if (player != null) {
            AndroidView(
                factory = { context ->
                    (LayoutInflater.from(context).inflate(R.layout.round_video_surface, null) as PlayerView).apply {
                        isClickable = false
                        isFocusable = false
                        outlineProvider = RoundVideoOutline
                        clipToOutline = true
                    }
                },
                update = { if (it.player !== player) it.player = player },
                onRelease = { it.player = null },
                modifier = Modifier.fillMaxSize()
            )
        }
        VideoProgressRing(progress)
        controls()
    }
}
