package com.telearchive.app.model

import java.util.Locale

object ArchiveLinks {
    private val inText = Regex("""(?i)(?<![\p{L}\p{N}_@])(?:https?://|tg://|www\.|t\.me/|telegram\.me/)[^\s<>"“”]+""")
    private val bareDomain = Regex("""(?i)^[\p{L}\p{N}](?:[\p{L}\p{N}-]*[\p{L}\p{N}])?(?:\.[\p{L}\p{N}](?:[\p{L}\p{N}-]*[\p{L}\p{N}])?)+(?:[/:?#].*)?$""")

    fun target(value: String): String? {
        val raw = value.trim()
        if (raw.isEmpty() || raw.any { it.isWhitespace() || it.isISOControl() }) return null
        val scheme = raw.substringBefore(':', "").lowercase(Locale.ROOT)
        return when (scheme) {
            "http", "https", "tg" -> raw.takeIf {
                it.startsWith("$scheme://", ignoreCase = true) &&
                    it.substringAfter("://", "").substringBefore('/').substringBefore('?').substringBefore('#').isNotBlank()
            }
            "mailto" -> raw.takeIf { '@' in it.substringAfter(':') }
            "tel" -> raw.takeIf { it.substringAfter(':').any(Char::isDigit) }
            else -> when {
                raw.startsWith("//") && bareDomain.matches(raw.drop(2)) -> "https:$raw"
                bareDomain.matches(raw) -> "https://$raw"
                else -> null
            }
        }
    }

    fun visible(text: String, exported: List<LinkItem>): List<LinkItem> {
        val links = exported.sortedBy { it.start }.mapNotNull { link ->
            val url = target(link.url)
            if (url == null || link.start !in text.indices || link.length !in 1..(text.length - link.start)) null
            else link.copy(url = url)
        }.toMutableList()
        for (match in inText.findAll(text)) {
            var label = match.value.trimEnd('.', ',', '!', '?', ';', ':', ']', '}')
            while (label.endsWith(')') && label.count { it == ')' } > label.count { it == '(' }) label = label.dropLast(1)
            val start = match.range.first
            val end = start + label.length
            if (links.any { start < it.start + it.length && end > it.start }) continue
            target(label)?.let { links.add(LinkItem(start, label.length, label, it)) }
        }
        var end = 0
        return links.sortedBy { it.start }.filter {
            if (it.start < end) false else { end = it.start + it.length; true }
        }
    }
}
