package com.telearchive.app.ui.components

import android.content.Context
import android.graphics.Bitmap
import android.graphics.BitmapFactory
import android.os.Build
import android.util.LruCache
import androidx.compose.runtime.Composable
import androidx.compose.runtime.State
import androidx.compose.runtime.key
import androidx.compose.runtime.produceState
import androidx.compose.runtime.remember
import androidx.compose.ui.platform.LocalContext
import androidx.core.graphics.drawable.toBitmap
import coil.annotation.ExperimentalCoilApi
import coil.disk.DiskCache
import coil.imageLoader
import coil.request.CachePolicy
import coil.request.ImageRequest
import coil.request.SuccessResult
import coil.size.Precision
import coil.size.Scale
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.model.MediaItem
import com.telearchive.app.model.toMediaModel
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.async
import kotlinx.coroutines.awaitAll
import kotlinx.coroutines.channels.BufferOverflow
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.launch
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.Semaphore
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.sync.withPermit
import kotlinx.coroutines.withContext
import java.io.File
import kotlin.math.roundToInt

@Composable
internal fun archiveGalleryBitmap(repository: ArchiveRepository, mediaPath: String, thumbnailPath: String): State<Bitmap?> {
    val context = LocalContext.current.applicationContext
    val cacheKey = remember(repository, mediaPath, thumbnailPath) { galleryThumbnailKey(repository, mediaPath, thumbnailPath) }
    return key(cacheKey) {
        produceState(GalleryThumbnailCache.peek(cacheKey)) {
            if (value == null) value = GalleryThumbnailCache.load(context, repository, mediaPath, thumbnailPath, cacheKey)
        }
    }
}

internal suspend fun prefetchGalleryThumbnails(context: Context, repository: ArchiveRepository, items: List<MediaItem>) {
    coroutineScope {
        for (batch in items.chunked(3)) {
            batch.map { item ->
                async {
                    GalleryThumbnailCache.load(context.applicationContext, repository, item.mediaPath, item.thumbnailPath,
                        galleryThumbnailKey(repository, item.mediaPath, item.thumbnailPath))
                }
            }.awaitAll()
        }
    }
}

private const val PREVIEW_EDGE = 256

private fun galleryThumbnailKey(repository: ArchiveRepository, mediaPath: String, thumbnailPath: String): String =
    "$PREVIEW_EDGE\n${repository.galleryCacheTag}\n$thumbnailPath\n$mediaPath"

@OptIn(ExperimentalCoilApi::class)
private object GalleryThumbnailCache {
    private val memory = object : LruCache<String, Bitmap>(28 * 1024 * 1024) {
        override fun sizeOf(key: String, value: Bitmap): Int = value.allocationByteCount
    }
    private val loads = Array(64) { Mutex() }
    private val decoders = Semaphore(6)
    private val writes = Channel<CacheWrite>(capacity = 16, onBufferOverflow = BufferOverflow.DROP_OLDEST)
    private var disk: DiskCache? = null

    init {
        CoroutineScope(SupervisorJob() + Dispatchers.IO).launch {
            for (write in writes) writeToDisk(write)
        }
    }

    fun peek(key: String): Bitmap? = memory.get(key)

    suspend fun load(context: Context, repository: ArchiveRepository, mediaPath: String, thumbnailPath: String, key: String): Bitmap? {
        if (mediaPath.isBlank() && thumbnailPath.isBlank()) return null
        peek(key)?.let { return it }
        return withContext(Dispatchers.IO) {
            loads[key.hashCode() and (loads.size - 1)].withLock {
                peek(key)?.let { return@withLock it }
                val cache = diskCache(context)
                val stored = runCatching {
                    cache.openSnapshot(key)?.use { BitmapFactory.decodeFile(it.data.toString()) }
                }.getOrNull()
                val bitmap = stored ?: decoders.withPermit {
                    ensureActive()
                    val drawable = repository.readGalleryPreview(mediaPath, thumbnailPath) { path ->
                        val request = ImageRequest.Builder(context)
                            .data(toMediaModel(path)).size(PREVIEW_EDGE, PREVIEW_EDGE).scale(Scale.FIT).precision(Precision.INEXACT)
                            .allowHardware(false).memoryCachePolicy(CachePolicy.DISABLED).diskCachePolicy(CachePolicy.DISABLED)
                            .build()
                        (context.imageLoader.execute(request) as? SuccessResult)?.drawable
                    } ?: return@withPermit null
                    val width = drawable.intrinsicWidth.coerceAtLeast(1)
                    val height = drawable.intrinsicHeight.coerceAtLeast(1)
                    val fit = minOf(1f, PREVIEW_EDGE.toFloat() / maxOf(width, height))
                    drawable.toBitmap((width * fit).roundToInt().coerceAtLeast(1), (height * fit).roundToInt().coerceAtLeast(1))
                } ?: return@withLock null
                memory.put(key, bitmap)
                if (stored == null) writes.trySend(CacheWrite(cache, key, bitmap))
                bitmap
            }
        }
    }

    @Synchronized
    private fun diskCache(context: Context): DiskCache = disk ?: DiskCache.Builder()
        .directory(File(context.cacheDir, "gallery-thumbnails"))
        .maxSizeBytes(64L * 1024 * 1024)
        .build().also { disk = it }

    private fun writeToDisk(write: CacheWrite) {
        val editor = runCatching { write.cache.openEditor(write.key) }.getOrNull() ?: return
        var committed = false
        try {
            @Suppress("DEPRECATION")
            val format = if (Build.VERSION.SDK_INT >= 30) Bitmap.CompressFormat.WEBP_LOSSY else Bitmap.CompressFormat.WEBP
            val written = File(editor.data.toString()).outputStream().buffered().use { write.bitmap.compress(format, 84, it) }
            if (written) {
                editor.commit()
                committed = true
            }
        } catch (_: java.io.IOException) {
        } finally {
            if (!committed) runCatching { editor.abort() }
        }
    }

    private data class CacheWrite(val cache: DiskCache, val key: String, val bitmap: Bitmap)
}
