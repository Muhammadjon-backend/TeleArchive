package com.telearchive.app

import android.content.Intent
import android.net.Uri
import android.os.Bundle
import android.os.SystemClock
import android.view.ViewTreeObserver
import android.widget.Toast
import android.content.ActivityNotFoundException
import androidx.activity.ComponentActivity
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.result.contract.ActivityResultContracts
import androidx.activity.compose.BackHandler
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.core.tween
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.slideInHorizontally
import androidx.compose.animation.slideOutHorizontally
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.safeDrawingPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Archive
import androidx.compose.material.icons.filled.FolderOpen
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.DrawerValue
import androidx.compose.material3.Icon
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.ModalDrawerSheet
import androidx.compose.material3.ModalNavigationDrawer
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.rememberDrawerState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.Density
import androidx.compose.ui.unit.sp
import androidx.compose.ui.window.Dialog
import androidx.lifecycle.lifecycleScope
import com.telearchive.app.data.database.AppSettingsStore
import com.telearchive.app.data.database.ArchiveDatabaseHelper
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.data.repository.InitialChatPage
import com.telearchive.app.data.worker.ArchiveImportManager
import com.telearchive.app.media.MediaPlaybackManager
import com.telearchive.app.model.ArchiveEntry
import com.telearchive.app.model.ImportProgress
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.isChatVideo
import com.telearchive.app.ui.components.ChatVideoLayer
import com.telearchive.app.ui.components.prefetchGalleryThumbnails
import com.telearchive.app.ui.components.videoBounds
import com.telearchive.app.ui.screens.calendar.CalendarDialog
import com.telearchive.app.ui.screens.chat.ChatScreen
import com.telearchive.app.ui.screens.chat.PinnedMessagesScreen
import com.telearchive.app.ui.screens.drawer.ArchiveDrawer
import com.telearchive.app.ui.screens.profile.ChatProfileScreen
import com.telearchive.app.ui.screens.search.SearchSheet
import com.telearchive.app.ui.screens.viewer.MediaViewerScreen
import com.telearchive.app.ui.theme.LocalTelegramColors
import com.telearchive.app.ui.theme.TeleArchiveTheme
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.Deferred
import kotlinx.coroutines.async
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import kotlinx.coroutines.ensureActive
import java.io.File
import java.time.LocalDate

private data class OpenArchive(
    val entry: ArchiveEntry,
    val repository: ArchiveRepository?,
    val initialPage: Deferred<InitialChatPage>?
)

private data class FullscreenMedia(val item: MessageItem, val needsResolution: Boolean = false)

private val archivePanelEnter = fadeIn(tween(145)) + slideInHorizontally(tween(175)) { it / 14 }
private val archivePanelExit = fadeOut(tween(120)) + slideOutHorizontally(tween(150)) { it / 14 }

class MainActivity : ComponentActivity() {

    private lateinit var settingsStore: AppSettingsStore
    private lateinit var importManager: ArchiveImportManager
    private lateinit var playbackManager: MediaPlaybackManager
    private var openArchive by mutableStateOf<OpenArchive?>(null)
    private var firstChatLaidOut = false

