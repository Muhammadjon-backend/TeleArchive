package com.telearchive.app.model

import java.util.Locale

private val roundKinds = setOf("video_message", "round_video", "round_video_message", "round_video_messages", "video_note")
private val roundFolders = setOf("round_video_messages", "video_notes", "round_videos")

fun archiveMediaKind(type: String, mime: String, path: String): String {
    val normalizedType = type.trim().lowercase(Locale.ROOT)
    val folderNames = path.replace('\\', '/').lowercase(Locale.ROOT).substringBeforeLast('/', "").split('/')
    return when {
        normalizedType in roundKinds || folderNames.any { it in roundFolders } -> "video_message"
        normalizedType in setOf("gif", "animation") || mime.equals("image/gif", true) || path.endsWith(".gif", true) -> "animation"
        normalizedType in setOf("video_file", "video") -> "video_file"
        normalizedType.isEmpty() && isVideoAttachment(mime, path) -> "video_file"
        else -> normalizedType
    }
}

fun String.isChatVideo(): Boolean = this == "video_message" || this == "video_file"

internal fun shouldDismissFloatingVideo(dx: Float, dy: Float, width: Float, height: Float, reachedRightEdge: Boolean = false): Boolean {
    return (width > 0 && dx > 0 && (dx >= width * .38f || reachedRightEdge) && dx >= kotlin.math.abs(dy) * .65f) ||
        (height > 0 && dy >= height * .55f && dy >= kotlin.math.abs(dx) * .65f)
}
