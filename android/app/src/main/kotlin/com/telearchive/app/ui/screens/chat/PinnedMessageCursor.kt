package com.telearchive.app.ui.screens.chat

import com.telearchive.app.model.MessageItem

internal class PinnedMessageCursor(private val pins: List<MessageItem>) {
    private val chatOrder = pins.sortedBy { it.sequence }
    private var previous: LongRange? = null
    private var selected: MessageItem? = null

    fun update(
        visible: LongRange,
        anchor: MessageItem,
        scrolled: Boolean,
        jumpAnchor: MessageItem? = null
    ): MessageItem? {
        val before = previous
        previous = visible
        val pin = selected
        if (pin == null || jumpAnchor != null) {
            selected = pins.getOrNull(nearestPinnedIndex(pins, jumpAnchor ?: anchor))
        } else if (scrolled && before != null) {
            if (visible.last < before.last && visible.first <= before.first && pin.sequence > visible.last) {
                // A pin is passed only when it leaves the reading viewport.
                val next = atOrBefore(visible.last)
                if (next < atOrBefore(before.last)) {
                    selected = chatOrder[next.coerceAtLeast(0)]
                } else {
                    val entering = chatOrder.getOrNull(atOrAfter(before.first) - 1)
                    if (entering != null && entering.sequence in visible) selected = entering
                }
            } else if (visible.first > before.first && visible.last >= before.last && pin.sequence < visible.first) {
                val next = atOrAfter(visible.first)
                if (next > atOrAfter(before.first)) {
                    selected = chatOrder[next.coerceAtMost(chatOrder.lastIndex)]
                } else {
                    val entering = chatOrder.getOrNull(atOrBefore(before.last) + 1)
                    if (entering != null && entering.sequence in visible) selected = entering
                }
            }
        }
        return selected
    }

    private fun atOrBefore(sequence: Long): Int {
        val index = chatOrder.binarySearchBy(sequence) { it.sequence }
        return if (index >= 0) index else -index - 2
    }

    private fun atOrAfter(sequence: Long): Int {
        val index = chatOrder.binarySearchBy(sequence) { it.sequence }
        return if (index >= 0) index else -index - 1
    }
}
