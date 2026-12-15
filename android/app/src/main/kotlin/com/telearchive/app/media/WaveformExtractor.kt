package com.telearchive.app.media

import android.content.Context
import android.util.LruCache
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.ensureActive
import android.media.MediaCodec
import android.media.MediaExtractor
import android.media.MediaFormat
import android.net.Uri
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import java.io.File
import java.nio.ByteBuffer
import java.nio.ByteOrder
import kotlin.math.abs
import kotlin.math.sin
import kotlin.math.sqrt

object WaveformExtractor {

    const val CHAT_BARS = 42
    private val cache = LruCache<String, FloatArray>(768)
    private val locks = Array(16) { Mutex() }
    private val decoderDispatcher = Dispatchers.IO.limitedParallelism(2)

    fun cached(path: String, bars: Int): FloatArray? =
        if (path.isBlank()) null else cache.get("$path|$bars")

    suspend fun getWaveform(context: Context? = null, path: String, bars: Int = 64): FloatArray = withContext(decoderDispatcher) {
        if (path.isBlank()) return@withContext placeholder(bars)
        val key = "$path|$bars"
        cache.get(key)?.let { return@withContext it }
        locks[(key.hashCode() and Int.MAX_VALUE) % locks.size].withLock {
            cache.get(key) ?: extractRms(context, path, bars)?.also { cache.put(key, it) } ?: placeholder(bars)
        }
    }

    fun placeholder(bars: Int = 64): FloatArray {
        val arr = FloatArray(bars)
        for (i in 0 until bars) {
            arr[i] = (0.18 + 0.56 * abs(sin(i * 0.71) * sin(i * 0.29 + 0.5))).toFloat()
        }
        return arr
    }

    private suspend fun extractRms(context: Context?, path: String, bars: Int): FloatArray? {
        val extractor = MediaExtractor()
        var codec: MediaCodec? = null
        try {
            if (path.startsWith("content:") && context != null) {
                val pfd = context.contentResolver.openFileDescriptor(Uri.parse(path), "r") ?: return null
                pfd.use {
                    extractor.setDataSource(it.fileDescriptor)
                }
            } else {
                val file = File(path)
                if (!file.exists()) return null
                extractor.setDataSource(file.absolutePath)
            }
            var audioTrackIndex = -1
            var format: MediaFormat? = null

            for (i in 0 until extractor.trackCount) {
                val f = extractor.getTrackFormat(i)
                val mime = f.getString(MediaFormat.KEY_MIME) ?: ""
                if (mime.startsWith("audio/")) {
                    audioTrackIndex = i
                    format = f
                    break
                }
            }
            if (audioTrackIndex < 0 || format == null) return null

            extractor.selectTrack(audioTrackIndex)
            val mime = format.getString(MediaFormat.KEY_MIME) ?: return null
            codec = MediaCodec.createDecoderByType(mime)
            codec.configure(format, null, null, 0)
            codec.start()

            val samples = ArrayList<Double>(10000)
            val bufferInfo = MediaCodec.BufferInfo()
            var inputEnded = false
            var isEos = false

            val timeoutUs = 5000L
            var readCount = 0

            while (!isEos && readCount < 1000) {
                currentCoroutineContext().ensureActive()
                readCount++
                val inputIndex = if (inputEnded) -1 else codec.dequeueInputBuffer(timeoutUs)
                if (inputIndex >= 0) {
                    val inputBuffer = codec.getInputBuffer(inputIndex) ?: break
                    val sampleSize = extractor.readSampleData(inputBuffer, 0)
                    if (sampleSize < 0) {
                        codec.queueInputBuffer(inputIndex, 0, 0, 0, MediaCodec.BUFFER_FLAG_END_OF_STREAM)
                        inputEnded = true
                    } else {
                        codec.queueInputBuffer(inputIndex, 0, sampleSize, extractor.sampleTime, 0)
                        extractor.advance()
                    }
                }

                var outputIndex = codec.dequeueOutputBuffer(bufferInfo, timeoutUs)
                while (outputIndex >= 0) {
                    val outputBuffer = codec.getOutputBuffer(outputIndex)
                    if (outputBuffer != null && bufferInfo.size > 0) {
                        val pcm = outputBuffer.duplicate().order(ByteOrder.LITTLE_ENDIAN)
                        pcm.position(bufferInfo.offset)
                        pcm.limit(bufferInfo.offset + bufferInfo.size)
                        val shortBuffer = pcm.asShortBuffer()
                        val step = (shortBuffer.remaining() / 64).coerceAtLeast(1)
                        var idx = 0
                        while (idx < shortBuffer.remaining()) {
                            val sample = shortBuffer.get(idx)
                            samples.add(abs(sample.toDouble() / 32768.0))
                            idx += step
                        }
                    }
                    codec.releaseOutputBuffer(outputIndex, false)
                    if ((bufferInfo.flags and MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) {
                        isEos = true
                        break
                    }
                    outputIndex = codec.dequeueOutputBuffer(bufferInfo, 0)
                }
            }

            if (samples.isEmpty()) return null

            // Bucket samples into bars
            val bucketSize = (samples.size.toDouble() / bars).coerceAtLeast(1.0)
            val result = FloatArray(bars)
            var maxRms = 0.001

            for (b in 0 until bars) {
                val start = (b * bucketSize).toInt().coerceAtMost(samples.size - 1)
                val end = ((b + 1) * bucketSize).toInt().coerceAtMost(samples.size)
                var sumSq = 0.0
                var cnt = 0
                for (s in start until end) {
                    val v = samples[s]
                    sumSq += v * v
                    cnt++
                }
                val rms = if (cnt > 0) sqrt(sumSq / cnt) else 0.0
                result[b] = rms.toFloat()
                if (rms > maxRms) maxRms = rms
            }

            // Normalize to [0.15 .. 1.0]
            for (b in 0 until bars) {
                val norm = (result[b] / maxRms).coerceIn(0.0, 1.0)
                result[b] = (0.15f + 0.85f * norm).toFloat()
            }

            return result
        } catch (cancelled: CancellationException) {
            throw cancelled
        } catch (_: Exception) {
            return null
        } finally {
            try { codec?.stop(); codec?.release() } catch (_: Exception) {}
            try { extractor.release() } catch (_: Exception) {}
        }
    }
}