    private fun selectArchive(entry: ArchiveEntry?) {
        val existing = openArchive
        if (existing != null && entry != null && existing.repository != null &&
            existing.entry.jsonPath == entry.jsonPath && existing.entry.indexRevision == entry.indexRevision &&
            existing.entry.databasePath == entry.databasePath) {
            openArchive = existing.copy(entry = entry)
            return
        }
        openArchive = entry?.let {
            val database = File(it.databasePath)
            val treeUri = it.jsonPath.takeIf { path -> path.startsWith("content:") }?.let(Uri::parse)
            val exportRoot = if (treeUri != null) database.parentFile else File(it.jsonPath).parentFile
            val repository = if (database.isFile && exportRoot != null) {
                ArchiveRepository(ArchiveDatabaseHelper(applicationContext, database), exportRoot, it.displayName, treeUri,
                    applicationContext, archiveRevision = it.indexRevision)
            } else null
            OpenArchive(it, repository, repository?.let { repo ->
                lifecycleScope.async(Dispatchers.IO) { repo.initialChatPage(it.readingSequence) }
            })
        }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        settingsStore = AppSettingsStore(this)
        importManager = ArchiveImportManager(this, settingsStore)
        playbackManager = MediaPlaybackManager(this)

        selectArchive(settingsStore.archives.firstOrNull { it.jsonPath == settingsStore.activeArchivePath }
            ?: settingsStore.archives.firstOrNull())
        if (openArchive?.repository != null) waitForFirstChatLayout()

        setContent {
            var isDarkTheme by remember { mutableStateOf(settingsStore.theme.equals("Dark", ignoreCase = true)) }
            var scale by remember { mutableStateOf(settingsStore.interfaceScale.coerceIn(0.85f, 1.30f)) }
            val systemDensity = LocalDensity.current

            TeleArchiveTheme(darkTheme = isDarkTheme) {
                CompositionLocalProvider(LocalDensity provides Density(systemDensity.density, systemDensity.fontScale * scale)) {
                    TeleArchiveApp(
                    settingsStore = settingsStore,
                    importManager = importManager,
                    playbackManager = playbackManager,
                    archive = openArchive,
                    onArchiveChanged = ::selectArchive,
                    onFirstChatLayout = { firstChatLaidOut = true },
                    isDarkTheme = isDarkTheme,
                    interfaceScale = scale,
                    onScaleChange = {
                        scale = it
                        settingsStore.interfaceScale = it
                        settingsStore.save()
                    },
                    onToggleTheme = {
                        isDarkTheme = !isDarkTheme
                        settingsStore.theme = if (isDarkTheme) "Dark" else "Light"
                        settingsStore.save()
                    }
                    )
                }
            }
        }
    }

    private fun waitForFirstChatLayout() {
        val decor = window.decorView
        val deadline = SystemClock.uptimeMillis() + 650L
        decor.viewTreeObserver.addOnPreDrawListener(object : ViewTreeObserver.OnPreDrawListener {
            override fun onPreDraw(): Boolean {
                if (!firstChatLaidOut && SystemClock.uptimeMillis() < deadline) return false
                decor.viewTreeObserver.removeOnPreDrawListener(this)
                return true
            }
        })
    }

    override fun onUserLeaveHint() {
        super.onUserLeaveHint()
        if (android.os.Build.VERSION.SDK_INT >= android.os.Build.VERSION_CODES.O) {
            val state = playbackManager.state.value
            val isPlayingVideo = state.isPlaying && !state.isPreview && state.mediaType.isChatVideo()
            if (isPlayingVideo) {
                val isRound = state.mediaType == "video_message"
                val params = android.app.PictureInPictureParams.Builder()
                    .setAspectRatio(if (isRound) android.util.Rational(1, 1) else android.util.Rational(16, 9))
                    .build()
                enterPictureInPictureMode(params)
            }
        }
    }

    override fun onDestroy() {
        super.onDestroy()
        playbackManager.release()
    }
}

