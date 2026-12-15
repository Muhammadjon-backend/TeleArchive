package com.telearchive.app.model

import androidx.compose.ui.unit.IntSize
import com.telearchive.app.ui.components.inlineMessageTime
import com.telearchive.app.ui.screens.viewer.photoDecodeSize
import org.junit.Assert.*
import org.junit.Test

class MediaGeometryTest {
    @Test fun scalesPortraitAndWideMediaInsideBothLimits() {
        assertEquals(PreviewDimensions(170f, 340f), previewDimensions(600, 1200, 320f, 340f))
        assertEquals(PreviewDimensions(320f, 180f), previewDimensions(1920, 1080, 320f, 340f))
    }

    @Test fun videoBackedAnimationsCanBeIdentifiedFromLocalDocumentUris() {
        assertTrue(isVideoAttachment("", "content://provider/document/media%2Fclip.MP4"))
        assertTrue(isVideoAttachment("video/mp4", "content://provider/document/123"))
        assertFalse(isVideoAttachment("image/gif", "content://provider/document/clip.gif"))
    }

    @Test fun onlyShortSingleLineCanShareItsWidthWithTheTimestamp() {
        assertTrue(inlineMessageTime(46, 31, 8, 300, true))
        assertFalse(inlineMessageTime(282, 31, 8, 300, true))
        assertFalse(inlineMessageTime(246, 31, 8, 300, false))
    }

    @Test fun photoDecodeUsesBoundedScreenAndZoomSizes() {
        assertEquals(IntSize.Zero, photoDecodeSize(IntSize.Zero, zoomed = false))
        assertEquals(IntSize(720, 1280), photoDecodeSize(IntSize(720, 1280), zoomed = false))
        assertEquals(IntSize(1440, 2560), photoDecodeSize(IntSize(720, 1280), zoomed = true))
        assertEquals(1920, photoDecodeSize(IntSize(1220, 2712), zoomed = false).height)
        assertEquals(3072, photoDecodeSize(IntSize(2712, 1220), zoomed = true).width)
    }
}
