package com.telearchive.app.model

import java.time.LocalDate
import java.util.NavigableMap

internal class GalleryIndex(
    private val sequences: LongArray,
    private val epochDays: IntArray,
    private val firstByDay: NavigableMap<LocalDate, Int>
) {
    val size get() = sequences.size
    val dateRange: ClosedRange<LocalDate>?
        get() = if (firstByDay.isEmpty()) null else firstByDay.firstKey()..firstByDay.lastKey()

    fun sequenceAt(position: Int): Long = sequences[position]

    fun dateAt(position: Int): LocalDate? = epochDays.getOrNull(position)
        ?.takeUnless { it == NO_DAY }?.let { LocalDate.ofEpochDay(it.toLong()) }

    fun positionOf(sequence: Long): Int {
        var start = 0
        var end = sequences.lastIndex
        while (start <= end) {
            val middle = (start + end) ushr 1
            val candidate = sequences[middle]
            when {
                candidate == sequence -> return middle
                candidate > sequence -> start = middle + 1
                else -> end = middle - 1
            }
        }
        return -1
    }

    fun calendarDays(start: LocalDate, endExclusive: LocalDate): List<CalendarDayItem> =
        firstByDay.subMap(start, true, endExclusive, false).map { (day, index) ->
            CalendarDayItem(day.toString(), sequenceAt(index), previewPath = "", videoPreview = false)
        }

    companion object {
        const val NO_DAY = Int.MIN_VALUE
    }
}
