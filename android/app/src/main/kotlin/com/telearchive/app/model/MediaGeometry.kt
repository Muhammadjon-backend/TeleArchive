package com.telearchive.app.model

import java.util.Locale
import kotlin.math.min

data class PreviewDimensions(val width: Float, val height: Float)

fun previewDimensions(mediaWidth: Int, mediaHeight: Int, maxWidth: Float, maxHeight: Float): PreviewDimensions {
    val ratio = if (mediaWidth > 0 && mediaHeight > 0) mediaWidth.toFloat() / mediaHeight else 1.25f
    val width = min(maxWidth, maxHeight * ratio)
    return PreviewDimensions(width, width / ratio)
}

fun isVideoAttachment(mime: String, path: String, name: String = ""): Boolean {
    if (mime.startsWith("video/", ignoreCase = true)) return true
    fun extension(value: String) = value.substringBefore('?').substringBefore('#').substringAfterLast('.', "")
        .lowercase(Locale.ROOT)
    return extension(path) in videoExtensions || extension(name) in videoExtensions
}

private val videoExtensions = setOf("mp4", "m4v", "webm", "mov", "mkv", "3gp", "avi")
