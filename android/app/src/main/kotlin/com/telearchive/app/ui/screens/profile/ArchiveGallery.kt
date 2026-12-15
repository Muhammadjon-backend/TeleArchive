package com.telearchive.app.ui.screens.profile

import androidx.compose.animation.AnimatedVisibility
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.gestures.calculateCentroid
import androidx.compose.foundation.gestures.calculateZoom
import androidx.compose.foundation.gestures.detectVerticalDragGestures
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.grid.GridCells
import androidx.compose.foundation.lazy.grid.LazyGridState
import androidx.compose.foundation.lazy.grid.LazyVerticalGrid
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.UnfoldMore
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.input.pointer.PointerEventPass
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.unit.dp
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.model.GalleryIndex
import com.telearchive.app.model.MediaItem
import com.telearchive.app.ui.components.prefetchGalleryThumbnails
import com.telearchive.app.ui.screens.calendar.GalleryCalendarDialog
import com.telearchive.app.ui.theme.LocalTelegramColors
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.withContext
import java.time.LocalDate
import java.time.format.DateTimeFormatter
import java.util.Locale
import kotlin.math.abs
import kotlin.math.roundToInt

private const val PAGE_SIZE = ArchiveRepository.GALLERY_PAGE_SIZE
private val railDate = DateTimeFormatter.ofPattern("d MMM yy", Locale.forLanguageTag("ru"))

