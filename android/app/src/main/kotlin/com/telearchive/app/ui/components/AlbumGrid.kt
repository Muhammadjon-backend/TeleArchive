package com.telearchive.app.ui.components

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.unit.dp
import com.telearchive.app.model.MessageItem

@Composable
fun AlbumGrid(
    items: List<MessageItem>,
    onOpenMedia: (MessageItem) -> Unit,
    modifier: Modifier = Modifier,
    previewVideo: (@Composable (MessageItem, Modifier, ContentScale) -> Unit)? = null
) {
    if (items.isEmpty()) return
    val rows = remember(items) {
        val leadingPanorama = items.size == 3 && aspect(items.first()) > 1.3f
        when {
            leadingPanorama -> listOf(items.take(1), items.drop(1))
            items.size % 2 == 1 && items.size > 3 -> items.dropLast(3).chunked(2) + listOf(items.takeLast(3))
            else -> items.chunked(if (items.size == 3) 3 else 2)
        }
    }
    BoxWithConstraints(modifier.fillMaxWidth().clip(RoundedCornerShape(10.dp))) {
        val albumWidth = maxWidth
        Column(verticalArrangement = Arrangement.spacedBy(2.dp)) {
            for (row in rows) {
                val widths = row.map(::aspect)
                val height = ((albumWidth - (row.size - 1).dp * 2) / widths.sum()).coerceIn(80.dp, 232.dp)
                Row(Modifier.fillMaxWidth().height(height), horizontalArrangement = Arrangement.spacedBy(2.dp)) {
                    row.forEachIndexed { index, item ->
                        val tile = Modifier.weight(widths[index]).fillMaxHeight()
                        val scale = if (row.size == 1) ContentScale.Fit else ContentScale.Crop
                        if (item.mediaType == "video_file" && previewVideo != null) previewVideo(item, tile, scale)
                        else MediaPoster(item, onOpenMedia, tile, scale)
                    }
                }
            }
        }
    }
}

private fun aspect(item: MessageItem): Float =
    if (item.mediaWidth > 0 && item.mediaHeight > 0) (item.mediaWidth.toFloat() / item.mediaHeight).coerceIn(.66f, 2.2f)
    else 1f
