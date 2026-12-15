package com.telearchive.app.model

import org.junit.Assert.assertEquals
import org.junit.Test
import java.time.LocalDateTime

class TelegramDateTest {

    @Test
    fun parseStandardIsoDate_doesNotShiftTimezone() {
        val dt = TelegramDate.parse("2023-05-14T18:20:00")
        assertEquals(2023, dt.year)
        assertEquals(5, dt.monthValue)
        assertEquals(14, dt.dayOfMonth)
        assertEquals(18, dt.hour)
        assertEquals(20, dt.minute)
    }

    @Test
    fun parseSpaceSeparatedDate_parsesCorrectly() {
        val dt = TelegramDate.parse("2023-11-20 09:15:30")
        assertEquals(2023, dt.year)
        assertEquals(11, dt.monthValue)
        assertEquals(20, dt.dayOfMonth)
        assertEquals(9, dt.hour)
        assertEquals(15, dt.minute)
    }

    @Test
    fun parseEveningDateWithOffset_retainsOriginalDay() {
        // v1.9.4 bugfix verification: late evening message with offset does not roll over to next day
        val dt = TelegramDate.parse("2023-08-10T23:45:00+03:00")
        assertEquals(10, dt.dayOfMonth)
        assertEquals(23, dt.hour)
    }

    @Test
    fun formatTime_formatsHoursAndMinutes() {
        val dt = LocalDateTime.of(2023, 5, 14, 8, 5)
        assertEquals("08:05", TelegramDate.formatTime(dt))
    }
}
