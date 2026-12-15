package com.telearchive.app.model

import org.junit.Assert.*
import org.junit.Test

class ArchiveLinksTest {
    @Test fun resolvesLegacyTelegramAndWebLinks() {
        val text = "Сайт t.me/archive_qa/12, источник https://example.org/p(a)."
        val links = ArchiveLinks.visible(text, emptyList())
        assertEquals(listOf("https://t.me/archive_qa/12", "https://example.org/p(a)"), links.map { it.url })
        assertEquals(listOf("t.me/archive_qa/12", "https://example.org/p(a)"),
            links.map { text.substring(it.start, it.start + it.length) })
    }

    @Test fun preservesAnExportedLinkLabelAndDiscardsInvalidSpans() {
        val text = "Открыть отчёт и www.example.org"
        val links = ArchiveLinks.visible(text, listOf(
            LinkItem(0, 13, "Открыть отчёт", "example.org/report"),
            LinkItem(15, Int.MAX_VALUE, "", "https://example.org")
        ))
        assertEquals(listOf("https://example.org/report", "https://www.example.org"), links.map { it.url })
    }

    @Test fun acceptsOnlySupportedDestinations() {
        assertEquals("mailto:qa@example.org", ArchiveLinks.target("mailto:qa@example.org"))
        assertEquals("tel:+998123456789", ArchiveLinks.target("tel:+998123456789"))
        assertEquals("tg://user?id=42", ArchiveLinks.target("tg://user?id=42"))
        assertNull(ArchiveLinks.target("intent://example.org"))
        assertNull(ArchiveLinks.target("javascript:alert(1)"))
        assertNull(ArchiveLinks.target("https:broken://example.org"))
        assertNull(ArchiveLinks.target("https://"))
    }
}
