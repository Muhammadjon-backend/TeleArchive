package com.telearchive.app.ui.main

import android.Manifest
import android.accessibilityservice.AccessibilityServiceInfo
import android.app.Activity
import android.app.Instrumentation
import android.app.UiAutomation
import android.content.ClipboardManager
import android.content.Intent
import android.content.pm.PackageManager
import android.graphics.Bitmap
import android.graphics.BitmapFactory
import android.graphics.Color
import android.media.MediaCodec
import android.media.MediaCodecInfo
import android.media.MediaFormat
import android.media.MediaMuxer
import android.net.Uri
import android.os.Bundle
import android.os.SystemClock
import android.view.LayoutInflater
import android.view.MotionEvent
import android.view.PixelCopy
import android.view.TextureView
import android.view.View
import android.view.ViewGroup
import android.view.ViewConfiguration
import android.view.Window
import android.view.accessibility.AccessibilityNodeInfo
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.foundation.lazy.grid.LazyGridState
import androidx.compose.material3.Text
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.media3.ui.AspectRatioFrameLayout
import androidx.media3.ui.PlayerView
import com.telearchive.app.R
import androidx.media3.common.MediaItem
import androidx.media3.common.PlaybackException
import androidx.media3.common.Player
import androidx.media3.exoplayer.ExoPlayer
import com.telearchive.app.data.database.AppSettingsStore
import com.telearchive.app.data.database.ArchiveDatabaseHelper
import com.telearchive.app.data.repository.ArchiveRepository
import com.telearchive.app.data.worker.ArchiveImportManager
import com.telearchive.app.media.MediaPlaybackManager
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.MediaItem as ArchivedMediaItem
import com.telearchive.app.ui.components.ChatVideoLayer
import com.telearchive.app.ui.components.ArchivePlaybackBar
import com.telearchive.app.ui.components.InlineVideoAnchor
import com.telearchive.app.ui.components.prefetchGalleryThumbnails
import com.telearchive.app.ui.components.videoBounds
import com.telearchive.app.ui.screens.calendar.CalendarDialog
import com.telearchive.app.ui.screens.chat.ChatScreen
import com.telearchive.app.ui.screens.chat.PinnedMessagesScreen
import com.telearchive.app.ui.screens.profile.ChatProfileScreen
import com.telearchive.app.ui.screens.profile.ArchiveGallery
import com.telearchive.app.ui.screens.profile.preserveGalleryFocus
import com.telearchive.app.ui.screens.viewer.MediaViewerScreen
import com.telearchive.app.ui.theme.TeleArchiveTheme
import kotlinx.coroutines.runBlocking
import org.json.JSONArray
import org.json.JSONObject
import org.junit.Assert.*
import java.io.File
import java.nio.ByteBuffer
import java.nio.ByteOrder
import java.nio.file.Files
import java.time.Instant
import java.time.LocalDate
import java.util.concurrent.CountDownLatch
import java.util.concurrent.TimeUnit

class ArchiveInstrumentation : Instrumentation() {
    private var playbackOnly = false

    override fun onCreate(arguments: Bundle?) {
        super.onCreate(arguments)
        playbackOnly = arguments?.getString("playbackOnly") == "true"
        start()
    }

    override fun onStart() {
        val result = Bundle()
        try {
            val automation = getUiAutomation(UiAutomation.FLAG_DONT_SUPPRESS_ACCESSIBILITY_SERVICES)
            automation.serviceInfo = automation.serviceInfo.apply {
                flags = flags or AccessibilityServiceInfo.FLAG_RETRIEVE_INTERACTIVE_WINDOWS
            }
            if (playbackOnly) {
                checkSyntheticVideoPlayback()
                result.putString("stream", "PASS: muted autoplay, viewer gestures, pinned anchor, clipboard and queued round playback.\n")
                finish(Activity.RESULT_OK, result)
                return
            }
            applicationDoesNotHaveInternetPermission()
            checkRoundVideoSurface()
            realSqliteImportSearchPinnedMediaAndAtomicRefresh()
            savedMessagesImportIgnoresOtherChatsInAccountExport()
            checkAlbumNavigation()
            checkGalleryGesturesAndDates()
            checkNearestPinAndCompactRows()
            checkDrawerBack()
            checkSyntheticVideoPlayback()
            checkPagingKeepsMovingUp()
            checkCalendarFromVisibleChatDate()
            val hardware = checkActiveArchiveMedia()
            result.putString("stream", "PASS: nearest pin, compact pins, video dismissal, album order, gallery pinch/calendar/scrub, drawer back and playback regressions.\n$hardware\n")
            finish(Activity.RESULT_OK, result)
        } catch (failure: Throwable) {
            result.putString("stream", "FAIL: ${failure.stackTraceToString()}\n")
            finish(Activity.RESULT_CANCELED, result)
        }
    }

    private fun applicationDoesNotHaveInternetPermission() {
        assertEquals(PackageManager.PERMISSION_DENIED, targetContext.checkSelfPermission(Manifest.permission.INTERNET))
    }

    @androidx.annotation.OptIn(androidx.media3.common.util.UnstableApi::class)
    private fun checkRoundVideoSurface() {
        runOnMainSync {
            val view = LayoutInflater.from(targetContext).inflate(R.layout.round_video_surface, null) as PlayerView
            assertTrue(view.videoSurfaceView is TextureView)
            assertEquals(AspectRatioFrameLayout.RESIZE_MODE_ZOOM, view.resizeMode)
        }
    }

