package com.telearchive.app.media

import android.content.Context
import android.net.Uri
import android.widget.Toast
import androidx.media3.common.AudioAttributes
import androidx.media3.common.MediaItem
import androidx.media3.common.PlaybackException
import androidx.media3.common.PlaybackParameters
import androidx.media3.common.Player
import androidx.media3.common.VideoSize
import androidx.media3.exoplayer.ExoPlayer
import com.telearchive.app.model.MessageItem
import com.telearchive.app.model.isChatVideo
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.cancel
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import java.io.File
import com.telearchive.app.model.MediaItem as ArchivedMediaItem

data class PlaybackState(
    val activeSequence: Long = -1L,
    val isPlaying: Boolean = false,
    val isEnded: Boolean = false,
    val isBuffering: Boolean = false,
    val positionMs: Long = 0L,
    val durationMs: Long = 0L,
    val speed: Float = 1.0f,
    val title: String = "",
    val sender: String = "",
    val mediaType: String = "",
    val message: MessageItem? = null,
    val isPreview: Boolean = false,
    val hasVideoFrame: Boolean = false,
    val preferFloatingRound: Boolean = false,
    val videoAspect: Float = 0f
) {
    val mediaPath: String get() = message?.mediaPath.orEmpty()

    val progressFraction: Float
        get() = if (durationMs > 0) (positionMs.toFloat() / durationMs.toFloat()).coerceIn(0f, 1f) else 0f
}

internal fun nextPlaybackSpeed(speed: Float): Float = when (speed) {
    1f -> 1.5f
    1.5f -> 2f
    else -> 1f
}

class MediaPlaybackManager(context: Context) {
    private val appContext = context.applicationContext
    private val scope = CoroutineScope(Dispatchers.Main.immediate + Job())
    private val _state = MutableStateFlow(PlaybackState())
    val state: StateFlow<PlaybackState> = _state.asStateFlow()

    private var progressJob: Job? = null
    private var queue: List<ArchivedMediaItem> = emptyList()
    private var queueIndex = -1
    private var deferredSeek: Float? = null

    private val playerDelegate = lazy {
        ExoPlayer.Builder(appContext).build().apply { addListener(playerListener) }
    }
    val exoPlayer: ExoPlayer by playerDelegate

    private val playerListener = object : Player.Listener {
        override fun onPlayerError(error: PlaybackException) {
            val preview = _state.value.isPreview
            stop()
            if (!preview) Toast.makeText(appContext, "Не удалось воспроизвести файл", Toast.LENGTH_SHORT).show()
        }

        override fun onRenderedFirstFrame() {
            val current = _state.value
            if (current.activeSequence >= 0 && current.mediaType.isChatVideo()) {
                _state.value = current.copy(hasVideoFrame = true)
            }
        }

        override fun onVideoSizeChanged(videoSize: VideoSize) {
            val current = _state.value
            if (current.activeSequence >= 0 && videoSize.width > 0 && videoSize.height > 0) {
                _state.value = current.copy(videoAspect = videoSize.width * videoSize.pixelWidthHeightRatio / videoSize.height)
            }
        }

        override fun onIsPlayingChanged(isPlaying: Boolean) {
            val current = _state.value
            if (current.activeSequence < 0) return
            _state.value = current.copy(isPlaying = isPlaying)
            if (isPlaying) startProgressTracking() else stopProgressTracking()
        }

        override fun onPlaybackStateChanged(playbackState: Int) {
            val current = _state.value
            if (current.activeSequence < 0) return
            _state.value = current.copy(isBuffering = playbackState == Player.STATE_BUFFERING)
            when (playbackState) {
                Player.STATE_READY -> {
                    val duration = exoPlayer.duration
                    val requested = deferredSeek
                    deferredSeek = null
                    if (requested != null && duration > 0) exoPlayer.seekTo((duration * requested.toDouble()).toLong())
                    updatePosition()
                    _state.value = _state.value.copy(isEnded = false)
                }
                Player.STATE_ENDED -> {
                    _state.value = _state.value.copy(
                        positionMs = _state.value.durationMs, isPlaying = false, isEnded = true
                    )
                    stopProgressTracking()
                    if (!current.isPreview && !current.mediaType.isChatVideo()) playNextInQueue()
                }
            }
        }
    }

    fun play(
        message: MessageItem,
        playbackQueue: List<ArchivedMediaItem> = emptyList(),
        startFraction: Float? = null
    ) {
        val mediaItem = buildMediaItem(message.mediaPath) ?: return
        queue = if (message.mediaType.isChatVideo()) emptyList() else playbackQueue
        queueIndex = queue.indexOfFirst { it.sequence == message.sequence }
        start(message, mediaItem, preview = false, startFraction = startFraction)
    }

    fun previewVideo(message: MessageItem) {
        val current = _state.value
        if (!message.mediaType.isChatVideo() || (current.activeSequence >= 0 && !current.isPreview && !current.isEnded)) return
        if (current.isPreview && current.activeSequence == message.sequence) return
        val mediaItem = buildMediaItem(message.mediaPath) ?: return
        queue = emptyList()
        queueIndex = -1
        start(message, mediaItem, preview = true, startFraction = null)
    }

    fun finishPreview() {
        if (_state.value.isPreview) stop()
    }

    fun continuePreviewWithAudio() {
        val current = _state.value
        if (!current.isPreview || current.activeSequence < 0) return
        _state.value = current.copy(isPreview = false)
        configurePlayer(preview = false)
        exoPlayer.play()
    }

