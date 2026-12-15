package com.telearchive.app.ui.theme

import androidx.compose.material3.Typography
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.sp

internal val ArchiveTypography = Typography(
    titleLarge = archiveText(21, 27, FontWeight.SemiBold),
    titleMedium = archiveText(17, 22, FontWeight.SemiBold),
    titleSmall = archiveText(15, 19, FontWeight.Medium),
    bodyLarge = archiveText(16, 22),
    bodyMedium = archiveText(14, 20),
    bodySmall = archiveText(12, 16),
    labelLarge = archiveText(14, 18, FontWeight.Medium),
    labelMedium = archiveText(12, 16, FontWeight.Medium),
    labelSmall = archiveText(11, 15, FontWeight.Medium)
)

private fun archiveText(size: Int, lineHeight: Int, weight: FontWeight = FontWeight.Normal) =
    TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = weight,
        fontSize = size.sp,
        lineHeight = lineHeight.sp,
        letterSpacing = 0.sp
    )