    private fun realSqliteImportSearchPinnedMediaAndAtomicRefresh() = runBlocking {
        val context = targetContext
        val fixture = Files.createTempDirectory(context.cacheDir.toPath(), "archive-qa-").toFile()
        val settings = AppSettingsStore(context)
        val originalPath = settings.activeArchivePath
        val originalTab = settings.isSavedMessagesTabActive
        val source = File(fixture, "result.json")
        val image = File(fixture, "sample.png").apply { writeBytes(byteArrayOf(1, 2, 3)) }
        val import = ArchiveImportManager(context, settings)
        try {
            fun document(extra: Boolean): JSONObject {
                val messages = JSONArray()
                repeat(if (extra) 322 else 321) { index ->
                    messages.put(JSONObject().apply {
                        put("id", 9000 + index)
                        put("type", if (index == 320) "service" else "message")
                        put("date", "2025-02-19T17:00:00")
                        put("from", if (index % 2 == 0) "QA peer" else "QA sender")
                        put("from_id", if (index % 2 == 0) "user8" else "user9")
                        put("text", when (index) {
                            0 -> "тестовый маяк"
                            3 -> "t.me/archive_qa/12"
                            4 -> "Отчёт"
                            else -> "архив теста"
                        })
                        if (index == 4) put("text_entities", JSONArray().put(
                            JSONObject().put("text", "Отчёт").put("type", "text_link").put("href", "https://example.org/report")
                        ))
                        if (index == 1) put("photo", "sample.png")
                        if (index == 2) put("reply_to_message_id", 9000)
                        if (index == 5) {
                            put("file", "video_files/square.mp4")
                            put("mime_type", "video/mp4")
                            put("media_type", "video_file")
                            put("media_group_id", "old-group")
                            put("width", 240)
                            put("height", 240)
                        }
                        if (index == 6) {
                            put("file", "round_video_messages/incoming.mp4")
                            put("mime_type", "video/mp4")
                            put("media_type", "video_file")
                            put("media_group_id", "old-group")
                            put("reply_to_message_id", 9000)
                        }
                        if (index == 320) { put("action", "pin_message"); put("message_id", 9001) }
                    })
                }
                return JSONObject().put("name", "QA peer").put("type", "personal_chat")
                    .put("id", 8).put("messages", messages)
            }
            source.writeText(document(false).toString())
            val first = import.importFromDirectory(fixture)
            assertEquals(321L, first.messageCount)
            val databaseFile = File(first.databasePath)
            // Mimic an archive indexed before round-video paths were recognized.
            ArchiveDatabaseHelper(context, databaseFile).use { helper ->
                helper.writableDatabase.execSQL("UPDATE messages SET media_type='video_file' WHERE tg_id=9006")
            }
            val repository = ArchiveRepository(ArchiveDatabaseHelper(context, databaseFile), fixture)
            try {
                assertEquals(0L, repository.search("маяк", 30).single().sequence)
                assertEquals(1L, repository.pinnedMessageItems().single().sequence)
                val initialPage = repository.initialChatPage(6)
                assertEquals(1L, initialPage.pinned?.sequence)
                val incoming = initialPage.messages.first { it.telegramId == 9006L }
                assertEquals("video_message", incoming.mediaType)
                assertFalse(incoming.outgoing)
                assertEquals(9000L, incoming.replyTo)
                assertFalse(incoming.isAlbumContinuation)
                assertEquals(incoming.sequence, repository.media("round", resolveAttachments = false).single().sequence)
                assertEquals(9005L, repository.media("video", resolveAttachments = false).single().telegramId)
                assertEquals(0L, repository.sequenceForTelegramId(9000))
                assertEquals(image.canonicalPath, repository.media("photo").single().mediaPath)
                val unhydrated = repository.window(1, 0, 0, resolveAttachments = false).single()
                assertEquals("sample.png", unhydrated.mediaPath)
                assertEquals(image.canonicalPath, repository.resolveAttachments(unhydrated).mediaPath)
                val galleryItem = repository.galleryFirstPage("photo").single()
                assertEquals("sample.png", galleryItem.mediaPath)
                assertEquals(image.canonicalPath,
                    repository.readGalleryPreview(galleryItem.mediaPath, galleryItem.thumbnailPath) { it })
                val attemptedPreviews = mutableListOf<String>()
                assertEquals(image.canonicalPath, repository.readGalleryPreview(galleryItem.mediaPath, "result.json") { path ->
                    attemptedPreviews.add(File(path).name)
                    path.takeIf { it == image.canonicalPath }
                })
                assertEquals(listOf("result.json", "sample.png"), attemptedPreviews)
                assertEquals(image.canonicalPath, repository.resolveGalleryItem(galleryItem).mediaPath)
                val urls = repository.media("link").flatMap { it.links }.map { it.url }
                assertEquals(listOf("https://example.org/report", "https://t.me/archive_qa/12"), urls)
                assertEquals(1, repository.calendarDays("2025-02-01", "2025-02-28").size)
                assertEquals(80, repository.before(300, 80).size)
                val page = repository.search("архив", 40, sender = "Вы")
                assertEquals(40, page.size)
                assertTrue(page.all { it.outgoing })
                val next = repository.search("архив", 40, page.last().sequence, "Вы")
                assertTrue(next.isNotEmpty() && next.all { it.sequence < page.last().sequence })
            } finally { repository.close() }
            val indexed = settings.archives.indexOfFirst { it.jsonPath == first.jsonPath }
            settings.archives[indexed] = first.copy(displayName = "QA title", readingSequence = 50)
            settings.save()
            val reused = import.importFromDirectory(fixture)
            assertEquals(first.indexRevision, reused.indexRevision)
            assertEquals(50L, reused.readingSequence)
            source.writeText("{")
            try {
                import.importFromDirectory(fixture)
                fail("broken JSON accepted")
            } catch (expected: Exception) {
                assertTrue(databaseFile.isFile)
            }
            source.writeText(document(true).toString())
            val refreshed = import.importFromDirectory(fixture)
            assertEquals(322L, refreshed.messageCount)
            assertEquals("QA title", refreshed.displayName)
            assertEquals(50L, AppSettingsStore(context).archives.first { it.jsonPath == first.jsonPath }.readingSequence)
            assertEquals(1, settings.archives.count { it.jsonPath == first.jsonPath })
        } finally {
            settings.archives.removeAll { it.jsonPath == source.absolutePath }
            settings.activeArchivePath = originalPath
            settings.isSavedMessagesTabActive = originalTab
            settings.save()
            settings.databaseFileFor(source.absolutePath).delete()
            fixture.deleteRecursively()
        }
    }

    private fun savedMessagesImportIgnoresOtherChatsInAccountExport() = runBlocking {
        val context = targetContext
        val fixture = Files.createTempDirectory(context.cacheDir.toPath(), "saved-qa-").toFile()
        val settings = AppSettingsStore(context)
        val originalPath = settings.activeArchivePath
        val originalTab = settings.isSavedMessagesTabActive
        val source = File(fixture, "result.json")
        try {
            source.writeText("""
                {"chats":{"list":[
                  {"messages":[{"text":"Первая запись","id":1}],"name":"Обычный чат","type":"personal_chat","id":8},
                  {"messages":[{"text":"На память","id":2}],"id":9,"name":"Saved Messages","type":"saved_messages"}
                ]}}
            """.trimIndent())
            val entry = ArchiveImportManager(context, settings).importFromDirectory(fixture, savedMessagesOnly = true)
            assertTrue(entry.isSavedMessages)
            assertEquals(1L, entry.messageCount)
            val repository = ArchiveRepository(ArchiveDatabaseHelper(context, File(entry.databasePath)), fixture)
            try {
                assertEquals("На память", repository.latest(10).single().text)
                assertTrue(repository.latest(10).single().outgoing)
            } finally { repository.close() }
        } finally {
            settings.archives.removeAll { it.jsonPath == source.absolutePath }
            settings.activeArchivePath = originalPath
            settings.isSavedMessagesTabActive = originalTab
            settings.save()
            settings.databaseFileFor(source.absolutePath).delete()
            fixture.deleteRecursively()
        }
    }

    private fun checkActiveArchiveMedia(): String {
        val context = targetContext
        val settings = AppSettingsStore(context)
        val entry = settings.archives.firstOrNull { it.jsonPath == settings.activeArchivePath && it.jsonPath.startsWith("content:") }
            ?: return "No user-selected SAF archive to check."
        val database = File(entry.databasePath)
        val repository = ArchiveRepository(ArchiveDatabaseHelper(context, database), database.parentFile!!,
            entry.displayName, Uri.parse(entry.jsonPath), context)
        try {
            assertTrue(repository.meta.messageCount > 0)
            assertTrue(repository.latest(20).isNotEmpty())
            val galleryTimes = listOf("visual", "round", "voice").joinToString(" ") { category ->
                val start = android.os.SystemClock.elapsedRealtime()
                val entries = repository.galleryFirstPage(category)
                "$category=${android.os.SystemClock.elapsedRealtime() - start}ms(${entries.size})"
            }
            val firstTiles = repository.galleryFirstPage("visual").take(12)
            val prepareStart = SystemClock.elapsedRealtime()
            runBlocking { prefetchGalleryThumbnails(context, repository, firstTiles) }
            val prepareMs = SystemClock.elapsedRealtime() - prepareStart
            val seekStart = SystemClock.elapsedRealtime()
            val timeline = repository.galleryIndex("visual")
            val middle = timeline.size / 2
            val distantTiles = if (timeline.size == 0) emptyList() else repository.galleryWindow("visual", timeline.sequenceAt(middle),
                timeline.sequenceAt(minOf(middle + 23, timeline.size - 1))).take(12)
            val seekMs = SystemClock.elapsedRealtime() - seekStart
            val distantStart = SystemClock.elapsedRealtime()
            runBlocking { prefetchGalleryThumbnails(context, repository, distantTiles) }
            val distantMs = SystemClock.elapsedRealtime() - distantStart
            val warmStart = SystemClock.elapsedRealtime()
            runBlocking { prefetchGalleryThumbnails(context, repository, distantTiles) }
            val warmMs = SystemClock.elapsedRealtime() - warmStart
            val photo = repository.media("photo", count = 40).firstOrNull { it.mediaPath.startsWith("content:") }
            val image = photo?.let {
                val bounds = BitmapFactory.Options().apply { inJustDecodeBounds = true }
                context.contentResolver.openInputStream(Uri.parse(it.mediaPath))?.use { stream ->
                    BitmapFactory.decodeStream(stream, null, bounds)
                }
                bounds.outWidth > 0 && bounds.outHeight > 0
            }
            val roundVideos = repository.media("round", count = 25)
            val videos = repository.media("video", count = 25)
            val media = (roundVideos + videos + repository.media("voice", count = 25))
                .firstOrNull { it.mediaPath.startsWith("content:") }
            var prepared: Boolean? = null
            var progressed: Boolean? = null
            if (media != null) {
                val done = CountDownLatch(1)
                lateinit var player: ExoPlayer
                runOnMainSync {
                    player = ExoPlayer.Builder(context).build()
                    player.volume = 0f
                    player.addListener(object : Player.Listener {
                        override fun onPlaybackStateChanged(state: Int) {
                            if (state == Player.STATE_READY) { prepared = true; done.countDown() }
                        }
                        override fun onPlayerError(error: PlaybackException) { prepared = false; done.countDown() }
                    })
                    player.setMediaItem(MediaItem.fromUri(Uri.parse(media.mediaPath)))
                    player.prepare()
                    player.play()
                }
                done.await(10, TimeUnit.SECONDS)
                if (prepared == true) Thread.sleep(850)
                runOnMainSync {
                    progressed = player.currentPosition > 0
                    player.release()
                }
            }
            return "Active SAF archive: ${repository.meta.messageCount} messages; photo decoded=$image; ${media?.mediaType ?: "no media"} ready=$prepared, playback progressed=$progressed. First gallery pages: $galleryTimes. Visual index/seek: ${timeline.size} in ${seekMs}ms. First ${firstTiles.size} previews ${prepareMs}ms, distant ${distantTiles.size} previews ${distantMs}ms, repeat ${warmMs}ms."
        } finally {
            repository.close()
        }
    }