@Composable
private fun TeleArchiveApp(
    settingsStore: AppSettingsStore,
    importManager: ArchiveImportManager,
    playbackManager: MediaPlaybackManager,
    archive: OpenArchive?,
    onArchiveChanged: (ArchiveEntry?) -> Unit,
    onFirstChatLayout: () -> Unit,
    isDarkTheme: Boolean,
    interfaceScale: Float,
    onScaleChange: (Float) -> Unit,
    onToggleTheme: () -> Unit
) {
    val colors = LocalTelegramColors.current
    val context = LocalContext.current
    val scope = rememberCoroutineScope()
    val drawerState = rememberDrawerState(DrawerValue.Closed)
    val repository = archive?.repository
    val currentArchiveEntry = archive?.entry

    var importProgress by remember { mutableStateOf<ImportProgress?>(null) }
    var isSavedMessagesTab by remember { mutableStateOf(settingsStore.isSavedMessagesTabActive) }
    var importSavedOnly by remember { mutableStateOf(false) }

    // Navigation jump state
    var jumpToSequence by remember { mutableStateOf<Long?>(null) }

    // Dialog & overlay states
    var searchOpen by remember { mutableStateOf(false) }
    var calendarOpen by remember { mutableStateOf(false) }
    var profileOpen by remember { mutableStateOf(false) }
    var pinsOpen by remember { mutableStateOf(false) }
    var pinAnchor by remember(repository) { mutableStateOf<MessageItem?>(null) }
    var fullscreenMedia by remember { mutableStateOf<FullscreenMedia?>(null) }
    var pendingSave by remember { mutableStateOf<MessageItem?>(null) }
    var calendarAnchor by remember(currentArchiveEntry?.jsonPath) { mutableStateOf<LocalDate?>(null) }
    var displayName by remember(currentArchiveEntry) { mutableStateOf(currentArchiveEntry?.displayName.orEmpty()) }

    DisposableEffect(repository) {
        onDispose {
            archive?.initialPage?.cancel()
            repository?.close()
        }
    }
    LaunchedEffect(currentArchiveEntry?.jsonPath, currentArchiveEntry?.indexRevision) {
        playbackManager.stop()
    }
    LaunchedEffect(repository) {
        if (repository == null) return@LaunchedEffect
        delay(950)
        val first = withContext(Dispatchers.IO) { repository.galleryFirstPage("visual") }
        prefetchGalleryThumbnails(context, repository, first.take(12))
    }
    BackHandler(profileOpen && fullscreenMedia == null) { profileOpen = false }
    BackHandler(pinsOpen && fullscreenMedia == null) { pinsOpen = false }
    BackHandler(searchOpen) { searchOpen = false }
    BackHandler(drawerState.isOpen || drawerState.targetValue == DrawerValue.Open) {
        scope.launch { drawerState.close() }
    }
    BackHandler(fullscreenMedia != null) { fullscreenMedia = null }

    val saveFile = rememberLauncherForActivityResult(ActivityResultContracts.CreateDocument("application/octet-stream")) { target ->
        val item = pendingSave
        pendingSave = null
        if (target != null && item != null) {
            scope.launch {
                try {
                    withContext(Dispatchers.IO) {
                        val path = item.mediaPath.ifBlank { item.thumbnailPath }
                        val input = if (path.startsWith("content:")) context.contentResolver.openInputStream(Uri.parse(path))
                            else File(path).inputStream()
                        checkNotNull(input) { "Файл архива недоступен." }
                        input.use { source ->
                            val output = context.contentResolver.openOutputStream(target)
                            checkNotNull(output) { "Не удалось открыть папку для сохранения." }
                            output.use { destination ->
                                val buffer = ByteArray(64 * 1024)
                                while (true) {
                                    ensureActive()
                                    val count = source.read(buffer)
                                    if (count < 0) break
                                    destination.write(buffer, 0, count)
                                }
                            }
                        }
                    }
                    Toast.makeText(context, "Файл сохранён", Toast.LENGTH_SHORT).show()
                } catch (cancelled: CancellationException) {
                    throw cancelled
                } catch (error: Exception) {
                    Toast.makeText(context, "Не удалось сохранить файл: ${error.message}", Toast.LENGTH_LONG).show()
                }
            }
        }
    }

    fun export(item: MessageItem) {
        val path = item.mediaPath.ifBlank { item.thumbnailPath }
        if (path.isBlank()) {
            Toast.makeText(context, "Файла нет в экспорте", Toast.LENGTH_SHORT).show()
            return
        }
        val name = item.fileName.ifBlank { Uri.parse(path).lastPathSegment.orEmpty() }
            .substringAfterLast('/').substringAfterLast('\\').ifBlank { "attachment" }
        pendingSave = item
        try {
            saveFile.launch(name)
        } catch (_: ActivityNotFoundException) {
            pendingSave = null
            Toast.makeText(context, "На устройстве недоступен выбор папки для сохранения", Toast.LENGTH_SHORT).show()
        }
    }

    fun playAudio(item: MessageItem, seek: Float? = null) {
        if (item.mediaPath.isBlank()) {
            Toast.makeText(context, "Файла нет в экспорте", Toast.LENGTH_SHORT).show()
            return
        }
        if (playbackManager.state.value.activeSequence == item.sequence) {
            if (seek == null) playbackManager.togglePlayPause() else playbackManager.seekToFraction(seek)
        } else {
            playbackManager.play(item, startFraction = seek)
            scope.launch {
                val queue = withContext(Dispatchers.IO) { repository?.playbackAround(item.sequence, 12).orEmpty() }
                playbackManager.attachQueue(item.sequence, queue)
            }
        }
    }

    fun openMedia(item: MessageItem) {
        if (item.mediaPath.isBlank() && item.thumbnailPath.isBlank()) {
            Toast.makeText(context, "Файла нет в экспорте", Toast.LENGTH_SHORT).show()
            return
        }
        when (item.mediaType) {
            "voice_message", "audio_file" -> playAudio(item)
            "photo", "video_file", "video_message", "animation", "sticker" -> {
                playbackManager.stop()
                fullscreenMedia = FullscreenMedia(item)
            }
            else -> export(item)
        }
    }

    fun showInChat(sequence: Long) {
        fullscreenMedia = null
        pinsOpen = false
        profileOpen = false
        jumpToSequence = sequence
    }

    // SAF Directory picker launcher
    val safLauncher = rememberLauncherForActivityResult(
        contract = ActivityResultContracts.OpenDocumentTree()
    ) { treeUri: Uri? ->
        if (treeUri != null) {
            scope.launch {
                try {
                    context.contentResolver.takePersistableUriPermission(treeUri, Intent.FLAG_GRANT_READ_URI_PERMISSION)
                    importProgress = ImportProgress(0, "Открываем выбранную папку…", 0)
                    val newEntry = importManager.importFromSafTree(
                        treeUri = treeUri,
                        savedMessagesOnly = importSavedOnly,
                        onProgress = { importProgress = it }
                    )
                    isSavedMessagesTab = newEntry.isSavedMessages
                    onArchiveChanged(newEntry)
                    drawerState.close()
                } catch (cancelled: CancellationException) {
                    throw cancelled
                } catch (e: Exception) {
                    Toast.makeText(context, "Ошибка импорта: ${e.message}", Toast.LENGTH_LONG).show()
                } finally {
                    importProgress = null
                }
            }
        }
    }

    Box(Modifier.fillMaxSize()) {
        ModalNavigationDrawer(
            drawerState = drawerState,
            gesturesEnabled = !profileOpen && !pinsOpen && fullscreenMedia == null,
            modifier = Modifier.background(colors.window).safeDrawingPadding(),
            drawerContent = {
                ModalDrawerSheet(
                    drawerContainerColor = colors.surface,
                    modifier = Modifier.width(320.dp)
                ) {
                    if (!drawerState.isClosed || drawerState.targetValue == DrawerValue.Open) ArchiveDrawer(
                        archives = settingsStore.archives,
                        activeArchivePath = currentArchiveEntry?.jsonPath ?: "",
                        isSavedMessagesTab = isSavedMessagesTab,
                        onTabSelected = {
                            isSavedMessagesTab = it
                            settingsStore.isSavedMessagesTabActive = it
                            settingsStore.save()
                        },
                        onSelectArchive = { entry ->
                            onArchiveChanged(entry)
                            settingsStore.activeArchivePath = entry.jsonPath
                            settingsStore.save()
                            scope.launch { drawerState.close() }
                        },
                        onRemoveArchive = { entry ->
                            settingsStore.archives.remove(entry)
                            if (currentArchiveEntry?.jsonPath == entry.jsonPath) {
                                val next = settingsStore.archives.firstOrNull { it.isSavedMessages == isSavedMessagesTab }
                                settingsStore.activeArchivePath = next?.jsonPath.orEmpty()
                                onArchiveChanged(next)
                            }
                            settingsStore.save()
                        },
                        onAddArchiveClick = {
                            importSavedOnly = isSavedMessagesTab
                            safLauncher.launch(null)
                        },
                        isDarkTheme = isDarkTheme,
                        onToggleTheme = onToggleTheme,
                        interfaceScale = interfaceScale,
                        onScaleChange = onScaleChange
                    )
                }
            }
        ) {
            val repo = repository
            if (repo != null) {
                val entry = checkNotNull(currentArchiveEntry)
                key(entry.jsonPath, entry.indexRevision) { ChatScreen(
                    repository = repo,
                    playbackManager = playbackManager,
                    title = displayName.ifBlank { entry.effectiveName },
                    messageCount = entry.messageCount,
                    showAuthorNames = entry.chatType.lowercase() !in setOf("personal_chat", "saved_messages"),
                    allowInlinePlayback = fullscreenMedia == null && !searchOpen && !calendarOpen &&
                        !profileOpen && !pinsOpen && drawerState.isClosed,
                    initialSequence = entry.readingSequence,
                    firstPage = archive.initialPage,
                    onFirstChatLayout = onFirstChatLayout,
                    onReadingPosition = { item ->
                        val index = settingsStore.archives.indexOfFirst { it.jsonPath == entry.jsonPath }
                        if (index >= 0 && settingsStore.archives[index].readingSequence != item.sequence) {
                            settingsStore.archives[index] = settingsStore.archives[index].copy(readingSequence = item.sequence)
                            scope.launch(Dispatchers.IO) { settingsStore.save() }
                        }
                    },
                    onOpenDrawer = { scope.launch { drawerState.open() } },
                    onOpenSearch = { searchOpen = true },
                    onOpenCalendar = { date ->
                        calendarAnchor = date
                        calendarOpen = true
                    },
                    onOpenProfile = { profileOpen = true },
                    onOpenPinned = { anchor ->
                        pinAnchor = anchor
                        pinsOpen = true
                    },
                    onOpenMedia = ::openMedia,
                    onExpandVideo = { sequence, _ ->
                        playbackManager.state.value.message?.takeIf { it.sequence == sequence && it.mediaType.isChatVideo() }?.let {
                            openMedia(it)
                        }
                    },
                    targetSequence = jumpToSequence,
                    onTargetSequenceConsumed = { jumpToSequence = null }
                ) }
            } else {
                // Welcome Screen (Matching desktop v1.9.4 _welcome view)
                WelcomeImportScreen(
                    onOpenDrawer = { scope.launch { drawerState.open() } },
                    onImportClick = {
                        importSavedOnly = false
                        safLauncher.launch(null)
                    }
                )
            }

            // Search Overlay
            if (searchOpen && repo != null) {
                SearchSheet(
                    repository = repo,
                    onClose = { searchOpen = false },
                    onSelectResult = { seq ->
                        searchOpen = false
                        jumpToSequence = seq
                    }
                )
            }

            // Calendar Dialog
            if (calendarOpen && repo != null) {
                CalendarDialog(
                    repository = repo,
                    initialDate = calendarAnchor,
                    onDismiss = { calendarOpen = false },
                    onSelectSequence = { seq ->
                        calendarOpen = false
                        jumpToSequence = seq
                    }
                )
            }

            if (repo != null) AnimatedVisibility(profileOpen, enter = archivePanelEnter, exit = archivePanelExit) {
                ChatProfileScreen(
                    repository = repo,
                    manager = playbackManager,
                    title = displayName.ifBlank { currentArchiveEntry?.effectiveName.orEmpty() },
                    messageCount = currentArchiveEntry?.messageCount ?: 0L,
                    initialColumns = settingsStore.mediaColumns,
                    onColumnsChanged = {
                        settingsStore.mediaColumns = it
                        scope.launch(Dispatchers.IO) { settingsStore.save() }
                    },
                    initialRoundColumns = settingsStore.roundMediaColumns,
                    onRoundColumnsChanged = {
                        settingsStore.roundMediaColumns = it
                        scope.launch(Dispatchers.IO) { settingsStore.save() }
                    },
                    onClose = { profileOpen = false },
                    onOpenMedia = ::openMedia,
                    onAudio = ::playAudio,
                    onOpenPhoto = { photo ->
                        playbackManager.stop()
                        fullscreenMedia = FullscreenMedia(photo, needsResolution = true)
                    },
                    onJumpToMessage = ::showInChat,
                    visible = fullscreenMedia == null,
                    onRename = { newName ->
                        repo.setDisplayName(newName)
                        displayName = newName.trim()
                        val entry = currentArchiveEntry
                        if (entry != null) {
                            val idx = settingsStore.archives.indexOfFirst { it.jsonPath == entry.jsonPath }
                            if (idx >= 0) {
                                settingsStore.archives[idx] = settingsStore.archives[idx].copy(displayName = displayName)
                                settingsStore.save()
                            }
                        }
                    }
                )
            }

            if (repo != null) AnimatedVisibility(pinsOpen, enter = archivePanelEnter, exit = archivePanelExit) {
                PinnedMessagesScreen(
                    repository = repo,
                    manager = playbackManager,
                    onBack = { pinsOpen = false },
                    onJump = ::showInChat,
                    onMedia = ::openMedia,
                    onAudio = ::playAudio,
                    anchor = pinAnchor
                )
            }

            if ((profileOpen || pinsOpen) && fullscreenMedia == null) {
                var panelBounds by remember { mutableStateOf(Rect.Zero) }
                Box(Modifier.fillMaxSize().onGloballyPositioned { panelBounds = it.videoBounds() }) {
                    ChatVideoLayer(
                        manager = playbackManager,
                        enabled = true,
                        rootBounds = { panelBounds },
                        viewportBounds = { panelBounds },
                        inlineAnchor = { null },
                        onDismiss = { playbackManager.stop() },
                        onJump = ::showInChat,
                        onExpand = { sequence, _ ->
                            playbackManager.state.value.message?.takeIf { it.sequence == sequence }?.let(::openMedia)
                        }
                    )
                }
            }

            // Import Progress Modal
            if (importProgress != null) {
                val prog = importProgress!!
                Dialog(onDismissRequest = {}) {
                    Surface(
                        shape = RoundedCornerShape(16.dp),
                        color = colors.surface,
                        modifier = Modifier.padding(16.dp)
                    ) {
                        Column(
                            modifier = Modifier.padding(24.dp),
                            horizontalAlignment = Alignment.CenterHorizontally
                        ) {
                            Text(
                                text = "Импорт архива Telegram",
                                fontSize = 17.sp,
                                fontWeight = FontWeight.Bold,
                                color = colors.text
                            )
                            Spacer(modifier = Modifier.height(16.dp))
                            LinearProgressIndicator(
                                progress = { prog.percent.toFloat() / 100f },
                                modifier = Modifier.fillMaxWidth().height(6.dp),
                                color = colors.accentStrong
                            )
                            Spacer(modifier = Modifier.height(12.dp))
                            Text(
                                text = prog.status,
                                fontSize = 13.sp,
                                color = colors.textMuted,
                                textAlign = TextAlign.Center
                            )
                        }
                    }
                }
            }
        }
        fullscreenMedia?.let { media ->
            key(media.item.sequence) {
                MediaViewerScreen(
                    initial = media.item,
                    initialNeedsResolution = media.needsResolution,
                    repository = repository,
                    pinnedOnly = pinsOpen,
                    onClose = { fullscreenMedia = null },
                    onSave = ::export,
                    onJumpToMessage = ::showInChat
                )
            }
        }
    }
}

