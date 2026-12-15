package com.telearchive.app.ui.screens.calendar

import androidx.compose.animation.AnimatedContent
import androidx.compose.animation.core.tween
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.togetherWith
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowLeft
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.filled.ArrowDropDown
import androidx.compose.material.icons.filled.Close
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.ModalBottomSheet
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.rememberModalBottomSheetState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.produceState
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.paneTitle
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.model.CalendarDayItem
import com.telearchive.app.model.GalleryIndex
import com.telearchive.app.ui.components.ArchivePreviewImage
import com.telearchive.app.ui.theme.LocalTelegramColors
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.time.LocalDate
import java.time.YearMonth
import java.time.format.DateTimeFormatter
import java.time.temporal.ChronoUnit
import java.util.Locale

private val russian = Locale.forLanguageTag("ru")
private val monthTitle = DateTimeFormatter.ofPattern("LLLL yyyy", russian)
private val monthName = DateTimeFormatter.ofPattern("LLL", russian)
private val fullDay = DateTimeFormatter.ofPattern("d MMMM yyyy", russian)
private val weekdays = listOf("Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс")

@Composable
fun CalendarDialog(
    repository: ArchiveRepository,
    initialDate: LocalDate?,
    onDismiss: () -> Unit,
    onSelectSequence: (Long) -> Unit
) {
    val archiveRange by produceState<ClosedRange<LocalDate>?>(null, repository, initialDate) {
        val range = withContext(Dispatchers.IO) { repository.calendarRange() }
        val focused = initialDate ?: range?.endInclusive ?: LocalDate.now()
        value = minOf(range?.start ?: focused, focused)..maxOf(range?.endInclusive ?: focused, focused)
    }
    DateCalendarSheet(archiveRange, initialDate, "Календарь архива", repository, onDismiss, onSelectSequence,
        loadDays = { start, end -> withContext(Dispatchers.IO) { repository.calendarDays(start.toString(), end.toString(), false) } },
        loadPreviews = { days -> withContext(Dispatchers.IO) { repository.calendarPreviews(days) } })
}