    private fun checkSyntheticVideoPlayback() {
        val file = File.createTempFile("video-dock-", ".mp4", targetContext.cacheDir)
        try {
            makeVideoFixture(file)
            checkAutoplayInChat(file)
            for (kind in listOf("video_message", "video_file")) {
                checkFloatingPlayer(MessageItem(1L, 1L, mediaPath = file.absolutePath, mediaType = kind, duration = 10))
            }
            checkQueuedRound(file)
        } finally {
            file.delete()
        }
    }

    @androidx.annotation.OptIn(androidx.media3.common.util.UnstableApi::class)
    private fun checkAutoplayInChat(file: File) {
        val context = targetContext
        val database = File.createTempFile("video-chat-", ".db", context.cacheDir)
        val photo = File.createTempFile("video-neighbor-", ".png", context.cacheDir)
        val image = Bitmap.createBitmap(80, 30, Bitmap.Config.ARGB_8888).apply { eraseColor(Color.MAGENTA) }
        photo.outputStream().use { image.compress(Bitmap.CompressFormat.PNG, 100, it) }
        image.recycle()
        val helper = ArchiveDatabaseHelper(context, database)
        val repository = ArchiveRepository(helper, file.parentFile!!)
        val manager = MediaPlaybackManager(context)
        val activity = launchTestActivity()
        val fullscreen = mutableStateOf<MessageItem?>(null)
        val screen = mutableStateOf("chat")
        val pinAnchor = MessageItem(18, 18, dateText = "2025-02-19T17:00:58")
        val clipboard = context.getSystemService(ClipboardManager::class.java)
        var jumped = -1L
        val showMedia: (MessageItem) -> Unit = { item -> manager.stop(); fullscreen.value = item }
        try {
            val db = helper.writableDatabase
            db.execSQL(
                """
                    INSERT INTO messages(seq, tg_id, kind, date_text, outgoing, media_type, media_path, mime_type, media_width, media_height, duration)
                    VALUES(0, 1, 'message', '2025-02-19T17:00:00', 0, 'video_file', ?, 'video/mp4', 160, 160, 10)
                """.trimIndent(), arrayOf(file.name)
            )
            db.execSQL(
                """
                    INSERT INTO messages(seq, tg_id, kind, date_text, outgoing, media_type, media_path, media_width, media_height, text)
                    VALUES(1, 2, 'message', '2025-02-19T17:01:00', 0, 'photo', ?, 80, 30, 'Test photo caption')
                """.trimIndent(), arrayOf(photo.name)
            )
            db.execSQL("INSERT INTO messages(seq,tg_id,kind,date_text,outgoing,media_type,duration) VALUES(2,3,'message','2025-02-19T17:02:00',0,'voice_message',3)")
            db.execSQL("INSERT INTO messages(seq,tg_id,kind,outgoing,action,pinned_target) VALUES(3,4,'service',0,'pin_message',1)")
            db.execSQL("INSERT INTO messages(seq,tg_id,kind,outgoing,action,pinned_target) VALUES(4,5,'service',0,'pin_message',2)")
            assertEquals(listOf(1L), repository.viewerPage(0L, older = false, filter = "visual", pinned = false).map { it.sequence })
            assertEquals(listOf(1L), repository.viewerPage(0L, older = false, filter = "visual", pinned = true).map { it.sequence })
            runOnMainSync {
                activity.setContent {
                    TeleArchiveTheme {
                        Box(Modifier.fillMaxSize()) {
                            when (screen.value) {
                                "pins" -> PinnedMessagesScreen(repository, manager, {}, { jumped = it }, showMedia, { _, _ -> }, anchor = pinAnchor)
                                "profile" -> ChatProfileScreen(
                                    repository, manager, "Video QA", 5, 3, {}, {}, {},
                                    showMedia, { _, _ -> }, { jumped = it }
                                )
                                else -> ChatScreen(
                                    repository = repository, playbackManager = manager, title = "Video QA",
                                    messageCount = 5, showAuthorNames = false, allowInlinePlayback = fullscreen.value == null, initialSequence = 0,
                                    onReadingPosition = {}, onOpenDrawer = {}, onOpenSearch = {}, onOpenCalendar = {},
                                    onOpenProfile = {}, onOpenMedia = showMedia,
                                    onExpandVideo = { sequence, start ->
                                        assertEquals(0L, start)
                                        manager.state.value.message?.takeIf { it.sequence == sequence }?.let(showMedia)
                                    }
                                )
                            }
                            fullscreen.value?.let { current ->
                                key(current.sequence) {
                                    MediaViewerScreen(current, repository, false, { fullscreen.value = null }, {}, { jumped = it })
                                }
                            }
                        }
                    }
                }
            }
            waitFor("The visible chat video did not autoplay") {
                val state = manager.state.value
                state.activeSequence == 0L && state.isPreview && state.hasVideoFrame && state.positionMs > 950
            }
            val decor = activity.window.decorView
            runOnMainSync {
                assertEquals(0f, manager.exoPlayer.volume, 0f)
                tapVideo(decor, fullscreenButton = false)
            }
            waitFor("Tapping the preview did not open full-screen video with sound") {
                val view = findPlayerView(decor)
                val player = view?.player
                fullscreen.value?.sequence == 0L && view != null && view.width >= decor.width * .9f &&
                    player != null && player.volume == 1f && player.playbackState == Player.STATE_READY &&
                    player.currentPosition < 950L
            }
            val centerX = decor.width * .57f
            val centerY = decor.height * .49f
            awaitNode("Действия с медиа")
            runOnMainSync { touch(decor, centerX, centerY, 0f) }
            Thread.sleep(360)
            awaitInvisible("Действия с медиа")
            waitFor("Hiding fullscreen controls paused the video") { findPlayerView(decor)?.player?.isPlaying == true }
            doubleTap(decor, centerX, centerY)
            Thread.sleep(240)
            val zoomedVideo = windowPixel(activity.window, decor.width / 2, (decor.height * .23f).toInt())
            assertTrue("Double tap did not zoom the video", Color.red(zoomedVideo) > 20)
            doubleTap(decor, centerX, centerY)
            Thread.sleep(240)
            val fittedVideo = windowPixel(activity.window, decor.width / 2, (decor.height * .23f).toInt())
            assertTrue("Second double tap did not fit the video", Color.red(fittedVideo) < 10)
            runOnMainSync { touch(decor, centerX, centerY, 0f) }
            awaitNode("Действия с медиа")
            waitFor("Restoring fullscreen controls paused the video") { findPlayerView(decor)?.player?.isPlaying == true }

            runOnMainSync { touch(decor, decor.width * .04f, centerY, 0f) }
            waitFor("Left edge tap did not select the newer photo") { findPlayerView(decor) == null }
            awaitNode("Фото")
            doubleTap(decor, centerX, centerY)
            Thread.sleep(240)
            val zoomedPhoto = windowPixel(activity.window, decor.width / 2, (decor.height * .36f).toInt())
            assertTrue("Double tap did not zoom the photo", Color.red(zoomedPhoto) > 200 && Color.blue(zoomedPhoto) > 200)
            doubleTap(decor, centerX, centerY)
            Thread.sleep(220)
            runOnMainSync { touch(decor, decor.width * .96f, centerY, 0f) }
            waitFor("Right edge tap did not select the older video") { findPlayerView(decor)?.player?.isPlaying == true }
            runOnMainSync { touch(decor, decor.width * .04f, centerY, 0f) }
            awaitNode("Фото")
            runOnMainSync { touch(decor, decor.width * .77f, centerY, -decor.width * .60f) }
            waitFor("A right-to-left swipe did not select the older video") { findPlayerView(decor)?.player?.isPlaying == true }
            runOnMainSync { touch(decor, decor.width * .04f, centerY, 0f) }
            waitFor("Photo was not selected before opening its actions") { findPlayerView(decor) == null }
            awaitNode("Фото")
            pressNode(decor, "Фото")
            performNodeAction("Скопировать фото", AccessibilityNodeInfo.ACTION_CLICK)
            var copiedUri: Uri? = null
            waitFor("The photo was not copied to the clipboard") {
                copiedUri = clipboard.primaryClip?.getItemAt(0)?.uri
                copiedUri?.authority == "${context.packageName}.clipboard"
            }
            val copiedPhoto = context.contentResolver.openInputStream(checkNotNull(copiedUri))?.use { it.readBytes() }
            assertArrayEquals(photo.readBytes(), copiedPhoto)
            performNodeAction("Действия с медиа", AccessibilityNodeInfo.ACTION_CLICK)
            performNodeAction("Показать в чате", AccessibilityNodeInfo.ACTION_CLICK)
            waitFor("Viewer did not jump to the photo message") { jumped == 1L }

            runOnMainSync { touch(decor, centerX, centerY, 0f, decor.height * .28f) }
            waitFor("Downward photo swipe did not return to its origin") { fullscreen.value == null }
            waitForIdleSync()
            runOnMainSync { fullscreen.value = repository.resolveGalleryItem(repository.media("photo", count = 1, resolveAttachments = false).single()).asMessage() }
            awaitNode("Фото")
            runOnMainSync { touch(decor, centerX, centerY, 0f, -decor.height * .28f) }
            waitFor("Upward photo swipe did not return to its origin") { fullscreen.value == null }

            runOnMainSync { fullscreen.value = null }
            waitFor("Preview did not resume after returning to the chat") {
                manager.state.value.isPreview && manager.state.value.hasVideoFrame
            }
            runOnMainSync { tapVideo(decor, fullscreenButton = true) }
            waitFor("The larger fullscreen button did not open the viewer") { fullscreen.value?.sequence == 0L }

            val video = requireNotNull(fullscreen.value)
            for (direction in listOf(1, -1)) {
                waitFor("Video was not ready before a vertical swipe") {
                    val playerView = findPlayerView(decor)
                    playerView != null && playerView.width >= decor.width * .9f && playerView.player?.isPlaying == true
                }
                runOnMainSync { touch(decor, centerX, centerY, 0f, direction * decor.height * .29f) }
                waitFor("Vertical video swipe did not return to its origin ($direction)") { fullscreen.value == null }
                if (direction == 1) {
                    waitForIdleSync()
                    awaitInvisible("Действия с медиа")
                    runOnMainSync { fullscreen.value = video }
                }
            }

            runOnMainSync {
                fullscreen.value = null
                screen.value = "pins"
            }
            awaitNode("Закреплённые сообщения")
            val newest = android.graphics.Rect().also { awaitNode("Открыть изображение").getBoundsInScreen(it) }
            val oldest = android.graphics.Rect().also { awaitNode("Развернуть видео").getBoundsInScreen(it) }
            assertTrue("The oldest pin should appear above the newest pin", oldest.centerY() < newest.centerY())
            assertNull(findVisibleNode("Показать в чате"))
            pressNode(decor, "Открыть изображение")
            performNodeAction("Скопировать сообщение", AccessibilityNodeInfo.ACTION_CLICK)
            waitFor("The pinned caption was not copied") { clipboard.primaryClip?.getItemAt(0)?.text == "Test photo caption" }

            runOnMainSync { screen.value = "profile" }
            pressNode(decor, "Изображение")
            performNodeAction("Показать в чате", AccessibilityNodeInfo.ACTION_CLICK)
            waitFor("The gallery context menu did not jump to its photo") { jumped == 1L }
            performNodeAction("Голосовые", AccessibilityNodeInfo.ACTION_CLICK)
            performNodeAction("Воспроизвести голосовое", AccessibilityNodeInfo.ACTION_LONG_CLICK)
            performNodeAction("Показать в чате", AccessibilityNodeInfo.ACTION_CLICK)
            waitFor("The voice context menu did not jump to its message") { jumped == 2L }
        } finally {
            runOnMainSync {
                activity.setContent {}
                manager.stop()
                activity.finish()
                manager.release()
            }
            repository.close()
            database.delete()
            photo.delete()
        }
    }