    private fun start(
        message: MessageItem,
        mediaItem: MediaItem,
        preview: Boolean,
        startFraction: Float?,
        preferFloatingRound: Boolean = false
    ) {
        stopProgressTracking()
        deferredSeek = startFraction?.coerceIn(0f, 1f)
        _state.value = PlaybackState(
            activeSequence = message.sequence,
            isBuffering = true,
            durationMs = message.duration.coerceAtLeast(0) * 1000L,
            speed = _state.value.speed,
            title = when (message.mediaType) {
                "voice_message" -> "Голосовое сообщение"
                "video_message" -> "Видеокружок"
                "video_file" -> "Видео"
                else -> message.fileName.ifBlank { "Аудио" }
            },
            sender = message.displaySender.ifBlank { message.fromName },
            mediaType = message.mediaType,
            message = message,
            isPreview = preview,
            preferFloatingRound = preferFloatingRound
        )
        configurePlayer(preview)
        exoPlayer.setMediaItem(mediaItem)
        exoPlayer.prepare()
        exoPlayer.play()
    }

    private fun configurePlayer(preview: Boolean) {
        exoPlayer.volume = if (preview) 0f else 1f
        exoPlayer.repeatMode = if (preview) Player.REPEAT_MODE_ONE else Player.REPEAT_MODE_OFF
        exoPlayer.setAudioAttributes(AudioAttributes.DEFAULT, !preview)
        exoPlayer.playbackParameters = PlaybackParameters(if (preview) 1f else _state.value.speed)
    }

    private fun buildMediaItem(path: String): MediaItem? {
        if (path.isBlank()) return null
        val uri = if (path.startsWith("content:") || path.startsWith("file:")) Uri.parse(path)
            else File(path).takeIf(File::isFile)?.let(Uri::fromFile) ?: return null
        return MediaItem.fromUri(uri)
    }

    fun attachQueue(sequence: Long, items: List<ArchivedMediaItem>) {
        val current = _state.value
        if (current.activeSequence != sequence || current.isPreview || current.mediaType.isChatVideo()) return
        queue = items
        queueIndex = items.indexOfFirst { it.sequence == sequence }
        if (current.isEnded) playNextInQueue()
    }

    fun togglePlayPause() {
        val current = _state.value
        if (!playerDelegate.isInitialized() || current.activeSequence < 0) return
        if (current.isPreview) {
            continuePreviewWithAudio()
        } else if (current.isEnded) {
            exoPlayer.seekTo(0)
            _state.value = current.copy(isEnded = false)
            exoPlayer.play()
        } else if (exoPlayer.playWhenReady) {
            exoPlayer.pause()
        } else {
            exoPlayer.play()
        }
    }

    fun seekToFraction(fraction: Float) {
        if (!playerDelegate.isInitialized() || _state.value.activeSequence < 0) return
        val duration = exoPlayer.duration
        val requested = fraction.coerceIn(0f, 1f)
        if (duration > 0) seekToMs((duration * requested.toDouble()).toLong())
        else deferredSeek = requested
    }

    fun seekToMs(positionMs: Long) {
        if (!playerDelegate.isInitialized() || _state.value.activeSequence < 0) return
        val position = positionMs.coerceAtLeast(0)
        exoPlayer.seekTo(position)
        _state.value = _state.value.copy(positionMs = position, isEnded = false)
    }

    fun setSpeed(speed: Float) {
        if (!speed.isFinite() || speed <= 0f) return
        val current = _state.value
        _state.value = current.copy(speed = speed)
        if (playerDelegate.isInitialized() && !current.isPreview) exoPlayer.playbackParameters = PlaybackParameters(speed)
    }

    fun seekBy(deltaMs: Long) {
        val current = _state.value
        val duration = current.durationMs
        if (current.activeSequence < 0L || duration <= 0L) return
        seekToMs((current.positionMs + deltaMs).coerceIn(0L, duration))
    }

    fun playNextInQueue() = playQueueItem(step = 1)
    fun playPreviousInQueue() = playQueueItem(step = -1)

    fun showRoundInChat() {
        if (_state.value.preferFloatingRound) _state.value = _state.value.copy(preferFloatingRound = false)
    }

    private fun playQueueItem(step: Int) {
        if (queueIndex < 0) return
        var index = queueIndex + step
        while (index in queue.indices) {
            val next = queue[index]
            val mediaItem = buildMediaItem(next.mediaPath)
            if (mediaItem != null) {
                queueIndex = index
                start(next.asMessage(), mediaItem, preview = false, startFraction = null,
                    preferFloatingRound = next.mediaType == "video_message")
                return
            }
            index += step
        }
    }

    fun stop() {
        deferredSeek = null
        queue = emptyList()
        queueIndex = -1
        stopProgressTracking()
        _state.value = PlaybackState(speed = _state.value.speed)
        if (playerDelegate.isInitialized()) {
            exoPlayer.stop()
            exoPlayer.clearMediaItems()
        }
    }

    fun release() {
        scope.cancel()
        if (playerDelegate.isInitialized()) {
            exoPlayer.removeListener(playerListener)
            exoPlayer.release()
        }
    }

    private fun updatePosition() {
        _state.value = _state.value.copy(
            positionMs = exoPlayer.currentPosition.coerceAtLeast(0L),
            durationMs = exoPlayer.duration.takeIf { it > 0 } ?: _state.value.durationMs
        )
    }

    private fun startProgressTracking() {
        stopProgressTracking()
        progressJob = scope.launch {
            while (isActive && exoPlayer.isPlaying) {
                updatePosition()
                delay(80)
            }
        }
    }

    private fun stopProgressTracking() {
        progressJob?.cancel()
        progressJob = null
    }
}
