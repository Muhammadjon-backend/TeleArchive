package com.telearchive.app.ui.components

import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import com.telearchive.app.data.repository.ArchiveRepository

import android.net.Uri
import androidx.compose.animation.animateColorAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.InsertDriveFile
import androidx.compose.material3.Icon
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.AnnotatedString
import androidx.compose.ui.text.LinkAnnotation
import androidx.compose.ui.text.TextLinkStyles
import androidx.compose.ui.text.SpanStyle
import androidx.compose.ui.text.buildAnnotatedString
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextDecoration
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import coil.compose.AsyncImage
import com.telearchive.app.media.PlaybackState
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.previewDimensions
import com.telearchive.app.model.toMediaModel
import com.telearchive.app.ui.theme.LocalTelegramColors
import java.util.Locale

private val chatVisualTypes = setOf("photo", "video_file", "sticker")

@Composable
internal fun MessageBubble(
    message: MessageItem,
    playbackState: PlaybackState,
    activeVideo: Long,
    expandRound: Boolean,
    onReplyClick: (Long) -> Unit,
    onOpenMedia: (MessageItem) -> Unit,
    onToggleVoice: (MessageItem) -> Unit,
    onSeekVoice: (MessageItem, Float) -> Unit,
    onToggleVideo: (MessageItem) -> Unit,
    onVideoAnchor: (Long, InlineVideoAnchor?) -> Unit,
    showSender: Boolean = true,
    joinsPrevious: Boolean = false,
    joinsNext: Boolean = false,
    autoplayAnimation: Boolean = false,
    resolvingAttachments: Boolean = false,
    highlighted: Boolean = false,
    actionMessage: MessageItem = message,
    repository: ArchiveRepository? = null,
    onJump: ((Long) -> Unit)? = null,
    modifier: Modifier = Modifier
) {
    if (message.isAlbumContinuation) return // Album continuation items are rendered inside the album collage
    val colors = LocalTelegramColors.current
    val context = LocalContext.current
    val maxBubbleWidth = chatMediaWidth()
    val links = message.links
    val formatted = remember(message.text, links, colors.accentStrong, context) {
        buildAnnotatedStringWithLinks(message.text, links, colors.accentStrong) { openArchiveLink(context, it) }
    }
    val previewVideo: @Composable (MessageItem, Modifier, ContentScale) -> Unit = { item, tile, scale ->
        VideoSlot(item, activeVideo == item.sequence, false, onToggleVideo, onVideoAnchor, tile, scale)
    }
    var menuOpen by remember(message.sequence) { mutableStateOf(false) }
    val hold = if (onJump != null) Modifier.archiveMessageLongPress { menuOpen = true } else Modifier
    val messageMenu: @Composable () -> Unit = {
        if (onJump != null) ArchiveMessageMenu(
            menuOpen, { menuOpen = false }, actionMessage, repository,
            resolved = message.takeUnless { resolvingAttachments }, onJump = onJump
        )
    }

    Column(
        modifier = modifier
            .fillMaxWidth()
            .padding(horizontal = 10.dp)
            .padding(top = if (joinsPrevious) 1.dp else 4.dp, bottom = 1.dp)
    ) {
        // Day Header
        if (message.dayHeader.isNotBlank()) {
            Box(
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(vertical = 8.dp),
                contentAlignment = Alignment.Center
            ) {
                Surface(
                    shape = RoundedCornerShape(12.dp),
                    color = colors.datePillBackground
                ) {
                    Text(
                        text = message.dayHeader,
                        color = Color.White,
                        fontSize = 12.sp,
                        fontWeight = FontWeight.Medium,
                        modifier = Modifier.padding(horizontal = 10.dp, vertical = 4.dp)
                    )
                }
            }
        }

        // Service Message
        if (message.isService) {
            Box(
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(vertical = 4.dp),
                contentAlignment = Alignment.Center
            ) {
                Surface(
                    modifier = hold,
                    shape = RoundedCornerShape(12.dp),
                    color = colors.datePillBackground
                ) {
                    Box {
                        Text(
                            text = message.serviceText,
                            color = Color.White,
                            fontSize = 12.sp,
                            modifier = Modifier.padding(horizontal = 12.dp, vertical = 4.dp)
                        )
                        messageMenu()
                    }
                }
            }
            return@Column
        }

        // Normal chat message bubble
        val isOutgoing = message.outgoing
        val alignment = if (isOutgoing) Alignment.End else Alignment.Start
        val bubbleColor = if (isOutgoing) colors.outgoingBubble else colors.incomingBubble
        val animatedColor by animateColorAsState(
            targetValue = if (highlighted) colors.highlight else bubbleColor,
            animationSpec = tween(durationMillis = 400),
            label = "bubbleColor"
        )

        val senderVisible = showSender && !isOutgoing && message.displaySender.isNotBlank()
        val hasReply = message.replyTo > 0 && (message.replyText.isNotBlank() || message.replySender.isNotBlank())
        val textColor = if (isOutgoing) colors.outgoingText else colors.incomingText
        val topJoin = if (joinsPrevious) 7.dp else 15.dp
        val bottomJoin = if (joinsNext) 7.dp else 11.dp
        val bubbleShape = if (isOutgoing) {
            RoundedCornerShape(topStart = 15.dp, topEnd = topJoin, bottomStart = 15.dp, bottomEnd = bottomJoin)
        } else {
            RoundedCornerShape(topStart = topJoin, topEnd = 15.dp, bottomStart = bottomJoin, bottomEnd = 15.dp)
        }

        if (message.mediaType == "video_message" || message.mediaType == "animation") {
            Column(Modifier.fillMaxWidth(), horizontalAlignment = alignment, verticalArrangement = Arrangement.spacedBy(3.dp)) {
                if (senderVisible) {
                    Text(message.displaySender, color = colors.accent, fontSize = 11.sp,
                        fontWeight = FontWeight.SemiBold, modifier = Modifier.padding(horizontal = 4.dp))
                }
                if (hasReply || message.forwardedFrom.isNotBlank()) {
                    Surface(Modifier.widthIn(max = maxBubbleWidth), color = animatedColor, shape = bubbleShape) {
                        Column(Modifier.padding(horizontal = 7.dp, vertical = 4.dp)) {
                            MessageContext(message, maxBubbleWidth, hasReply, onReplyClick)
                        }
                    }
                }
                Box(hold) {
                    if (message.mediaType == "video_message") {
                        VideoSlot(message, activeVideo == message.sequence, expandRound,
                            onToggleVideo, onVideoAnchor)
                    } else {
                        ChatMediaPreview(message, maxBubbleWidth, autoplayAnimation, onOpenMedia)
                    }
                    messageMenu()
                }
                if (message.text.isNotBlank()) {
                    Surface(Modifier.widthIn(max = maxBubbleWidth).then(hold), color = animatedColor, shape = bubbleShape) {
                        Column(Modifier.padding(horizontal = 9.dp, vertical = 6.dp)) {
                            MessageTextAndTime(formatted, message.timeText, textColor, colors.textMuted)
                            links.firstOrNull()?.let { ArchiveLinkCard(it, Modifier.padding(top = 4.dp)) }
                        }
                    }
                } else if (message.timeText.isNotBlank()) {
                    Text(message.timeText, color = colors.textMuted, fontSize = 10.sp,
                        modifier = Modifier.padding(horizontal = 4.dp))
                }
                if (message.reactions.isNotBlank()) MessageReactions(message.reactions)
            }
            return@Column
        }

        val visualAlbum = message.albumItems.orEmpty()
        if (message.replyTo == 0L && message.forwardedFrom.isBlank() &&
            (visualAlbum.isNotEmpty() || message.mediaType in chatVisualTypes)) {
            val visualLimit = if (message.mediaType == "sticker") maxBubbleWidth.coerceAtMost(180.dp) else maxBubbleWidth
            val visualWidth = if (visualAlbum.isNotEmpty()) visualLimit else
                previewDimensions(message.mediaWidth, message.mediaHeight, visualLimit.value,
                    if (message.mediaType == "sticker") 168f else 340f).width.dp
            Column(Modifier.fillMaxWidth(), horizontalAlignment = alignment) {
                if (senderVisible) {
                    Text(message.displaySender, color = colors.accent, fontSize = 11.sp,
                        fontWeight = FontWeight.SemiBold, modifier = Modifier.padding(start = 4.dp, bottom = 3.dp))
                }
                Surface(modifier = Modifier.width(visualWidth).then(hold), color = animatedColor, shape = bubbleShape) {
                    Column {
                        Box {
                            if (visualAlbum.isNotEmpty()) {
                                AlbumGrid(visualAlbum, onOpenMedia, previewVideo = previewVideo)
                            } else {
                                ChatMediaPreview(message, visualLimit, autoplayAnimation, onOpenMedia, previewVideo = previewVideo)
                            }
                            if (message.text.isBlank() && message.timeText.isNotBlank()) {
                                Text(
                                    message.timeText, color = Color.White, fontSize = 10.sp,
                                    modifier = Modifier.align(Alignment.BottomEnd)
                                    .padding(end = 5.dp, bottom = if (message.mediaType == "video_file") 26.dp else 5.dp)
                                        .clip(RoundedCornerShape(7.dp)).background(Color.Black.copy(alpha = .60f))
                                        .padding(horizontal = 5.dp, vertical = 2.dp)
                                )
                            }
                        }
                        if (message.text.isNotBlank()) {
                            MessageTextAndTime(
                                formatted, message.timeText,
                                textColor, colors.textMuted,
                                Modifier.fillMaxWidth().padding(horizontal = 9.dp, vertical = 6.dp)
                            )
                            links.firstOrNull()?.let { ArchiveLinkCard(it, Modifier.padding(horizontal = 7.dp, vertical = 4.dp)) }
                        }
                        messageMenu()
                    }
                }
                if (message.reactions.isNotBlank()) MessageReactions(message.reactions)
            }
            return@Column
        }

        val textOwnsTimestamp = message.text.isNotBlank() && links.isEmpty()
        Column(
            modifier = Modifier.fillMaxWidth(),
            horizontalAlignment = alignment
        ) {
            Surface(
                shape = bubbleShape,
                color = animatedColor,
                shadowElevation = 0.dp,
                modifier = Modifier.widthIn(max = maxBubbleWidth).then(hold)
            ) {
                Column(
                    modifier = Modifier.padding(horizontal = 9.dp, vertical = 6.dp)
                ) {
                    messageMenu()
                    if (senderVisible) {
                        Text(
                            text = message.displaySender,
                            color = colors.accentStrong,
                            fontSize = 13.sp,
                            fontWeight = FontWeight.Bold,
                            modifier = Modifier.padding(bottom = 2.dp)
                        )
                    }

                    MessageContext(message, maxBubbleWidth, hasReply, onReplyClick)

                    // Media Album
                    if (message.albumItems != null && message.albumItems!!.isNotEmpty()) {
                        AlbumGrid(
                            items = message.albumItems!!,
                            onOpenMedia = onOpenMedia,
                            modifier = Modifier.padding(vertical = 4.dp),
                            previewVideo = previewVideo
                        )
                    } else {
                        if (message.mediaType in chatVisualTypes) {
                            ChatMediaPreview(
                                message, maxBubbleWidth - 18.dp, autoplayAnimation, onOpenMedia,
                                Modifier.padding(vertical = 3.dp).clip(RoundedCornerShape(9.dp)),
                                previewVideo = previewVideo
                            )
                        }

                        if (message.mediaType == "voice_message") {
                            VoiceWaveformView(
                                message = message,
                                playback = playbackState,
                                onTogglePlay = { onToggleVoice(message) },
                                onSeek = { onSeekVoice(message, it) },
                                loadingAttachment = resolvingAttachments
                            )
                        }

                        // Generic File or Audio File
                        if (message.mediaType.equals("audio_file", ignoreCase = true) ||
                            (message.mediaPath.isNotBlank() && !listOf("photo", "video_file", "voice_message", "video_message", "animation", "sticker").contains(message.mediaType.lowercase()))
                        ) {
                            Row(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .clickable {
                                        if (message.mediaType == "audio_file") onToggleVoice(message)
                                        else onOpenMedia(message)
                                    }
                                    .padding(vertical = 4.dp),
                                verticalAlignment = Alignment.CenterVertically
                            ) {
                                Surface(
                                    shape = RoundedCornerShape(8.dp),
                                    color = colors.accentStrong.copy(alpha = 0.2f),
                                    modifier = Modifier.size(40.dp)
                                ) {
                                    Icon(
                                        imageVector = Icons.Default.InsertDriveFile,
                                        contentDescription = "Файл",
                                        tint = colors.accentStrong,
                                        modifier = Modifier.padding(8.dp)
                                    )
                                }
                                Spacer(modifier = Modifier.width(8.dp))
                                Column(modifier = Modifier.weight(1f)) {
                                    Text(
                                        text = if (message.fileName.isNotBlank()) message.fileName else "Файл",
                                        fontSize = 13.sp,
                                        fontWeight = FontWeight.Medium,
                                        color = colors.text,
                                        maxLines = 1,
                                        overflow = TextOverflow.Ellipsis
                                    )
                                    val sizeKb = message.fileSize / 1024
                                    val sizeText = if (sizeKb > 1024) String.format(Locale.US, "%.1f MB", sizeKb / 1024.0) else "$sizeKb KB"
                                    Text(
                                        text = sizeText,
                                        fontSize = 11.sp,
                                        color = colors.textMuted
                                    )
                                }
                            }
                        }
                    }

                    if (message.text.isNotBlank()) {
                        if (textOwnsTimestamp) {
                            MessageTextAndTime(
                                formatted, message.timeText,
                                textColor, colors.textMuted
                            )
                        } else {
                            Text(formatted, color = textColor, style = androidx.compose.material3.MaterialTheme.typography.bodyLarge)
                            links.firstOrNull()?.let {
                                ArchiveLinkCard(it, Modifier.width(maxBubbleWidth - 18.dp).padding(vertical = 5.dp))
                            }
                        }
                    }
                    if (!textOwnsTimestamp && message.timeText.isNotBlank()) {
                        Text(message.timeText, fontSize = 10.sp, color = colors.textMuted,
                            modifier = Modifier.align(Alignment.End).padding(top = 2.dp))
                    }
                }
            }
            if (message.reactions.isNotBlank()) MessageReactions(message.reactions)
        }
    }
}