    private fun checkAlbumNavigation() {
        val context = targetContext
        val database = File.createTempFile("album-viewer-", ".db", context.cacheDir)
        val colors = List(9) { Color.rgb(28 + it * 23, 80, 193 - it * 13) }
        val photos = colors.map { color ->
            val file = File.createTempFile("album-photo-", ".png", context.cacheDir)
            val bitmap = Bitmap.createBitmap(50, 50, Bitmap.Config.ARGB_8888).apply { eraseColor(color) }
            file.outputStream().use { bitmap.compress(Bitmap.CompressFormat.PNG, 100, it) }
            bitmap.recycle()
            file
        }
        val helper = ArchiveDatabaseHelper(context, database)
        val repository = ArchiveRepository(helper, context.cacheDir)
        val activity = launchTestActivity()
        try {
            val db = helper.writableDatabase
            for (number in 0..8) {
                db.execSQL(
                    "INSERT INTO messages(seq,tg_id,kind,date_text,outgoing,album_id,media_type,media_path,file_name) VALUES(?,?,'message','2025-01-06T10:00:00',0,?,'photo',?,?)",
                    arrayOf<Any>(number, number + 1, if (number in 1..7) "album-7" else "", photos[number].name, "Album $number")
                )
            }
            assertEquals((1L..7L).toList(), repository.viewerAlbum("album-7").map { it.sequence })
            val initial = repository.window(1, 1, 8, resolveAttachments = false).first { it.sequence == 1L }.albumItems!!.first()
            runOnMainSync {
                activity.setContent {
                    TeleArchiveTheme {
                        MediaViewerScreen(initial, repository, false, {}, {}, {}, initialNeedsResolution = true)
                    }
                }
            }
            val decor = activity.window.decorView
            awaitNode("Фото")
            awaitNode("Действия с медиа")
            fun awaitPhoto(number: Int) {
                val expected = colors[number]
                val deadline = SystemClock.uptimeMillis() + 4000L
                do {
                    val actual = windowPixel(activity.window, decor.width / 2, decor.height / 2)
                    if (kotlin.math.abs(Color.red(actual) - Color.red(expected)) < 6 &&
                        kotlin.math.abs(Color.blue(actual) - Color.blue(expected)) < 6) return
                    Thread.sleep(45)
                } while (SystemClock.uptimeMillis() < deadline)
                fail("Expected photo $number inside the seven-photo album")
            }
            awaitPhoto(1)
            runOnMainSync { touch(decor, decor.width * .22f, decor.height * .46f, decor.width * .55f) }
            Thread.sleep(370)
            awaitPhoto(1)
            runOnMainSync { touch(decor, decor.width * .77f, decor.height * .46f, -decor.width * .55f) }
            awaitPhoto(2)
            Thread.sleep(320)
            runOnMainSync { touch(decor, decor.width * .96f, decor.height * .46f, 0f) }
            awaitPhoto(3)
        } finally {
            runOnMainSync { activity.setContent {}; activity.finish() }
            repository.close()
            database.delete()
            photos.forEach(File::delete)
        }
    }