@Composable
fun WelcomeImportScreen(
    onOpenDrawer: () -> Unit,
    onImportClick: () -> Unit
) {
    val colors = LocalTelegramColors.current

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(colors.window)
            .padding(24.dp),
        contentAlignment = Alignment.Center
    ) {
        Column(
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.Center
        ) {
            Surface(
                shape = RoundedCornerShape(24.dp),
                color = colors.accentStrong.copy(alpha = 0.15f),
                modifier = Modifier.size(90.dp)
            ) {
                Icon(
                    imageVector = Icons.Default.FolderOpen,
                    contentDescription = null,
                    tint = colors.accentStrong,
                    modifier = Modifier.padding(22.dp)
                )
            }

            Spacer(modifier = Modifier.height(20.dp))

            Text(
                text = "TeleArchive Offline",
                fontSize = 22.sp,
                fontWeight = FontWeight.Bold,
                color = colors.text
            )

            Spacer(modifier = Modifier.height(8.dp))

            Text(
                text = "Выбери папку экспорта с файлом result.json и медиа. Архив будет доступен офлайн.",
                fontSize = 14.sp,
                color = colors.textMuted,
                textAlign = TextAlign.Center
            )

            Spacer(modifier = Modifier.height(28.dp))

            Button(
                onClick = onImportClick,
                colors = ButtonDefaults.buttonColors(containerColor = colors.accentStrong),
                shape = RoundedCornerShape(12.dp),
                modifier = Modifier.fillMaxWidth(0.85f).height(48.dp)
            ) {
                Icon(Icons.Default.Archive, contentDescription = null, modifier = Modifier.size(20.dp))
                Spacer(modifier = Modifier.width(8.dp))
                Text(
                    text = "Выбрать папку архива",
                    fontSize = 15.sp,
                    fontWeight = FontWeight.SemiBold
                )
            }
            Spacer(modifier = Modifier.height(10.dp))
            OutlinedButton(onClick = onOpenDrawer) { Text("Мои архивы") }
        }
    }
}
