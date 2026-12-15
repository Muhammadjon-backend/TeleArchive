package com.telearchive.app.model

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class ArchiveMediaKindTest {
    @Test
    fun identifiesLegacyRoundVideosWithoutTreatingAllMp4sAsRounds() {
        assertEquals("video_message", archiveMediaKind("round_video", "video/mp4", "files/note.mp4"))
        assertEquals("video_message", archiveMediaKind("video_file", "video/mp4", "backup/round_video_messages/note.mp4"))
        assertEquals("video_message", archiveMediaKind("", "video/mp4", "video_notes\\note.mp4"))
        assertEquals("video_file", archiveMediaKind("video_file", "video/mp4", "video_files/note.mp4"))
        assertEquals("video_file", archiveMediaKind("", "", "files/round_video_messages_file.mp4"))
    }

    @Test
    fun identifiesBothVideoBackedAndImageGifs() {
        assertEquals("animation", archiveMediaKind("gif", "video/mp4", "files/clip.mp4"))
        assertEquals("animation", archiveMediaKind("", "image/gif", "files/clip"))
        assertEquals("animation", archiveMediaKind("video_file", "", "files/clip.GIF"))
    }

    @Test
    fun dismissesOnlyDecisiveSwipesTowardTheScreenEdge() {
        assertTrue(shouldDismissFloatingVideo(68f, 10f, 150f, 100f))
        assertTrue(shouldDismissFloatingVideo(12f, 67f, 150f, 100f))
        assertTrue(shouldDismissFloatingVideo(30f, 8f, 150f, 100f, reachedRightEdge = true))
        assertFalse(shouldDismissFloatingVideo(20f, 8f, 150f, 100f))
        assertFalse(shouldDismissFloatingVideo(-120f, 0f, 150f, 100f))
        assertFalse(shouldDismissFloatingVideo(65f, -120f, 150f, 100f))
    }
}