    private fun checkGalleryGesturesAndDates() {
        val context = targetContext
        val database = File.createTempFile("gallery-dates-", ".db", context.cacheDir)
        val helper = ArchiveDatabaseHelper(context, database)
        val repository = ArchiveRepository(helper, context.cacheDir)
        val activity = launchTestActivity()
        val grid = LazyGridState()
        val columns = mutableStateOf(3)
        try {
            val db = helper.writableDatabase
            db.beginTransaction()
            try {
                repeat(240) { number ->
                    db.execSQL(
                        "INSERT INTO messages(seq,tg_id,kind,date_text,outgoing,media_type) VALUES(?,?,'message',?,0,'photo')",
                        arrayOf<Any>(number, number + 1, "2025-07-0${number / 60 + 1}T16:30:00")
                    )
                }
                db.setTransactionSuccessful()
            } finally {
                db.endTransaction()
            }
            val index = repository.galleryIndex("visual")
            assertEquals(240, index.size)
            assertEquals(120, index.positionOf(119))
            assertEquals(119L, index.calendarDays(LocalDate.of(2025, 7, 2), LocalDate.of(2025, 7, 3)).single().sequence)
            runOnMainSync {
                activity.setContent {
                    TeleArchiveTheme {
                        ArchiveGallery(repository, "visual", grid, columns.value, false, false,
                            onPinch = { count, focus ->
                                preserveGalleryFocus(grid, columns.value, count, focus)
                                columns.value = count
                            }) { item, _ ->
                            Box(Modifier.aspectRatio(1f)) { Text("Tile ${item.sequence}") }
                        }
                    }
                }
            }
            awaitNode("Tile 239")
            val decor = activity.window.decorView
            runOnMainSync { pinch(decor, decor.width * .48f, decor.height * .44f, start = .65f, end = .33f) }
            waitFor("Pinching inward did not make the media grid denser") { columns.value >= 5 }
            runOnMainSync { pinch(decor, decor.width * .48f, decor.height * .44f, start = .33f, end = .66f) }
            waitFor("Pinching outward did not enlarge media tiles") { columns.value <= 3 }

            Thread.sleep(190)
            val thumb = android.graphics.Rect().also { awaitNode("Календарь медиа").getBoundsInScreen(it) }
            runOnMainSync {
                val origin = IntArray(2)
                decor.getLocationOnScreen(origin)
                touch(decor, thumb.exactCenterX() - origin[0], thumb.exactCenterY() - origin[1], 0f, decor.height * .78f)
            }
            waitFor("The gallery thumb did not scrub beyond the first page") { grid.firstVisibleItemIndex >= 128 }
            performNodeAction("Календарь медиа", AccessibilityNodeInfo.ACTION_CLICK)
            performNodeAction("2 июля 2025", AccessibilityNodeInfo.ACTION_CLICK)
            awaitNode("Tile 119")
            waitFor("Selecting a day did not position its first media row") { grid.firstVisibleItemIndex in 118..120 }
        } finally {
            runOnMainSync { activity.setContent {}; activity.finish() }
            repository.close()
            database.delete()
        }
    }

    private fun checkNearestPinAndCompactRows() {
        val context = targetContext
        val database = File.createTempFile("nearest-pin-", ".db", context.cacheDir)
        val helper = ArchiveDatabaseHelper(context, database)
        val repository = ArchiveRepository(helper, context.cacheDir)
        val manager = MediaPlaybackManager(context)
        val activity = launchTestActivity()
        val panel = mutableStateOf(false)
        val anchor = mutableStateOf<MessageItem?>(null)
        var reading = -1L
        try {
            val db = helper.writableDatabase
            val start = LocalDate.of(2024, 1, 1)
            for (number in 0 until 140) {
                val text = when (number) {
                    7 -> "Ближний закреп QA"
                    120 -> "Дальний закреп QA"
                    else -> "Строка $number"
                }
                db.execSQL("INSERT INTO messages(seq,tg_id,kind,date_text,outgoing,text) VALUES(?,?,'message',?,0,?)",
                    arrayOf<Any>(number, number + 1, "${start.plusDays(number.toLong())}T08:00:00", text))
            }
            db.execSQL("INSERT INTO messages(seq,tg_id,kind,action,pinned_target,outgoing) VALUES(140,141,'service','pin_message',8,0)")
            db.execSQL("INSERT INTO messages(seq,tg_id,kind,action,pinned_target,outgoing) VALUES(141,142,'service','pin_message',121,0)")
            runOnMainSync {
                activity.setContent {
                    TeleArchiveTheme {
                        if (panel.value) {
                            PinnedMessagesScreen(repository, manager, {}, {}, {}, { _, _ -> }, anchor.value)
                        } else {
                            ChatScreen(repository, manager, "Pins QA", 142, false, true, 0,
                                onReadingPosition = { reading = it.sequence }, onOpenDrawer = {}, onOpenSearch = {},
                                onOpenCalendar = {}, onOpenProfile = {}, onOpenMedia = {}, onExpandVideo = { _, _ -> },
                                onOpenPinned = { anchor.value = it; panel.value = true })
                        }
                    }
                }
            }
            waitFor("The beginning of the test chat did not load") { reading == 0L }
            performNodeAction("Перейти к ближайшему закрепу", AccessibilityNodeInfo.ACTION_CLICK)
            waitFor("The banner did not scroll to the nearest pin") { reading != 0L }
            runOnMainSync {
                assertTrue("Expected the near pin at 7, but the leading visible row was $reading", reading in 6L..7L)
            }
            performNodeAction("Все закреплённые сообщения", AccessibilityNodeInfo.ACTION_CLICK)
            val title = android.graphics.Rect().also { awaitNode("Закреплённые сообщения").getBoundsInScreen(it) }
            val old = android.graphics.Rect().also { awaitNode("Ближний закреп QA").getBoundsInScreen(it) }
            val recent = android.graphics.Rect().also { awaitNode("Дальний закреп QA").getBoundsInScreen(it) }
            assertTrue(old.centerY() < recent.centerY())
            assertTrue("The short pinned list starts with a half-screen gap",
                old.top - title.bottom < activity.window.decorView.height * .20f)
        } finally {
            runOnMainSync { activity.setContent {}; activity.finish(); manager.release() }
            repository.close()
            database.delete()
        }
    }

    private fun checkDrawerBack() {
        val activity = launchTestActivity()
        try {
            val label = if (AppSettingsStore(targetContext).archives.isEmpty()) "Мои архивы" else "Меню архивов"
            performNodeAction(label, AccessibilityNodeInfo.ACTION_CLICK)
            awaitNode("Сменить тему")
            runOnMainSync { activity.onBackPressedDispatcher.onBackPressed() }
            awaitInvisible("Сменить тему")
            runOnMainSync { assertFalse("Back closed the activity instead of the drawer", activity.isFinishing) }
            awaitNode(label)
        } finally {
            runOnMainSync { activity.finish() }
        }
    }

    private fun tapVideo(decor: View, fullscreenButton: Boolean) {
        val view = findPlayerView(decor) ?: error("Chat preview view missing")
        val place = IntArray(2)
        view.getLocationInWindow(place)
        val corner = 28 * decor.resources.displayMetrics.density
        val x = if (fullscreenButton) place[0] + view.width - corner else place[0] + view.width / 2f
        val y = if (fullscreenButton) place[1] + corner else place[1] + view.height / 2f
        touch(decor, x, y, 0f)
    }

