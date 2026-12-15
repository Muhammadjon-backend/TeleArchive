package com.telearchive.app.ui.screens.search

import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.ArrowBack
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Search
import androidx.compose.material3.FilterChip
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.FilterChipDefaults
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextFieldDefaults
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.runtime.snapshotFlow
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.model.SearchResultItem
import com.telearchive.app.model.SearchStatistics
import com.telearchive.app.ui.theme.LocalTelegramColors
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.delay
import kotlinx.coroutines.withContext

@Composable
fun SearchSheet(
    repository: ArchiveRepository,
    onClose: () -> Unit,
    onSelectResult: (Long) -> Unit,
    modifier: Modifier = Modifier
) {
    val colors = LocalTelegramColors.current
    var query by remember { mutableStateOf("") }
    var results by remember { mutableStateOf<List<SearchResultItem>>(emptyList()) }
    var stats by remember { mutableStateOf(SearchStatistics()) }
    var selectedSenderFilter by remember { mutableStateOf<String?>(null) }
    var isSearching by remember { mutableStateOf(false) }

    val listState = key(query, selectedSenderFilter) { rememberLazyListState() }
    LaunchedEffect(repository, query, selectedSenderFilter) {
        val trimmed = query.trim()
        if (trimmed.isEmpty()) {
            results = emptyList()
            stats = SearchStatistics()
            isSearching = false
            selectedSenderFilter = null
            return@LaunchedEffect
        }

        results = emptyList()
        isSearching = true
        delay(250)
        val sender = selectedSenderFilter
        val pageSize = 100
        val (page, counts) = withContext(Dispatchers.IO) {
            repository.search(trimmed, pageSize, sender = sender) to repository.searchCounts(trimmed)
        }
        results = page
        stats = counts
        isSearching = false
        var more = page.size == pageSize
        snapshotFlow { listState.layoutInfo.visibleItemsInfo.lastOrNull()?.index ?: -1 }.collect { index ->
            if (more && index >= results.size - 12) {
                val before = results.last().sequence
                val next = withContext(Dispatchers.IO) { repository.search(trimmed, pageSize, before, sender) }
                results = results + next
                more = next.size == pageSize
            }
        }
    }

    val displayResults = results

    Column(
        modifier = modifier
            .fillMaxSize()
            .background(colors.window)
    ) {
        // Top Search Bar
        Surface(
            color = colors.surface,
            shadowElevation = 2.dp
        ) {
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(horizontal = 8.dp, vertical = 6.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                IconButton(onClick = onClose) {
                    Icon(
                        imageVector = Icons.Default.ArrowBack,
                        contentDescription = "Назад",
                        tint = colors.text
                    )
                }

                OutlinedTextField(
                    value = query,
                    onValueChange = { selectedSenderFilter = null; query = it },
                    placeholder = { Text("Поиск по сообщениям…", color = colors.textMuted) },
                    singleLine = true,
                    colors = TextFieldDefaults.colors(
                        focusedContainerColor = Color.Transparent,
                        unfocusedContainerColor = Color.Transparent,
                        focusedIndicatorColor = Color.Transparent,
                        unfocusedIndicatorColor = Color.Transparent,
                        focusedTextColor = colors.text,
                        unfocusedTextColor = colors.text
                    ),
                    modifier = Modifier.weight(1f)
                )

                if (query.isNotEmpty()) {
                    IconButton(onClick = { query = "" }) {
                        Icon(
                            imageVector = Icons.Default.Close,
                            contentDescription = "Очистить",
                            tint = colors.textMuted
                        )
                    }
                }
            }
        }

        // Sender Statistics Chips (matching desktop v1.9.1)
        if (stats.total > 0) {
            Surface(
                color = colors.surface2,
                modifier = Modifier.fillMaxWidth()
            ) {
                Column(modifier = Modifier.padding(vertical = 6.dp)) {
                    Text(
                        text = "Всего найдено: ${stats.total}",
                        fontSize = 12.sp,
                        fontWeight = FontWeight.SemiBold,
                        color = colors.accentStrong,
                        modifier = Modifier.padding(horizontal = 16.dp, vertical = 2.dp)
                    )

                    LazyRow(
                        contentPadding = PaddingValues(horizontal = 12.dp),
                        horizontalArrangement = Arrangement.spacedBy(6.dp)
                    ) {
                        item {
                            FilterChip(
                                selected = selectedSenderFilter == null,
                                onClick = { selectedSenderFilter = null },
                                label = { Text("Все (${stats.total})", fontSize = 12.sp) }
                            )
                        }
                        items(stats.senders) { s ->
                            FilterChip(
                                selected = selectedSenderFilter == s.sender,
                                onClick = {
                                    selectedSenderFilter = if (selectedSenderFilter == s.sender) null else s.sender
                                },
                                label = { Text("${s.sender} (${s.count})", fontSize = 12.sp) }
                            )
                        }
                    }
                }
            }
        }

        // Search Results List
        if (isSearching) {
            Box(Modifier.fillMaxSize(), contentAlignment = Alignment.Center) { CircularProgressIndicator() }
        } else if (query.isNotBlank() && displayResults.isEmpty()) {
            Box(
                modifier = Modifier.fillMaxSize(),
                contentAlignment = Alignment.Center
            ) {
                Text(
                    text = "Ничего не найдено",
                    color = colors.textMuted,
                    fontSize = 15.sp
                )
            }
        } else {
            LazyColumn(
                state = listState,
                modifier = Modifier.fillMaxSize()
            ) {
                items(displayResults, key = { it.sequence }) { item ->
                    SearchResultRow(
                        item = item,
                        onClick = { onSelectResult(item.sequence) }
                    )
                }
            }
        }
    }
}

@Composable
fun SearchResultRow(
    item: SearchResultItem,
    onClick: () -> Unit
) {
    val colors = LocalTelegramColors.current

    Column(
        modifier = Modifier
            .fillMaxWidth()
            .clickable { onClick() }
            .padding(horizontal = 16.dp, vertical = 10.dp)
    ) {
        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceBetween
        ) {
            Text(
                text = item.displaySender,
                fontWeight = FontWeight.Bold,
                fontSize = 14.sp,
                color = colors.accentStrong
            )
            Text(
                text = item.dateText.take(10),
                fontSize = 12.sp,
                color = colors.textMuted
            )
        }

        Spacer(modifier = Modifier.height(2.dp))

        Text(
            text = if (item.text.isNotBlank()) item.text else "[${item.mediaType}]",
            fontSize = 13.sp,
            color = colors.text,
            maxLines = 2,
            overflow = TextOverflow.Ellipsis
        )
    }
}
