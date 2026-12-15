package com.telearchive.app.ui.theme

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.Immutable
import androidx.compose.runtime.remember
import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.graphics.Color

@Immutable
data class TelegramColors(
    val window: Color,
    val chatBackground: Color,
    val surface: Color,
    val surface2: Color,
    val surfaceHover: Color,
    val line: Color,
    val text: Color,
    val textMuted: Color,
    val accent: Color,
    val accentStrong: Color,
    val incomingBubble: Color,
    val outgoingBubble: Color,
    val incomingText: Color,
    val outgoingText: Color,
    val highlight: Color,
    val datePillBackground: Color,
    val isLight: Boolean
)

val DarkTelegramColors = TelegramColors(
    window = Color(0xFF111923),
    chatBackground = Color(0xFF14202C),
    surface = Color(0xFF1A2735),
    surface2 = Color(0xFF233345),
    surfaceHover = Color(0xFF304459),
    line = Color(0xFF354659),
    text = Color(0xFFEEF5FC),
    textMuted = Color(0xFFA9BED0),
    accent = Color(0xFFABDAF0),
    accentStrong = Color(0xFF8CCCF2),
    incomingBubble = Color(0xFF263648),
    outgoingBubble = Color(0xFF284B61),
    incomingText = Color(0xFFEEF5FC),
    outgoingText = Color(0xFFF0F8FF),
    highlight = Color(0xFF3E607B),
    datePillBackground = Color(0xF2344C62),
    isLight = false
)

val LightTelegramColors = TelegramColors(
    window = Color(0xFFF3F8FB),
    chatBackground = Color(0xFFE5EDF4),
    surface = Color(0xFFFCFEFF),
    surface2 = Color(0xFFEEF4F9),
    surfaceHover = Color(0xFFDCEAF4),
    line = Color(0xFFCADAEA),
    text = Color(0xFF203345),
    textMuted = Color(0xFF4D6278),
    accent = Color(0xFF21678C),
    accentStrong = Color(0xFF1B5D83),
    incomingBubble = Color(0xFFFCFEFF),
    outgoingBubble = Color(0xFFD9EBF7),
    incomingText = Color(0xFF203345),
    outgoingText = Color(0xFF203345),
    highlight = Color(0xFFC5E1F2),
    datePillBackground = Color(0xEB39566E),
    isLight = true
)

val LocalTelegramColors = staticCompositionLocalOf { DarkTelegramColors }

@Composable
fun TeleArchiveTheme(
    darkTheme: Boolean = true,
    content: @Composable () -> Unit
) {
    val tgColors = if (darkTheme) DarkTelegramColors else LightTelegramColors
    val m3Scheme = remember(tgColors) {
        val base = if (darkTheme) darkColorScheme() else lightColorScheme()
        base.copy(
            primary = tgColors.accentStrong,
            onPrimary = if (darkTheme) Color(0xFF132D3E) else Color.White,
            primaryContainer = tgColors.outgoingBubble,
            onPrimaryContainer = tgColors.outgoingText,
            secondary = tgColors.accent,
            secondaryContainer = tgColors.surfaceHover,
            onSecondaryContainer = tgColors.text,
            background = tgColors.chatBackground,
            surface = tgColors.surface,
            onBackground = tgColors.text,
            onSurface = tgColors.text,
            onSurfaceVariant = tgColors.textMuted,
            surfaceVariant = tgColors.surface2,
            surfaceContainer = tgColors.surface2,
            surfaceContainerHigh = tgColors.surface2,
            outline = tgColors.line,
            outlineVariant = tgColors.line
        )
    }

    androidx.compose.runtime.CompositionLocalProvider(
        LocalTelegramColors provides tgColors
    ) {
        MaterialTheme(
            colorScheme = m3Scheme,
            typography = ArchiveTypography,
            content = content
        )
    }
}