    private fun findVisibleNode(label: String): AccessibilityNodeInfo? {
        val automation = getUiAutomation(UiAutomation.FLAG_DONT_SUPPRESS_ACCESSIBILITY_SERVICES)
        fun find(node: AccessibilityNodeInfo): AccessibilityNodeInfo? {
            if (node.isVisibleToUser && (node.text?.toString()?.lineSequence()?.any { it == label } == true || node.contentDescription?.toString() == label ||
                    node.actionList.any { it.label?.toString() == label })) return node
            for (index in 0 until node.childCount) node.getChild(index)?.let { find(it) }?.let { return it }
            return null
        }
        return automation.rootInActiveWindow?.let(::find)
            ?: automation.windows.asSequence().mapNotNull { it.root }.firstNotNullOfOrNull(::find)
    }

    private fun awaitNode(label: String): AccessibilityNodeInfo {
        val deadline = SystemClock.uptimeMillis() + 6500L
        do {
            findVisibleNode(label)?.let { return it }
            Thread.sleep(45)
        } while (SystemClock.uptimeMillis() < deadline)
        error("Control not found: $label")
    }

    private fun checkCalendarFromVisibleChatDate() {
        val context = targetContext
        val database = File.createTempFile("calendar-chat-", ".db", context.cacheDir)
        val helper = ArchiveDatabaseHelper(context, database)
        val repository = ArchiveRepository(helper, context.cacheDir)
        val manager = MediaPlaybackManager(context)
        val activity = launchTestActivity()
        val calendar = mutableStateOf<LocalDate?>(null)
        val target = mutableStateOf<Long?>(null)
        var anchor = -1L
        var selected = -1L
        try {
            val db = helper.writableDatabase
            db.beginTransaction()
            try {
                db.compileStatement(
                    "INSERT INTO messages(seq,tg_id,kind,date_text,date_unix,outgoing,text) VALUES(?,?,'message',?,?,0,?)"
                ).use { statement ->
                    repeat(150) { i ->
                        val date = when (i) {
                            0 -> ""
                            1 -> "2024-02-29T21:00:00"
                            in 2..105 -> "2025-06-21T15:00:00"
                            else -> "2025-07-31T16:00:00"
                        }
                        statement.bindLong(1, i.toLong())
                        statement.bindLong(2, 2000L + i)
                        statement.bindString(3, date)
                        statement.bindLong(4, if (i == 0) Instant.parse("2024-02-29T00:01:00Z").epochSecond else 0L)
                        statement.bindString(5, "Проверка даты $i")
                        statement.executeInsert()
                    }
                }
                db.execSQL("INSERT INTO messages(seq,tg_id,kind,date_text,action,outgoing,pinned_target) VALUES(150,2150,'service','2025-07-31T17:00:00','pin_message',0,2050)")
                db.setTransactionSuccessful()
            } finally {
                db.endTransaction()
            }
            assertEquals(0L, repository.sequenceForDate("2024-02-29"))
            assertEquals(106L, repository.calendarDays("2025-07-01", "2025-08-01", includePreviews = false).single().sequence)
            runOnMainSync {
                activity.setContent {
                    TeleArchiveTheme {
                        Box(Modifier.fillMaxSize()) {
                            ChatScreen(
                                repository, manager, "Calendar QA", 151, false, calendar.value == null, 73,
                                onReadingPosition = { anchor = it.sequence }, onOpenDrawer = {}, onOpenSearch = {},
                                onOpenCalendar = { calendar.value = it }, onOpenProfile = {}, onOpenMedia = {},
                                onExpandVideo = { _, _ -> }, targetSequence = target.value, onTargetSequenceConsumed = { target.value = null }
                            )
                            calendar.value?.let { day ->
                                CalendarDialog(repository, day, { calendar.value = null }) {
                                    selected = it
                                    target.value = it
                                    calendar.value = null
                                }
                            }
                        }
                    }
                }
            }
            waitFor("The chat did not reach the starting day") { anchor in 65L..85L }
            val pinBounds = android.graphics.Rect().also { awaitNode("Все закреплённые сообщения").getBoundsInScreen(it) }
            runOnMainSync {
                val decor = activity.window.decorView
                val movement = decor.resources.displayMetrics.density * 72
                touch(decor, decor.width * .55f, decor.height * .42f, 0f, movement)
            }
            val dateLabel = "Дата переписки 21 июня 2025"
            val dateBounds = android.graphics.Rect().also { awaitNode(dateLabel).getBoundsInScreen(it) }
            assertTrue("The date must be below the pinned bar", dateBounds.top >= pinBounds.bottom)
            performNodeAction(dateLabel, AccessibilityNodeInfo.ACTION_CLICK)
            waitFor("The floating date did not open its actual day") { calendar.value == LocalDate.of(2025, 6, 21) }
            awaitNode("Июнь 2025")
            performNodeAction("Выбрать месяц и год", AccessibilityNodeInfo.ACTION_CLICK)
            performNodeAction("Выбрать год 2025", AccessibilityNodeInfo.ACTION_CLICK)
            performNodeAction("2024", AccessibilityNodeInfo.ACTION_CLICK)
            performNodeAction("Февраль 2024", AccessibilityNodeInfo.ACTION_CLICK)
            performNodeAction("29 февраля 2024", AccessibilityNodeInfo.ACTION_CLICK)
            waitFor("Selection did not jump to the first message of the day") {
                selected == 0L && anchor == 0L && calendar.value == null
            }
            performNodeAction("Календарь", AccessibilityNodeInfo.ACTION_CLICK)
            waitFor("The toolbar did not open the same calendar on the visible day") {
                calendar.value == LocalDate.of(2024, 2, 29)
            }
        } finally {
            runOnMainSync {
                activity.setContent {}
                activity.finish()
                manager.release()
            }
            repository.close()
            database.delete()
        }
    }

    private fun performNodeAction(label: String, action: Int) {
        var node: AccessibilityNodeInfo? = awaitNode(label)
        while (node != null) {
            if (node.actionList.any { it.id == action } && node.performAction(action)) return
            node = node.parent
        }
        fail("Control $label did not accept action $action")
    }

    private fun awaitInvisible(label: String) {
        val deadline = SystemClock.uptimeMillis() + 4500
        do {
            if (findVisibleNode(label) == null) return
            Thread.sleep(42)
        } while (SystemClock.uptimeMillis() < deadline)
        fail("$label remained visible")
    }

    private fun pressNode(decor: View, label: String) {
        val bounds = android.graphics.Rect().also { awaitNode(label).getBoundsInScreen(it) }
        val time = SystemClock.uptimeMillis()
        val origin = IntArray(2)
        runOnMainSync { decor.getLocationOnScreen(origin) }
        for (action in listOf(MotionEvent.ACTION_DOWN, MotionEvent.ACTION_UP)) {
            if (action == MotionEvent.ACTION_UP) Thread.sleep(ViewConfiguration.getLongPressTimeout() + 120L)
            runOnMainSync {
                val event = MotionEvent.obtain(time, SystemClock.uptimeMillis(), action,
                    bounds.exactCenterX() - origin[0], bounds.exactCenterY() - origin[1], 0)
                decor.dispatchTouchEvent(event)
                event.recycle()
            }
        }
    }

