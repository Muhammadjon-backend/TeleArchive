package com.telearchive.app.ui.components

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.layout.FirstBaseline
import androidx.compose.ui.layout.LastBaseline
import androidx.compose.ui.layout.Layout
import androidx.compose.ui.platform.LocalWindowInfo
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.text.AnnotatedString
import androidx.compose.ui.text.rememberTextMeasurer
import androidx.compose.ui.unit.Constraints
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.LayoutDirection
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

@Composable
fun chatMediaWidth(): Dp = with(LocalDensity.current) {
    val pixels = LocalWindowInfo.current.containerSize.width
    if (pixels <= 0) 300.dp else (pixels.toDp() * 0.82f).coerceIn(120.dp, 354.dp)
}

internal fun inlineMessageTime(textWidth: Int, timeWidth: Int, gap: Int, available: Int, singleLine: Boolean): Boolean =
    singleLine && textWidth + timeWidth + gap <= available

@Composable
fun MessageTextAndTime(text: AnnotatedString, time: String, color: Color, timeColor: Color, modifier: Modifier = Modifier) {
    val style = MaterialTheme.typography.bodyLarge
    val textMeasurer = rememberTextMeasurer(cacheSize = 2)
    Layout(
        modifier = modifier,
        content = {
            Text(text, color = color, style = style)
            if (time.isNotEmpty()) Text(time, color = timeColor, fontSize = 10.sp, maxLines = 1, softWrap = false)
        }
    ) { children, incoming ->
        val loose = Constraints(maxWidth = incoming.maxWidth, maxHeight = incoming.maxHeight)
        val copy = children[0].measure(loose)
        if (time.isEmpty()) return@Layout layout(
            copy.width.coerceAtLeast(incoming.minWidth), copy.height.coerceAtLeast(incoming.minHeight)
        ) { copy.placeRelative(0, 0) }
        val stamp = children[1].measure(loose)
        val gap = 7.dp.roundToPx()
        val singleLine = copy[FirstBaseline] == copy[LastBaseline]
        val fitsBesideText = inlineMessageTime(copy.width, stamp.width, gap, incoming.maxWidth, singleLine)
        val width = (if (fitsBesideText) copy.width + stamp.width + gap else maxOf(copy.width, stamp.width))
            .coerceIn(incoming.minWidth, incoming.maxWidth)
        val fitsLastLine = if (singleLine) false else {
            val lines = textMeasurer.measure(text, style, constraints = loose)
            if (layoutDirection == LayoutDirection.Ltr) {
                lines.getLineRight(lines.lineCount - 1) <= width - stamp.width - gap
            } else {
                width - copy.width + lines.getLineLeft(lines.lineCount - 1) >= stamp.width + gap
            }
        }
        val baseline = copy[LastBaseline]
        val stampBaseline = stamp[FirstBaseline]
        val stampY = when {
            !fitsBesideText && !fitsLastLine -> copy.height
            baseline >= 0 && stampBaseline >= 0 -> (baseline - stampBaseline).coerceAtLeast(0)
            else -> (copy.height - stamp.height).coerceAtLeast(0)
        }
        val height = maxOf(copy.height, stampY + stamp.height).coerceIn(incoming.minHeight, incoming.maxHeight)
        layout(width, height) {
            copy.placeRelative(0, 0)
            stamp.placeRelative(width - stamp.width, stampY)
        }
    }
}