@Composable
private fun MessageContext(message: MessageItem, maxWidth: Dp, hasReply: Boolean, onReplyClick: (Long) -> Unit) {
    val colors = LocalTelegramColors.current
    if (message.forwardedFrom.isNotBlank()) {
        val context = LocalContext.current
        val source = remember(message.forwardedFrom, message.forwardedFromId) { forwardedSource(message) }
        Text(
            text = "Переслано от ${message.forwardedFrom}",
            fontSize = 11.sp,
            color = colors.accent,
            fontWeight = FontWeight.SemiBold,
            modifier = Modifier.then(
                if (source == null) Modifier else Modifier.clickable { openArchiveLink(context, source.toString()) }
            ).padding(bottom = 3.dp)
        )
    }
    if (!hasReply) return
    Row(
        modifier = Modifier.clip(RoundedCornerShape(6.dp)).background(colors.line.copy(alpha = 0.25f))
            .clickable { onReplyClick(message.replyTo) }.padding(horizontal = 5.dp, vertical = 3.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.spacedBy(6.dp)
    ) {
        Box(Modifier.width(2.dp).height(29.dp).background(colors.accentStrong, RoundedCornerShape(1.dp)))
        val replyPreview = message.replyThumbnailPath.ifBlank {
            message.replyMediaPath.takeIf { message.replyMediaType in listOf("photo", "sticker") }.orEmpty()
        }
        if (replyPreview.isNotBlank()) {
            AsyncImage(toMediaModel(replyPreview), null, Modifier.size(30.dp).clip(RoundedCornerShape(4.dp)),
                contentScale = ContentScale.Crop)
        }
        Column(Modifier.widthIn(max = maxWidth - 60.dp)) {
            if (message.replySender.isNotBlank()) {
                Text(message.replySender, fontSize = 11.sp, fontWeight = FontWeight.SemiBold,
                    color = colors.accentStrong, maxLines = 1, overflow = TextOverflow.Ellipsis)
            }
            Text(message.replyText.ifBlank { "Медиафайл" }, fontSize = 11.sp,
                color = colors.textMuted, maxLines = 1, overflow = TextOverflow.Ellipsis)
        }
    }
    Spacer(Modifier.height(3.dp))
}

@Composable
private fun MessageReactions(reactions: String) {
    val colors = LocalTelegramColors.current
    Surface(shape = RoundedCornerShape(12.dp), color = colors.surface2,
        modifier = Modifier.padding(horizontal = 4.dp, vertical = 2.dp)) {
        Text(reactions, color = colors.text, fontSize = 12.sp,
            modifier = Modifier.padding(horizontal = 6.dp, vertical = 3.dp))
    }
}

private val forwardedUsername = Regex("(?:^|\\s)@([A-Za-z0-9_]{5,32})(?:\\s|$)")
private val forwardedId = Regex("(channel|user)([0-9]{1,19})")

private fun forwardedSource(message: MessageItem): Uri? {
    val username = forwardedUsername.find(message.forwardedFrom)?.groupValues?.get(1)
    if (username != null) return Uri.parse("https://t.me/$username")
    val source = forwardedId.matchEntire(message.forwardedFromId) ?: return null
    val (kind, id) = source.destructured
    return Uri.parse(if (kind == "channel") "https://t.me/c/$id/1" else "tg://user?id=$id")
}

private fun buildAnnotatedStringWithLinks(
    text: String,
    links: List<com.telearchive.app.model.LinkItem>,
    accentColor: Color,
    onOpen: (String) -> Unit
): AnnotatedString {
    val builder = AnnotatedString.Builder(text)
    for (link in links) {
        builder.addLink(
            LinkAnnotation.Url(
                url = link.url,
                styles = TextLinkStyles(style = SpanStyle(color = accentColor, textDecoration = TextDecoration.Underline)),
                linkInteractionListener = { onOpen(link.url) }
            ), link.start, link.start + link.length
        )
    }
    return builder.toAnnotatedString()
}