    private fun checkPagingKeepsMovingUp() {
        val context = targetContext
        val database = File.createTempFile("scroll-chat-", ".db", context.cacheDir)
        val helper = ArchiveDatabaseHelper(context, database)
        val repository = ArchiveRepository(helper, context.cacheDir)
        val manager = MediaPlaybackManager(context)
        val activity = launchTestActivity()
        var reading = -1L
        try {
            val db = helper.writableDatabase
            db.beginTransaction()
            try {
                db.compileStatement(
                    "INSERT INTO messages(seq,tg_id,kind,date_text,outgoing,text) VALUES(?,?,'message','2025-02-19T17:00:00',0,?)"
                ).use { statement ->
                    repeat(600) { i ->
                        statement.bindLong(1, i.toLong())
                        statement.bindLong(2, 1000L + i)
                        statement.bindString(3, "Проверка прокрутки $i")
                        statement.executeInsert()
                    }
                }
                db.setTransactionSuccessful()
            } finally {
                db.endTransaction()
            }
            runOnMainSync {
                activity.setContent {
                    TeleArchiveTheme {
                        ChatScreen(repository, manager, "Paging QA", 600, false, true, 470,
                            onReadingPosition = { reading = it.sequence }, onOpenDrawer = {}, onOpenSearch = {},
                            onOpenCalendar = {}, onOpenProfile = {}, onOpenMedia = {}, onExpandVideo = { _, _ -> })
                    }
                }
            }
            waitFor("Could not anchor the chat at the requested message") { reading in 455L..480L }
            val decor = activity.window.decorView
            repeat(7) {
                var previous = 0L
                runOnMainSync {
                    previous = reading
                    touch(decor, decor.width * .55f, decor.height * .24f, 0f, decor.height * .50f)
                }
                if (previous > 20) waitFor("Upward scrolling did not reach older messages") { reading < previous }
                Thread.sleep(260)
                runOnMainSync { assertTrue("Paging jumped toward newer messages", reading <= previous) }
            }
            runOnMainSync { assertTrue("The list did not cross a page boundary", reading < 370L) }
        } finally {
            runOnMainSync { activity.setContent {}; activity.finish(); manager.release() }
            repository.close()
            database.delete()
        }
    }

    private fun makeVideoFixture(file: File) {
        val size = 160
        val rate = 15
        val frames = rate * 10
        val mime = MediaFormat.MIMETYPE_VIDEO_AVC
        val codec = MediaCodec.createEncoderByType(mime)
        val muxer = MediaMuxer(file.absolutePath, MediaMuxer.OutputFormat.MUXER_OUTPUT_MPEG_4)
        try {
            val format = MediaFormat.createVideoFormat(mime, size, size).apply {
                setInteger(MediaFormat.KEY_COLOR_FORMAT, MediaCodecInfo.CodecCapabilities.COLOR_FormatYUV420Flexible)
                setInteger(MediaFormat.KEY_BIT_RATE, 240_000)
                setInteger(MediaFormat.KEY_FRAME_RATE, rate)
                setInteger(MediaFormat.KEY_I_FRAME_INTERVAL, 1)
            }
            codec.configure(format, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE)
            codec.start()
            val bytes = ByteArray(size * size * 3 / 2) { 128.toByte() }
            val info = MediaCodec.BufferInfo()
            var frame = 0
            var track = -1
            var end = false
            val deadline = SystemClock.uptimeMillis() + 30_000
            while (!end && SystemClock.uptimeMillis() < deadline) {
                if (frame <= frames) {
                    val input = codec.dequeueInputBuffer(10_000L)
                    if (input >= 0) {
                        val timestamp = frame * 1_000_000L / rate
                        if (frame == frames) {
                            codec.queueInputBuffer(input, 0, 0, timestamp, MediaCodec.BUFFER_FLAG_END_OF_STREAM)
                        } else {
                            bytes.fill((40 + (frame * 7 % 178)).toByte(), 0, size * size)
                            checkNotNull(codec.getInputBuffer(input)).apply { clear(); put(bytes) }
                            codec.queueInputBuffer(input, 0, bytes.size, timestamp, 0)
                        }
                        frame++
                    }
                }
                when (val output = codec.dequeueOutputBuffer(info, 10_000L)) {
                    MediaCodec.INFO_OUTPUT_FORMAT_CHANGED -> {
                        track = muxer.addTrack(codec.outputFormat)
                        muxer.start()
                    }
                    MediaCodec.INFO_TRY_AGAIN_LATER -> Unit
                    else -> if (output >= 0) {
                        if (info.size > 0 && info.flags and MediaCodec.BUFFER_FLAG_CODEC_CONFIG == 0) {
                            muxer.writeSampleData(track, checkNotNull(codec.getOutputBuffer(output)), info)
                        }
                        end = info.flags and MediaCodec.BUFFER_FLAG_END_OF_STREAM != 0
                        codec.releaseOutputBuffer(output, false)
                    }
                }
            }
            check(end) { "Synthetic video encoder did not finish" }
            muxer.stop()
        } finally {
            codec.release()
            muxer.release()
        }
    }

    @androidx.annotation.OptIn(androidx.media3.common.util.UnstableApi::class)
    private fun checkFloatingPlayer(message: MessageItem) {
        val activity = launchTestActivity()
        val manager = MediaPlaybackManager(targetContext)
        val inline = mutableStateOf(true)
        val bounds = mutableStateOf(Rect.Zero)
        val decor = activity.window.decorView
        val density = decor.resources.displayMetrics.density
        try {
            runOnMainSync {
                activity.setContent {
                    TeleArchiveTheme {
                        Box(Modifier.fillMaxSize().onGloballyPositioned { bounds.value = it.videoBounds() }) {
                            ArchivePlaybackBar(manager)
                            ChatVideoLayer(
                                manager, true, { bounds.value }, { bounds.value },
                                inlineAnchor = {
                                    val host = bounds.value
                                    if (!inline.value || host.isEmpty) null else InlineVideoAnchor(
                                        message.sequence,
                                        Rect(host.left + 18 * density, host.top + 85 * density,
                                            host.left + 210 * density, host.top + 277 * density),
                                        crop = true
                                    )
                                },
                                onDismiss = { manager.stop() }, onJump = {}, onExpand = { _, _ -> }
                            )
                        }
                    }
                }
                if (message.mediaType == "video_file") {
                    manager.previewVideo(message)
                    assertTrue(manager.state.value.isPreview)
                    assertEquals(0f, manager.exoPlayer.volume, 0f)
                } else {
                    manager.play(message)
                }
            }
            waitFor("Inline video did not render") { manager.state.value.hasVideoFrame }
            if (message.mediaType == "video_message") {
                awaitNode("Закрыть плеер")
                assertNull("Round playback should not have a seekbar", findVisibleNode("Перемотка записи"))
                assertNull("Round playback should not have rewind buttons", findVisibleNode("Назад на 5 секунд"))
                assertNull("Round playback should not have forward buttons", findVisibleNode("Вперёд на 5 секунд"))
            }
            lateinit var view: PlayerView
            lateinit var surface: android.graphics.SurfaceTexture
            runOnMainSync {
                view = findPlayerView(decor) ?: error("Inline video view missing")
                surface = (view.videoSurfaceView as TextureView).surfaceTexture ?: error("Video texture missing")
                if (manager.state.value.isPreview) {
                    manager.continuePreviewWithAudio()
                    assertFalse(manager.state.value.isPreview)
                    assertEquals(1f, manager.exoPlayer.volume, 0f)
                }
            }
            runOnMainSync { inline.value = false }
            waitFor("Video did not move to the mini-player") { view.width < 170 * density }
            val position = manager.state.value.positionMs
            waitFor("Floating video stopped advancing") { manager.state.value.positionMs > position + 140 }
            assertVisibleVideoFrames(activity.window, view, message.mediaType)
            runOnMainSync {
                assertSame(view, findPlayerView(decor))
                assertSame(surface, (view.videoSurfaceView as TextureView).surfaceTexture)
                val place = IntArray(2)
                view.getLocationInWindow(place)
                touch(decor, place[0] + view.width - 22 * density, place[1] + 22 * density, 0f)
            }
            waitFor("The mini-player close button did not stop playback") { manager.state.value.activeSequence < 0 }

            runOnMainSync {
                manager.play(message)
            }
            waitFor("Second floating video did not render") { manager.state.value.hasVideoFrame }
            runOnMainSync {
                val mini = findPlayerView(decor) ?: error("Floating video view missing")
                val place = IntArray(2)
                mini.getLocationInWindow(place)
                touch(decor, place[0] + mini.width * .24f, place[1] + mini.height * .68f, mini.width * .64f)
            }
            waitFor("A swipe toward the edge did not stop playback") { manager.state.value.activeSequence < 0 }
        } finally {
            runOnMainSync {
                manager.stop()
                activity.finish()
                manager.release()
            }
        }
    }

