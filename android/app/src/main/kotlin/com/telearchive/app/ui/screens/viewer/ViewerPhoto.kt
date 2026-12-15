package com.telearchive.app.ui.screens.viewer

import android.content.Context
import androidx.compose.foundation.Image
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.graphics.painter.Painter
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.IntSize
import coil.compose.AsyncImage
import coil.compose.rememberAsyncImagePainter
import coil.request.ImageRequest
import coil.size.Precision
import coil.size.Scale
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.toMediaModel
import com.telearchive.app.ui.components.archiveGalleryBitmap
import kotlinx.coroutines.delay
import kotlin.math.roundToInt

@Composable
internal fun ViewerPhoto(
    raw: MessageItem,
    resolved: MessageItem?,
    previewRepository: ArchiveRepository?,
    active: Boolean,
    zoomed: Boolean,
    viewport: IntSize,
    onAspect: (Float) -> Unit
) {
    val context = LocalContext.current
    val preview = if (previewRepository == null) null
        else archiveGalleryBitmap(previewRepository, raw.mediaPath, raw.thumbnailPath).value
    val original = resolved?.mediaPath.orEmpty()
    val directPreview = resolved?.thumbnailPath.orEmpty().ifBlank { original }
    var painter by remember(original, active) { mutableStateOf<Painter?>(null) }
    var requestScreenPhoto by remember(active, original) { mutableStateOf(false) }
    var requestZoomPhoto by remember(active, original) { mutableStateOf(false) }

    LaunchedEffect(active, original) {
        if (active && original.isNotBlank()) {
            // A quick flick through the pager only needs its cached thumbnails.
            delay(120)
            requestScreenPhoto = true
        }
    }
    LaunchedEffect(active, original, zoomed) {
        if (active && original.isNotBlank() && zoomed) {
            delay(115)
            requestZoomPhoto = true
        }
    }
    if (active && (requestScreenPhoto || requestZoomPhoto) && viewport.width > 0 && viewport.height > 0) {
        val size = remember(viewport, requestZoomPhoto) { photoDecodeSize(viewport, requestZoomPhoto) }
        val request = remember(context, original, size) { photoRequest(context, original, size) }
        // Keep the last frame visible while the larger request finishes.
        rememberAsyncImagePainter(
            model = request,
            contentScale = ContentScale.Fit,
            onSuccess = { success ->
                val drawable = success.result.drawable
                painter = success.painter
                if (drawable.intrinsicHeight > 0) onAspect(drawable.intrinsicWidth.toFloat() / drawable.intrinsicHeight)
            }
        )
    }

    Box(Modifier.fillMaxSize().semantics { contentDescription = "Фото" }, contentAlignment = Alignment.Center) {
        val detail = painter
        when {
            detail != null -> Image(detail, null, Modifier.fillMaxSize(), contentScale = ContentScale.Fit)
            preview != null -> {
                LaunchedEffect(preview) { onAspect(preview.width.toFloat() / preview.height) }
                Image(remember(preview) { preview.asImageBitmap() }, null, Modifier.fillMaxSize(), contentScale = ContentScale.Fit)
            }
            previewRepository == null && directPreview.isNotBlank() -> {
                val request = remember(context, directPreview) { photoRequest(context, directPreview, IntSize(480, 480)) }
                AsyncImage(request, null, Modifier.fillMaxSize(), contentScale = ContentScale.Fit, onSuccess = { success ->
                    val drawable = success.result.drawable
                    if (drawable.intrinsicHeight > 0) onAspect(drawable.intrinsicWidth.toFloat() / drawable.intrinsicHeight)
                })
            }
            resolved != null && directPreview.isBlank() -> Text("Файла нет в экспорте", color = Color.LightGray)
        }
    }
}

internal fun photoDecodeSize(viewport: IntSize, zoomed: Boolean): IntSize {
    if (viewport.width <= 0 || viewport.height <= 0) return IntSize.Zero
    val limit = if (zoomed) 3072f else 1920f
    val magnification = if (zoomed) 2f else 1f
    val scale = minOf(magnification, limit / maxOf(viewport.width, viewport.height))
    return IntSize((viewport.width * scale).roundToInt().coerceAtLeast(1), (viewport.height * scale).roundToInt().coerceAtLeast(1))
}

private fun photoRequest(context: Context, path: String, size: IntSize): ImageRequest =
    ImageRequest.Builder(context)
        .data(toMediaModel(path))
        .size(size.width, size.height)
        .memoryCacheKey("viewer-photo:${size.width}x${size.height}:$path")
        .precision(Precision.INEXACT)
        .scale(Scale.FIT)
        .crossfade(false)
        .build()