@Composable
internal fun ArchiveGallery(
    repository: ArchiveRepository,
    category: String,
    grid: LazyGridState,
    columns: Int,
    list: Boolean,
    visible: Boolean,
    onPinch: (Int, Offset) -> Unit,
    content: @Composable (MediaItem, Boolean) -> Unit
) {
    val context = LocalContext.current
    val colors = LocalTelegramColors.current
    val seed by produceState(repository.cachedGalleryFirstPage(category), repository, category) {
        if (value == null) value = withContext(Dispatchers.IO) { repository.galleryFirstPage(category) }
    }
    val index by produceState(repository.cachedGalleryIndex(category), repository, category) {
        if (value == null) value = withContext(Dispatchers.IO) { repository.galleryIndex(category) }
    }
    val pages = remember(repository, category) { mutableStateMapOf<Int, List<MediaItem>>() }
    val total = index?.size ?: seed?.size ?: 0
    val pinch by rememberUpdatedState(onPinch)
    val currentColumns by rememberUpdatedState(columns)
    var showSpinner by remember(category) { mutableStateOf(false) }
    var calendarOpen by remember(category) { mutableStateOf(false) }
    var calendarFocus by remember(category) { mutableStateOf<LocalDate?>(null) }

    fun itemAt(position: Int): MediaItem? = seed?.getOrNull(position) ?: pages[position / PAGE_SIZE]?.getOrNull(position % PAGE_SIZE)

    LaunchedEffect(category) {
        delay(140)
        showSpinner = true
    }
    val timeline = index
    LaunchedEffect(timeline, grid) {
        if (timeline == null || timeline.size <= PAGE_SIZE) return@LaunchedEffect
        val lastPage = (timeline.size - 1) / PAGE_SIZE
        snapshotFlow {
            val visibleItems = grid.layoutInfo.visibleItemsInfo
            val first = (visibleItems.firstOrNull()?.index ?: grid.firstVisibleItemIndex) / PAGE_SIZE
            val last = (visibleItems.lastOrNull()?.index ?: grid.firstVisibleItemIndex) / PAGE_SIZE
            first.coerceAtMost(lastPage)..last.coerceAtMost(lastPage)
        }.collectLatest { shown ->
            val needed = shown.toList() + listOf(shown.last + 1, shown.first - 1)
            for (page in needed) {
                if (page !in 1..lastPage || page in pages) continue
                val start = page * PAGE_SIZE
                val end = minOf(start + PAGE_SIZE, timeline.size) - 1
                val loaded = withContext(Dispatchers.IO) {
                    repository.galleryWindow(category, timeline.sequenceAt(start), timeline.sequenceAt(end))
                }
                pages[page] = loaded
            }
            pages.keys.filter { it !in (shown.first - 2)..(shown.last + 2) }.forEach { pages.remove(it) }
        }
    }
    LaunchedEffect(repository, category, visible, list, grid) {
        if (!visible || list) return@LaunchedEffect
        var previousFirst = 0
        snapshotFlow {
            val shown = grid.layoutInfo.visibleItemsInfo
            val first = shown.firstOrNull()?.index ?: 0
            val last = shown.lastOrNull()?.index ?: 0
            val startBatch = first / 16 * 16
            val endBatch = (last / 16 + 1) * 16
            Triple(startBatch, ((startBatch - 24).coerceAtLeast(0) until startBatch).mapNotNull(::itemAt),
                (endBatch until endBatch + 42).mapNotNull(::itemAt))
        }.collectLatest { (first, before, after) ->
            val nearby = if (first >= previousFirst) after + before.takeLast(8) else before.asReversed() + after.take(12)
            previousFirst = first
            prefetchGalleryThumbnails(context, repository, nearby)
        }
    }
    val activeGif by remember(grid, category) {
        derivedStateOf {
            if (category != "animation" || grid.isScrollInProgress) return@derivedStateOf null
            val layout = grid.layoutInfo
            val middle = (layout.viewportStartOffset + layout.viewportEndOffset) / 2
            layout.visibleItemsInfo.minByOrNull { abs(it.offset.y + it.size.height / 2 - middle) }?.key
        }
    }

    Box(Modifier.fillMaxSize()) {
        if (total == 0) {
            Box(Modifier.fillMaxSize(), contentAlignment = Alignment.Center) {
                if (seed == null && showSpinner) CircularProgressIndicator(Modifier.size(23.dp), strokeWidth = 2.dp)
                if (seed != null) Text("В этом разделе пока пусто", color = colors.textMuted)
            }
        } else {
            val gestures = if (list) Modifier else Modifier.pointerInput(category) {
                awaitEachGesture {
                    awaitFirstDown(requireUnconsumed = false, pass = PointerEventPass.Initial)
                    var initialColumns = 0
                    var zoom = 1f
                    do {
                        val event = awaitPointerEvent(PointerEventPass.Initial)
                        val count = event.changes.count { it.pressed }
                        if (count > 1) {
                            if (initialColumns == 0) initialColumns = currentColumns
                            zoom = (zoom * event.calculateZoom()).coerceIn(.25f, 4f)
                            val next = (initialColumns / zoom).roundToInt().coerceIn(2, 6)
                            if (next != currentColumns) pinch(next, event.calculateCentroid())
                        }
                        if (initialColumns > 0) event.changes.forEach { it.consume() }
                    } while (event.changes.any { it.pressed })
                }
            }
            LazyVerticalGrid(
                columns = GridCells.Fixed(columns),
                state = grid,
                modifier = Modifier.fillMaxSize().then(gestures),
                contentPadding = PaddingValues(start = if (list) 10.dp else 4.dp, end = 15.dp, top = 5.dp, bottom = 7.dp),
                verticalArrangement = Arrangement.spacedBy(if (list) 8.dp else 4.dp),
                horizontalArrangement = Arrangement.spacedBy(4.dp)
            ) {
                items(total, key = { timeline?.sequenceAt(it) ?: checkNotNull(seed)[it].sequence },
                    contentType = { if (list) "list" else "tile" }) { position ->
                    val item = itemAt(position)
                    if (item != null) content(item, visible && activeGif == item.sequence) else {
                        Box((if (list) Modifier.fillMaxWidth().height(78.dp) else Modifier.aspectRatio(1f))
                            .clip(RoundedCornerShape(8.dp)).background(colors.surface2))
                    }
                }
            }
        }

        if (timeline != null && timeline.size > 0 && timeline.dateRange != null) {
            GalleryFastScroll(timeline, grid, columns, onCalendar = { focus ->
                calendarFocus = focus
                calendarOpen = true
            }, modifier = Modifier.align(Alignment.CenterEnd))
            if (calendarOpen) GalleryCalendarDialog(timeline, calendarFocus, onDismiss = { calendarOpen = false }) { sequence ->
                val position = timeline.positionOf(sequence)
                if (position >= 0) grid.requestScrollToItem(position)
                calendarOpen = false
            }
        }
    }
}