@Composable
internal fun GalleryCalendarDialog(
    index: GalleryIndex,
    initialDate: LocalDate?,
    onDismiss: () -> Unit,
    onSelectSequence: (Long) -> Unit
) {
    val range = index.dateRange ?: return
    DateCalendarSheet(range, initialDate, "Календарь медиа", index, onDismiss, onSelectSequence,
        loadDays = index::calendarDays)
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
private fun DateCalendarSheet(
    range: ClosedRange<LocalDate>?,
    initialDate: LocalDate?,
    title: String,
    calendarKey: Any,
    onDismiss: () -> Unit,
    onSelectSequence: (Long) -> Unit,
    loadDays: suspend (LocalDate, LocalDate) -> List<CalendarDayItem>,
    loadPreviews: (suspend (List<CalendarDayItem>) -> List<CalendarDayItem>)? = null
) {
    val colors = LocalTelegramColors.current
    val sheet = rememberModalBottomSheetState(skipPartiallyExpanded = true)
    ModalBottomSheet(
        onDismissRequest = onDismiss,
        sheetState = sheet,
        shape = RoundedCornerShape(topStart = 26.dp, topEnd = 26.dp),
        containerColor = colors.surface,
        contentColor = colors.text
    ) {
        if (range == null) {
            Box(Modifier.fillMaxWidth().height(330.dp), contentAlignment = Alignment.Center) {
                CircularProgressIndicator(Modifier.size(22.dp), strokeWidth = 2.dp)
            }
        } else {
            CalendarContents(
                range, initialDate?.coerceIn(range) ?: range.endInclusive, title, calendarKey,
                loadDays, loadPreviews, onDismiss, onSelectSequence,
                Modifier.align(Alignment.CenterHorizontally)
            )
        }
    }
}

@Composable
private fun CalendarContents(
    range: ClosedRange<LocalDate>,
    focusDate: LocalDate,
    title: String,
    calendarKey: Any,
    loadDays: suspend (LocalDate, LocalDate) -> List<CalendarDayItem>,
    loadPreviews: (suspend (List<CalendarDayItem>) -> List<CalendarDayItem>)?,
    onDismiss: () -> Unit,
    onSelectSequence: (Long) -> Unit,
    modifier: Modifier
) {
    val colors = LocalTelegramColors.current
    val scope = rememberCoroutineScope()
    val first = YearMonth.from(range.start)
    val last = YearMonth.from(range.endInclusive)
    val initial = ChronoUnit.MONTHS.between(first, YearMonth.from(focusDate)).toInt()
    val months = ChronoUnit.MONTHS.between(first, last).toInt() + 1
    val pager = rememberPagerState(initialPage = initial) { months }
    val month = first.plusMonths(pager.currentPage.toLong())
    var choosingMonth by remember { mutableStateOf(false) }

    Column(
        modifier.widthIn(max = 430.dp).fillMaxWidth().verticalScroll(rememberScrollState())
            .padding(start = 14.dp, end = 14.dp, bottom = 14.dp)
            .semantics { paneTitle = title }
    ) {
        Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
            IconButton(onClick = {
                scope.launch { pager.animateScrollToPage((pager.currentPage - 1).coerceAtLeast(0)) }
            }, enabled = !choosingMonth && pager.currentPage > 0) {
                Icon(Icons.AutoMirrored.Filled.KeyboardArrowLeft, "Предыдущий месяц")
            }
            TextButton(
                onClick = { choosingMonth = !choosingMonth },
                modifier = Modifier.weight(1f).semantics { contentDescription = "Выбрать месяц и год" }
            ) {
                Text(
                    if (choosingMonth) "Месяц и год" else month.format(monthTitle).replaceFirstChar { it.titlecase(russian) },
                    style = MaterialTheme.typography.titleMedium,
                    maxLines = 1
                )
                Icon(Icons.Default.ArrowDropDown, null, Modifier.size(18.dp))
            }
            IconButton(onClick = {
                scope.launch { pager.animateScrollToPage((pager.currentPage + 1).coerceAtMost(months - 1)) }
            }, enabled = !choosingMonth && pager.currentPage < months - 1) {
                Icon(Icons.AutoMirrored.Filled.KeyboardArrowRight, "Следующий месяц")
            }
            IconButton(onClick = onDismiss) {
                Icon(Icons.Default.Close, "Закрыть календарь", tint = colors.textMuted)
            }
        }
        AnimatedContent(
            targetState = choosingMonth,
            transitionSpec = { fadeIn(tween(140)) togetherWith fadeOut(tween(105)) },
            label = "calendarNavigation"
        ) { picker ->
            if (picker) {
                MonthPicker(first, last, month) { selected ->
                    pager.requestScrollToPage(ChronoUnit.MONTHS.between(first, selected).toInt())
                    choosingMonth = false
                }
            } else {
                Column {
                    Row(Modifier.fillMaxWidth().padding(vertical = 7.dp)) {
                        for (label in weekdays) Text(
                            label, style = MaterialTheme.typography.labelSmall, color = colors.textMuted,
                            textAlign = TextAlign.Center, modifier = Modifier.weight(1f)
                        )
                    }
                    HorizontalPager(state = pager, key = { it }, modifier = Modifier.fillMaxWidth()) { page ->
                        CalendarMonth(calendarKey, first.plusMonths(page.toLong()), focusDate, loadDays, loadPreviews) { sequence ->
                            onSelectSequence(sequence)
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun CalendarMonth(
    calendarKey: Any,
    month: YearMonth,
    focusDate: LocalDate,
    loadDays: suspend (LocalDate, LocalDate) -> List<CalendarDayItem>,
    loadPreviews: (suspend (List<CalendarDayItem>) -> List<CalendarDayItem>)?,
    onSelect: (Long) -> Unit
) {
    val firstDay = month.atDay(1)
    val gridStart = remember(month) { firstDay.minusDays((firstDay.dayOfWeek.value - 1).toLong()) }
    val days by produceState<Map<String, CalendarDayItem>>(emptyMap(), calendarKey, month) {
        val anchors = loadDays(gridStart, gridStart.plusDays(42))
        value = anchors.associateBy(CalendarDayItem::date)
        if (anchors.isNotEmpty() && loadPreviews != null) {
            val previews = loadPreviews(anchors)
            value = previews.associateBy(CalendarDayItem::date)
        }
    }
    Column(Modifier.fillMaxWidth()) {
        repeat(6) { week ->
            Row(Modifier.fillMaxWidth()) {
                repeat(7) { weekday ->
                    val date = gridStart.plusDays((week * 7 + weekday).toLong())
                    val item = days[date.toString()]
                    CalendarCell(date, item, date == focusDate, YearMonth.from(date) == month, Modifier.weight(1f)) {
                        item?.let { onSelect(it.sequence) }
                    }
                }
            }
        }
    }
}

@Composable
private fun CalendarCell(
    date: LocalDate,
    item: CalendarDayItem?,
    focused: Boolean,
    inMonth: Boolean,
    modifier: Modifier,
    onClick: () -> Unit
) {
    val colors = LocalTelegramColors.current
    val preview = item?.previewPath.orEmpty()
    val shape = RoundedCornerShape(15.dp)
    val background = when {
        focused && preview.isBlank() -> colors.accentStrong
        item != null -> colors.surface2
        else -> Color.Transparent
    }
    val ink = when {
        preview.isNotBlank() -> Color.White
        focused -> MaterialTheme.colorScheme.onPrimary
        item != null && inMonth -> colors.text
        item != null -> colors.textMuted
        else -> colors.textMuted.copy(alpha = .58f)
    }
    Box(
        modifier.heightIn(min = 45.dp).padding(2.dp).clip(shape).background(background)
            .then(if (focused) Modifier.border(2.dp, colors.accentStrong, shape) else Modifier)
            .semantics { contentDescription = date.format(fullDay) }
            .clickable(enabled = item != null, role = Role.Button,
                onClickLabel = "Перейти к первому сообщению", onClick = onClick),
        contentAlignment = Alignment.Center
    ) {
        if (preview.isNotBlank()) {
            ArchivePreviewImage(preview, null, Modifier.matchParentSize(), edgeDp = 55)
            Box(Modifier.matchParentSize().background(Color.Black.copy(alpha = if (inMonth) .43f else .62f)))
            if (focused) Box(Modifier.matchParentSize().border(2.dp, colors.accentStrong, shape))
        }
        Text(
            date.dayOfMonth.toString(), style = MaterialTheme.typography.bodyMedium,
            color = ink, fontWeight = if (item != null || focused) FontWeight.SemiBold else FontWeight.Normal
        )
    }
}

@Composable
private fun MonthPicker(first: YearMonth, last: YearMonth, current: YearMonth, onSelect: (YearMonth) -> Unit) {
    val colors = LocalTelegramColors.current
    var year by remember { mutableStateOf(current.year) }
    var selectingYear by remember { mutableStateOf(false) }
    Column(Modifier.fillMaxWidth()) {
        Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
            IconButton(onClick = { year-- }, enabled = year > first.year) {
                Icon(Icons.AutoMirrored.Filled.KeyboardArrowLeft, "Предыдущий год")
            }
            TextButton(
                onClick = { selectingYear = true },
                modifier = Modifier.weight(1f).semantics { contentDescription = "Выбрать год $year" }
            ) {
                Text(year.toString(), style = MaterialTheme.typography.titleMedium)
                Icon(Icons.Default.ArrowDropDown, null, Modifier.size(18.dp))
            }
            IconButton(onClick = { year++ }, enabled = year < last.year) {
                Icon(Icons.AutoMirrored.Filled.KeyboardArrowRight, "Следующий год")
            }
        }
        for (row in (1..12).chunked(3)) {
            Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.spacedBy(5.dp)) {
                for (number in row) {
                    val month = YearMonth.of(year, number)
                    TextButton(
                        onClick = { onSelect(month) },
                        enabled = month in first..last,
                        modifier = Modifier.weight(1f).padding(vertical = 2.dp)
                            .clip(RoundedCornerShape(14.dp))
                            .background(if (month == current) colors.surfaceHover else Color.Transparent)
                            .semantics { contentDescription = month.format(monthTitle).replaceFirstChar { it.titlecase(russian) } }
                    ) {
                        Text(month.format(monthName).replaceFirstChar { it.titlecase(russian) }, maxLines = 1)
                    }
                }
            }
        }
    }
    if (selectingYear) {
        val years = remember(first, last) { (last.year downTo first.year).toList() }
        AlertDialog(
            onDismissRequest = { selectingYear = false },
            title = { Text("Год") },
            text = {
                LazyColumn(
                    modifier = Modifier.fillMaxWidth().heightIn(max = 280.dp),
                    state = rememberLazyListState(initialFirstVisibleItemIndex = years.indexOf(year).coerceAtLeast(0))
                ) {
                    items(years) { candidate ->
                        TextButton(
                            onClick = { year = candidate; selectingYear = false },
                            modifier = Modifier.fillMaxWidth()
                                .background(if (candidate == year) colors.surface2 else Color.Transparent)
                        ) { Text(candidate.toString()) }
                    }
                }
            },
            confirmButton = { TextButton(onClick = { selectingYear = false }) { Text("Отмена") } }
        )
    }
}
