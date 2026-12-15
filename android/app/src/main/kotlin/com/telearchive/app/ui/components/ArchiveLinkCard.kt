package com.telearchive.app.ui.components

import android.content.ClipData
import android.content.ClipboardManager
import android.content.Context
import android.content.Intent
import android.net.Uri
import android.widget.Toast
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.ContentCopy
import androidx.compose.material.icons.filled.Link
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.telearchive.app.model.ArchiveLinks
import com.telearchive.app.model.LinkItem
import com.telearchive.app.ui.theme.LocalTelegramColors

fun openArchiveLink(context: Context, value: String) {
    val url = ArchiveLinks.target(value) ?: return
    runCatching { context.startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(url))) }.onFailure {
        Toast.makeText(context, "Не удалось открыть ссылку. Её можно скопировать.", Toast.LENGTH_SHORT).show()
    }
}

@Composable
fun ArchiveLinkCard(link: LinkItem, modifier: Modifier = Modifier) {
    val context = LocalContext.current
    val colors = LocalTelegramColors.current
    val url = ArchiveLinks.target(link.url) ?: return
    val uri = Uri.parse(url)
    val host = uri.host.orEmpty().removePrefix("www.")
    val title = link.label.takeIf { it.isNotBlank() && it != link.url && ArchiveLinks.target(it) == null }
        ?: host.ifBlank { link.label.ifBlank { url } }
    Row(
        modifier.fillMaxWidth().clip(RoundedCornerShape(13.dp)).background(colors.surface2)
            .clickable(onClickLabel = "Открыть ссылку") { openArchiveLink(context, url) }.padding(start = 10.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Icon(Icons.Default.Link, null, tint = colors.accent, modifier = Modifier.size(17.dp))
        Column(Modifier.weight(1f).padding(horizontal = 9.dp, vertical = 7.dp)) {
            Text(title, fontSize = 13.sp, fontWeight = FontWeight.SemiBold, color = colors.text,
                maxLines = 1, overflow = TextOverflow.Ellipsis)
            Text(url, fontSize = 11.sp, color = colors.textMuted, maxLines = 1, overflow = TextOverflow.Ellipsis)
        }
        IconButton(onClick = {
            context.getSystemService(ClipboardManager::class.java)?.setPrimaryClip(ClipData.newPlainText("Ссылка", url))
            if (android.os.Build.VERSION.SDK_INT < 33) Toast.makeText(context, "Ссылка скопирована", Toast.LENGTH_SHORT).show()
        }, modifier = Modifier.size(44.dp)) {
            Icon(Icons.Default.ContentCopy, "Копировать ссылку", tint = colors.textMuted, modifier = Modifier.size(17.dp))
        }
    }
}