internal fun preserveGalleryFocus(grid: LazyGridState, columns: Int, next: Int, point: Offset?) {
    val layout = grid.layoutInfo
    val focus = point?.takeIf { it != Offset.Unspecified } ?: Offset(layout.viewportSize.width / 2f, layout.viewportSize.height / 2f)
    val y = focus.y + layout.viewportStartOffset
    val item = layout.visibleItemsInfo.minByOrNull {
        abs(focus.x - focus.x.coerceIn(it.offset.x.toFloat(), (it.offset.x + it.size.width).toFloat())) +
            abs(y - y.coerceIn(it.offset.y.toFloat(), (it.offset.y + it.size.height).toFloat()))
    } ?: return
    val fraction = ((y - item.offset.y) / item.size.height.coerceAtLeast(1)).coerceIn(0f, 1f)
    val gap = layout.mainAxisItemSpacing
    val newHeight = ((item.size.height + gap).toFloat() * columns / next - gap).coerceAtLeast(1f)
    grid.requestScrollToItem(item.index, (newHeight * fraction - y).roundToInt())
}

@Composable
private fun GalleryFastScroll(
    index: GalleryIndex,
    grid: LazyGridState,
    columns: Int,
    onCalendar: (LocalDate?) -> Unit,
    modifier: Modifier = Modifier
) {
    val colors = LocalTelegramColors.current
    val density = LocalDensity.current
    var dragPosition by remember(index) { mutableStateOf<Int?>(null) }
    var showDate by remember(index) { mutableStateOf(false) }
    val last = (index.size - 1).coerceAtLeast(1)
    val pos by remember(index, grid) {
        derivedStateOf { dragPosition ?: grid.firstVisibleItemIndex.coerceIn(0, index.size - 1) }
    }
    val fraction by remember(index, grid) {
        derivedStateOf {
            when {
                dragPosition != null -> pos.toFloat() / last
                !grid.canScrollBackward -> 0f
                !grid.canScrollForward -> 1f
                else -> pos.toFloat() / last
            }
        }
    }
    val date = index.dateAt(pos)
    LaunchedEffect(grid, index) {
        snapshotFlow { grid.isScrollInProgress || dragPosition != null }.collectLatest { moving ->
            if (moving) showDate = true else {
                delay(2300)
                showDate = false
            }
        }
    }

    BoxWithConstraints(modifier.fillMaxHeight().padding(top = 7.dp, bottom = 7.dp, end = 4.dp)) {
        val trackPx = with(density) { (maxHeight - 41.dp).coerceAtLeast(0.dp).toPx() }
        // Detect the drag in the stationary track's coordinates while the handle moves.
        Box(Modifier.fillMaxHeight().pointerInput(index, grid, columns, trackPx) {
            val halfHandle = 20.5.dp.toPx()
            var grabOffset = 0f
            detectVerticalDragGestures(
                onDragStart = { point ->
                    grabOffset = (point.y - (fraction * trackPx + halfHandle))
                        .takeIf { abs(it) <= halfHandle } ?: 0f
                    dragPosition = pos
                },
                onDragEnd = { dragPosition = null },
                onDragCancel = { dragPosition = null },
                onVerticalDrag = { change, _ ->
                    change.consume()
                    val progress = (change.position.y - grabOffset - halfHandle) / trackPx.coerceAtLeast(1f)
                    val target = (progress.coerceIn(0f, 1f) * last).roundToInt().coerceAtMost(index.size - 1)
                    val row = target / columns * columns
                    if (row != dragPosition) {
                        dragPosition = row
                        grid.requestScrollToItem(row)
                    }
                }
            )
        }) {
            Row(
                Modifier.align(Alignment.TopEnd).offset { IntOffset(0, (trackPx * fraction).roundToInt()) }.height(41.dp),
                horizontalArrangement = Arrangement.spacedBy(4.dp), verticalAlignment = Alignment.CenterVertically
            ) {
                AnimatedVisibility(showDate && date != null) {
                    val displayed = date?.format(railDate).orEmpty()
                    Text(displayed, color = colors.text, style = MaterialTheme.typography.labelMedium,
                        modifier = Modifier.clip(RoundedCornerShape(16.dp)).background(colors.surface)
                            .clickable(role = Role.Button, onClickLabel = "Открыть календарь медиа") { onCalendar(date) }
                            .padding(horizontal = 10.dp, vertical = 9.dp))
                }
                Box(
                    Modifier.width(29.dp).fillMaxHeight().clip(RoundedCornerShape(14.dp)).background(colors.surface)
                        .semantics { contentDescription = "Календарь медиа" }
                        .clickable(role = Role.Button) { onCalendar(date) },
                    contentAlignment = Alignment.Center
                ) {
                    Icon(Icons.Default.UnfoldMore, null, tint = colors.accentStrong, modifier = Modifier.size(17.dp))
                }
            }
        }
    }
}
