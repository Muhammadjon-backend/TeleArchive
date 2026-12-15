package com.telearchive.app.model

import com.telearchive.app.ui.screens.chat.PinnedMessageCursor
import org.junit.Assert.assertEquals
import org.junit.Test

class PinnedMessageCursorTest {
    private val pins = listOf(20L, 60L, 100L, 140L).map(::message)

    @Test fun keepsThePinUntilItPassesOutOfViewTowardOlderMessages() {
        val cursor = PinnedMessageCursor(pins)
        assertEquals(100L, cursor.update(90L..112L, message(101), scrolled = false)?.sequence)
        assertEquals(100L, cursor.update(78L..100L, message(89), scrolled = true)?.sequence)
        assertEquals(60L, cursor.update(77L..99L, message(88), scrolled = true)?.sequence)
        assertEquals(60L, cursor.update(76L..98L, message(87), scrolled = true)?.sequence)
        assertEquals(60L, cursor.update(78L..99L, message(88), scrolled = true)?.sequence)
        assertEquals(100L, cursor.update(79L..100L, message(89), scrolled = true)?.sequence)
    }

    @Test fun keepsThePinUntilItPassesOutOfViewTowardNewerMessages() {
        val cursor = PinnedMessageCursor(pins)
        assertEquals(60L, cursor.update(53L..76L, message(65), scrolled = false)?.sequence)
        assertEquals(60L, cursor.update(60L..83L, message(71), scrolled = true)?.sequence)
        assertEquals(100L, cursor.update(61L..84L, message(73), scrolled = true)?.sequence)
    }

    @Test fun skipsAlreadyPassedPinsDuringAFlingAndReanchorsToTheJumpTarget() {
        val cursor = PinnedMessageCursor(pins)
        cursor.update(135L..158L, message(146), scrolled = false)
        assertEquals(60L, cursor.update(59L..79L, message(69), scrolled = true)?.sequence)
        assertEquals(60L, cursor.update(64L..88L, message(76), scrolled = false)?.sequence)
        assertEquals(140L, cursor.update(138L..155L, message(145), scrolled = false, jumpAnchor = message(140))?.sequence)
        assertEquals(140L, cursor.update(143L..163L, message(153), scrolled = true)?.sequence)
    }

    private fun message(sequence: Long) = MessageItem(sequence, sequence)
}
