package com.telearchive.app.ui.components

import android.content.Context
import androidx.compose.foundation.lazy.LazyListState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.State
import androidx.compose.runtime.key
import androidx.compose.runtime.produceState
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.snapshotFlow
import androidx.compose.ui.Modifier
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import coil.compose.AsyncImage
import coil.imageLoader
import coil.request.ImageRequest
import coil.size.Precision
import coil.size.Scale
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.media.WaveformExtractor
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.toMediaModel
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import kotlin.math.roundToInt

private val attachmentDispatcher = Dispatchers.IO.limitedParallelism(4)

private fun previewRequest(context: Context, path: String, edgeDp: Int = 320): ImageRequest {
    val edge = (edgeDp * context.resources.displayMetrics.density).roundToInt().coerceIn(96, 960)
    return ImageRequest.Builder(context)
        .data(toMediaModel(path))
        .size(edge, edge)
        .scale(Scale.FIT)
        .precision(Precision.INEXACT)
        .crossfade(false)
        .build()
}

@Composable
internal fun ArchivePreviewImage(
    path: String,
    description: String?,
    modifier: Modifier,
    scale: ContentScale = ContentScale.Crop,
    edgeDp: Int = 320
) {
    if (path.isBlank()) return
    val context = LocalContext.current
    val request = remember(context, path, edgeDp) { previewRequest(context, path, edgeDp) }
    AsyncImage(request, description, modifier, contentScale = scale)
}

internal fun MessageItem.hasAttachments(): Boolean = mediaPath.isNotBlank() || thumbnailPath.isNotBlank() ||
    replyMediaPath.isNotBlank() || replyThumbnailPath.isNotBlank() || albumItems?.isNotEmpty() == true

internal fun MessageItem.withoutAttachments(): MessageItem = copy(
    mediaPath = "", thumbnailPath = "", replyMediaPath = "", replyThumbnailPath = "",
    albumItems = albumItems?.map { it.withoutAttachments() }
)

@Composable
internal fun archiveMessageAttachments(
    repository: ArchiveRepository,
    message: MessageItem,
    ready: Boolean = true
): State<MessageItem?> {
    val cached = remember(repository, message) { repository.cachedAttachments(message) }
    return key(repository, message) {
        produceState(cached, ready) {
            if (ready) value = cached ?: withContext(attachmentDispatcher) { repository.resolveAttachments(message) }
        }
    }
}

@Composable
internal fun PrefetchChatAttachments(
    repository: ArchiveRepository,
    listState: LazyListState,
    rows: List<MessageItem>,
    enabled: Boolean
) {
    val context = LocalContext.current
    val currentRows = rememberUpdatedState(rows)
    LaunchedEffect(repository, listState, enabled) {
        if (!enabled) return@LaunchedEffect
        snapshotFlow {
            val visible = listState.layoutInfo.visibleItemsInfo
            if (visible.isEmpty()) emptyList() else {
                val items = currentRows.value
                val first = visible.first().index / 4 * 4
                val last = visible.last().index / 4 * 4 + 3
                val near = (first..last).mapNotNull(items::getOrNull)
                val older = (first - 1 downTo first - 12).mapNotNull(items::getOrNull)
                val newer = (last + 1..last + 10).mapNotNull(items::getOrNull)
                (near + older + newer).filter(MessageItem::hasAttachments)
            }
        }.collectLatest { nearby ->
            val attachments = withContext(attachmentDispatcher) {
                nearby.map { repository.cachedAttachments(it) ?: repository.resolveAttachments(it) }
            }
            val tiles = attachments.flatMap { it.albumItems ?: listOf(it) }
            coroutineScope {
                launch {
                    val images = tiles.asSequence().mapNotNull { item ->
                        when (item.mediaType) {
                            "photo", "sticker" -> item.thumbnailPath.ifBlank { item.mediaPath }
                            "video_file", "video_message", "animation" -> item.thumbnailPath
                            else -> null
                        }
                    }.filter(String::isNotBlank).distinct().take(20)
                    for (path in images) context.imageLoader.execute(previewRequest(context, path))
                }
                launch {
                    for (item in tiles.filter { it.mediaType == "voice_message" && it.mediaPath.isNotBlank() }.take(10)) {
                        WaveformExtractor.getWaveform(context, item.mediaPath, WaveformExtractor.CHAT_BARS)
                    }
                }
            }
        }
    }
}