    private fun launchTestActivity() = startActivitySync(
        Intent(Intent.ACTION_MAIN).setClassName(targetContext, "com.telearchive.app.MainActivity")
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
    ) as ComponentActivity

    @androidx.annotation.OptIn(androidx.media3.common.util.UnstableApi::class)
    private fun checkQueuedRound(video: File) {
        val context = targetContext
        val voice = File.createTempFile("voice-before-round-", ".wav", context.cacheDir)
        val sampleRate = 8000
        val bytes = sampleRate * 2
        voice.writeBytes(ByteBuffer.allocate(44 + bytes).order(ByteOrder.LITTLE_ENDIAN).apply {
            put("RIFF".toByteArray()).putInt(36 + bytes).put("WAVEfmt ".toByteArray()).putInt(16)
            putShort(1).putShort(1).putInt(sampleRate).putInt(sampleRate * 2).putShort(2).putShort(16)
            put("data".toByteArray()).putInt(bytes)
        }.array())
        val activity = launchTestActivity()
        val manager = MediaPlaybackManager(context)
        val bounds = mutableStateOf(Rect.Zero)
        val decor = activity.window.decorView
        val voiceItem = ArchivedMediaItem(0, 1, "", voice.absolutePath, "", voice.name, "audio/wav",
            "voice_message", 1, bytes.toLong(), 0, 0, "", false)
        val circle = ArchivedMediaItem(1, 2, "", video.absolutePath, "", video.name, "video/mp4",
            "video_message", 10, video.length(), 160, 160, "", false)
        try {
            runOnMainSync {
                activity.setContent {
                    TeleArchiveTheme {
                        Box(Modifier.fillMaxSize().onGloballyPositioned { bounds.value = it.videoBounds() }) {
                            ArchivePlaybackBar(manager)
                            ChatVideoLayer(manager, true, { bounds.value }, { bounds.value }, { null },
                                onDismiss = { manager.stop() }, onJump = {}, onExpand = { _, _ -> })
                        }
                    }
                }
                manager.play(voiceItem.asMessage(), playbackQueue = listOf(voiceItem, circle))
            }
            waitFor("The round queued after a voice message did not open a floating video") {
                val state = manager.state.value
                state.activeSequence == circle.sequence && state.preferFloatingRound && state.hasVideoFrame &&
                    (findPlayerView(decor)?.width ?: 0) in 1 until (decor.width / 2)
            }
            lateinit var floating: PlayerView
            runOnMainSync { floating = checkNotNull(findPlayerView(decor)) }
            assertVisibleVideoFrames(activity.window, floating, "queued round")
        } finally {
            runOnMainSync { manager.stop(); activity.finish(); manager.release() }
            voice.delete()
        }
    }

    private fun playerWindowPixel(window: Window, player: PlayerView): Int {
        val position = IntArray(2)
        runOnMainSync {
            player.getLocationInWindow(position)
            position[0] += player.width / 2
            position[1] += player.height / 2
        }
        return windowPixel(window, position[0], position[1])
    }

    private fun windowPixel(window: Window, x: Int, y: Int): Int {
        val bitmap = Bitmap.createBitmap(1, 1, Bitmap.Config.ARGB_8888)
        val copied = CountDownLatch(1)
        var result = PixelCopy.ERROR_UNKNOWN
        try {
            runOnMainSync {
                PixelCopy.request(window, android.graphics.Rect(x, y, x + 1, y + 1), bitmap, { status ->
                    result = status
                    copied.countDown()
                }, window.decorView.handler)
            }
            assertTrue("Window pixels were not available", copied.await(3, TimeUnit.SECONDS))
            assertEquals(PixelCopy.SUCCESS, result)
            return bitmap.getPixel(0, 0)
        } finally {
            bitmap.recycle()
        }
    }

    private fun assertVisibleVideoFrames(window: Window, player: PlayerView, kind: String) {
        val samples = mutableListOf(Color.red(playerWindowPixel(window, player)))
        var lastDistinct = samples.single()
        var changes = 0
        val deadline = SystemClock.uptimeMillis() + 1500L
        while (changes < 2 && SystemClock.uptimeMillis() < deadline) {
            Thread.sleep(145)
            val intensity = Color.red(playerWindowPixel(window, player))
            samples.add(intensity)
            if (kotlin.math.abs(intensity - lastDistinct) > 5) {
                lastDistinct = intensity
                changes++
            }
        }
        if (changes < 2) {
            val texture = playerTexturePixel(player)
            fail("$kind floating image failed to update twice. Window samples=$samples; current texture=${Color.red(texture)}")
        }
    }

    @androidx.annotation.OptIn(androidx.media3.common.util.UnstableApi::class)
    private fun playerTexturePixel(player: PlayerView): Int {
        var pixel = 0
        runOnMainSync {
            val texture = player.videoSurfaceView as TextureView
            val bitmap = texture.getBitmap(3, 3)
            if (bitmap != null) {
                pixel = bitmap.getPixel(1, 1)
                bitmap.recycle()
            }
        }
        return pixel
    }

    private fun findPlayerView(view: View): PlayerView? {
        if (view is PlayerView) return view
        if (view is ViewGroup) {
            for (index in 0 until view.childCount) findPlayerView(view.getChildAt(index))?.let { return it }
        }
        return null
    }

    private fun touch(view: View, x: Float, y: Float, dx: Float, dy: Float = 0f) {
        val start = SystemClock.uptimeMillis()
        val steps = if (dx != 0f || dy != 0f) 8 else 1
        for (step in 0..steps) {
            val action = when (step) {
                0 -> MotionEvent.ACTION_DOWN
                steps -> MotionEvent.ACTION_UP
                else -> MotionEvent.ACTION_MOVE
            }
            val event = MotionEvent.obtain(start, start + 18L * step, action,
                x + dx * step / steps, y + dy * step / steps, 0)
            view.dispatchTouchEvent(event)
            event.recycle()
        }
    }

    private fun doubleTap(view: View, x: Float, y: Float) {
        runOnMainSync { touch(view, x, y, 0f) }
        Thread.sleep(105)
        runOnMainSync { touch(view, x, y, 0f) }
    }

    private fun pinch(view: View, x: Float, y: Float, start: Float, end: Float) {
        val time = SystemClock.uptimeMillis()
        val properties = Array(2) { index ->
            MotionEvent.PointerProperties().apply { id = index; toolType = MotionEvent.TOOL_TYPE_FINGER }
        }
        fun send(action: Int, count: Int, step: Int, distance: Float) {
            val points = Array(count) { index ->
                MotionEvent.PointerCoords().apply {
                    this.x = x + view.width * distance / 2f * (if (index == 0) -1f else 1f)
                    this.y = y
                    pressure = 1f
                    size = .04f
                }
            }
            val event = MotionEvent.obtain(time, time + step * 16L, action, count, properties, points,
                0, 0, 1f, 1f, 0, 0, android.view.InputDevice.SOURCE_TOUCHSCREEN, 0)
            view.dispatchTouchEvent(event)
            event.recycle()
        }
        send(MotionEvent.ACTION_DOWN, 1, 0, start)
        send(MotionEvent.ACTION_POINTER_DOWN or (1 shl MotionEvent.ACTION_POINTER_INDEX_SHIFT), 2, 1, start)
        for (step in 1..8) send(MotionEvent.ACTION_MOVE, 2, step + 1, start + (end - start) * step / 8f)
        send(MotionEvent.ACTION_POINTER_UP or (1 shl MotionEvent.ACTION_POINTER_INDEX_SHIFT), 2, 10, end)
        send(MotionEvent.ACTION_UP, 1, 11, end)
    }

    private fun waitFor(description: String, condition: () -> Boolean) {
        val deadline = SystemClock.uptimeMillis() + 6500L
        while (SystemClock.uptimeMillis() < deadline) {
            var met = false
            runOnMainSync { met = condition() }
            if (met) return
            Thread.sleep(34)
        }
        fail(description)
    }
}
