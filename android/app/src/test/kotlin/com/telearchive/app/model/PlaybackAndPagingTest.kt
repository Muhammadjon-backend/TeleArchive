package com.telearchive.app.model

import com.telearchive.app.media.nextPlaybackSpeed
import com.telearchive.app.ui.screens.chat.trimChatWindow
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class PlaybackAndPagingTest {
    @Test
    fun cyclesThroughThreePlaybackSpeeds() {
        assertEquals(1.5f, nextPlaybackSpeed(1f), 0f)
        assertEquals(2f, nextPlaybackSpeed(1.5f), 0f)
        assertEquals(1f, nextPlaybackSpeed(2f), 0f)
    }

    @Test
    fun keepsVisibleRowsAndWholeAlbumsWhenTrimming() {
        val feed = List(600) { i ->
            MessageItem(i.toLong(), i.toLong(), isAlbumContinuation = i in 120..122 || i in 480..482)
        }
        val older = feed.trimChatWindow(true, 90, 101)
        assertEquals(482, older.last().sequence.toInt())
        assertTrue(older.any { it.sequence == 90L })
        val newer = feed.trimChatWindow(false, 240, 260)
        assertEquals(119, newer.first().sequence.toInt())
        assertFalse(newer.first().isAlbumContinuation)
        val rapidReversal = feed.trimChatWindow(true, 528, 539)
        assertEquals(539, rapidReversal.last().sequence.toInt())
    }
}
