package com.telearchive.app.ui.screens.drawer

import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.Bookmark
import androidx.compose.material.icons.filled.Chat
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.DarkMode
import androidx.compose.material.icons.filled.LightMode
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Surface
import androidx.compose.material3.Tab
import androidx.compose.material3.TabRow
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.telearchive.app.model.ArchiveEntry
import com.telearchive.app.ui.theme.LocalTelegramColors
import java.text.NumberFormat
import java.util.Locale

@Composable
fun ArchiveDrawer(
    archives: List<ArchiveEntry>,
    activeArchivePath: String,
    isSavedMessagesTab: Boolean,
    onTabSelected: (Boolean) -> Unit,
    onSelectArchive: (ArchiveEntry) -> Unit,
    onRemoveArchive: (ArchiveEntry) -> Unit,
    onAddArchiveClick: () -> Unit,
    isDarkTheme: Boolean,
    onToggleTheme: () -> Unit,
    interfaceScale: Float,
    onScaleChange: (Float) -> Unit,
    modifier: Modifier = Modifier
) {
    val colors = LocalTelegramColors.current
    val filteredArchives = archives.filter { it.isSavedMessages == isSavedMessagesTab }

    Column(
        modifier = modifier
            .fillMaxHeight()
            .width(320.dp)
            .background(colors.surface)
    ) {
        // Top Header
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 16.dp, vertical = 14.dp),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.CenterVertically
        ) {
            Text(
                text = "TeleArchive",
                fontSize = 18.sp,
                fontWeight = FontWeight.Bold,
                color = colors.text
            )

            Row(verticalAlignment = Alignment.CenterVertically) {
                var showScale by remember { mutableStateOf(false) }
                Box {
                    TextButton(onClick = { showScale = true }) {
                        Text("Аа", color = colors.accentStrong)
                    }
                    DropdownMenu(expanded = showScale, onDismissRequest = { showScale = false }) {
                        for (percent in listOf(85, 100, 115, 130)) {
                            DropdownMenuItem(
                                text = { Text(if ((interfaceScale * 100 + 0.5f).toInt() == percent) "$percent% ✓" else "$percent%") },
                                onClick = { onScaleChange(percent / 100f); showScale = false }
                            )
                        }
                    }
                }
                IconButton(onClick = onToggleTheme) {
                    Icon(
                        imageVector = if (isDarkTheme) Icons.Default.LightMode else Icons.Default.DarkMode,
                        contentDescription = "Сменить тему",
                        tint = colors.accentStrong
                    )
                }
            }
        }

        // Tabs: Чаты / Избранное
        TabRow(
            selectedTabIndex = if (isSavedMessagesTab) 1 else 0,
            containerColor = colors.surface,
            contentColor = colors.accentStrong
        ) {
            Tab(
                selected = !isSavedMessagesTab,
                onClick = { onTabSelected(false) },
                text = {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Icon(Icons.Default.Chat, contentDescription = null, modifier = Modifier.size(16.dp))
                        Spacer(modifier = Modifier.width(6.dp))
                        Text("Чаты")
                    }
                }
            )
            Tab(
                selected = isSavedMessagesTab,
                onClick = { onTabSelected(true) },
                text = {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Icon(Icons.Default.Bookmark, contentDescription = null, modifier = Modifier.size(16.dp))
                        Spacer(modifier = Modifier.width(6.dp))
                        Text("Избранное")
                    }
                }
            )
        }

        Spacer(modifier = Modifier.height(8.dp))

        // Archive list
        if (filteredArchives.isEmpty()) {
            Box(
                modifier = Modifier
                    .weight(1f)
                    .fillMaxWidth()
                    .padding(24.dp),
                contentAlignment = Alignment.Center
            ) {
                Text(
                    text = if (isSavedMessagesTab) "Нет подключённых архивов «Избранного»" else "Нет подключённых чатов",
                    color = colors.textMuted,
                    fontSize = 14.sp
                )
            }
        } else {
            LazyColumn(
                modifier = Modifier.weight(1f)
            ) {
                items(filteredArchives, key = { it.jsonPath }) { entry ->
                    val isSelected = entry.jsonPath == activeArchivePath
                    ArchiveRow(
                        entry = entry,
                        isSelected = isSelected,
                        onClick = { onSelectArchive(entry) },
                        onRemove = { onRemoveArchive(entry) }
                    )
                }
            }
        }

        // Add Archive Button
        Surface(
            color = colors.surface2,
            modifier = Modifier.fillMaxWidth()
        ) {
            Button(
                onClick = onAddArchiveClick,
                colors = ButtonDefaults.buttonColors(containerColor = colors.accentStrong),
                shape = RoundedCornerShape(8.dp),
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(14.dp)
            ) {
                Icon(Icons.Default.Add, contentDescription = null, modifier = Modifier.size(18.dp))
                Spacer(modifier = Modifier.width(8.dp))
                Text(
                    text = if (isSavedMessagesTab) "Импортировать избранное" else "Добавить архив",
                    fontWeight = FontWeight.SemiBold
                )
            }
        }
    }
}

@Composable
fun ArchiveRow(
    entry: ArchiveEntry,
    isSelected: Boolean,
    onClick: () -> Unit,
    onRemove: () -> Unit
) {
    val colors = LocalTelegramColors.current
    val rowColor = if (isSelected) colors.surfaceHover else colors.surface

    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(rowColor)
            .clickable { onClick() }
            .padding(horizontal = 16.dp, vertical = 12.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Column(modifier = Modifier.weight(1f)) {
            Text(
                text = entry.effectiveName,
                fontWeight = if (isSelected) FontWeight.Bold else FontWeight.SemiBold,
                fontSize = 15.sp,
                color = if (isSelected) colors.accentStrong else colors.text,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
            val countStr = NumberFormat.getNumberInstance(Locale("ru")).format(entry.messageCount)
            Text(
                text = "$countStr сообщений",
                fontSize = 12.sp,
                color = colors.textMuted
            )
        }

        IconButton(
            onClick = onRemove,
            modifier = Modifier.size(28.dp)
        ) {
            Icon(
                imageVector = Icons.Default.Close,
                contentDescription = "Убрать архив",
                tint = colors.textMuted,
                modifier = Modifier.size(16.dp)
            )
        }
    }
}
