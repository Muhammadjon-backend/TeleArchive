using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Concentus.Oggfile;
using Concentus.Structs;
using NAudio.Wave;

namespace TeleArchiveNative
{
    // Decode locally, once. OGG/Opus never goes through a Windows video codec.
    internal static class PcmAudioCache
    {
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, Task<string>> Jobs = new Dictionary<string, Task<string>>(StringComparer.OrdinalIgnoreCase);

        public static Task<string> PrepareAsync(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new FileNotFoundException("Аудиофайл не найден", path);
            string key = Path.GetFullPath(path);
            FileInfo file = new FileInfo(key);
            key += "|" + file.Length.ToString(CultureInfo.InvariantCulture) + "|" + file.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture);
            lock (Gate)
            {
                Task<string> job;
                if (Jobs.TryGetValue(key, out job) && !job.IsFaulted && !job.IsCanceled) return job;
                job = Task.Run(delegate { return Prepare(path, key); });
                Jobs[key] = job;
                return job;
            }
        }

        private static string Prepare(string path, string key)
        {
            string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), SettingsStore.ProfileName, "audio-cache");
            Directory.CreateDirectory(directory);
            byte[] digest;
            using (SHA256 hash = SHA256.Create()) digest = hash.ComputeHash(Encoding.UTF8.GetBytes("pcm-v2|" + key));
            string name = BitConverter.ToString(digest).Replace("-", "").Substring(0, 32).ToLowerInvariant();
            string output = Path.Combine(directory, name + ".wav");
            if (ValidWave(output)) return output;
            string temporary = output + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                string extension = Path.GetExtension(path).ToLowerInvariant();
                if (extension == ".ogg" || extension == ".oga" || extension == ".opus") DecodeOpus(path, temporary);
                else
                {
                    // MP3, AAC/M4A and the audio track of MP4 use the documented
                    // Media Foundation reader, not late-bound WinRT reflection.
                    using (WaveStream reader = extension == ".wav" ? (WaveStream)new WaveFileReader(path) : new MediaFoundationReader(path))
                    {
                        if (reader.WaveFormat.Encoding != WaveFormatEncoding.Pcm || reader.WaveFormat.BitsPerSample != 16)
                            throw new NotSupportedException("Ожидался 16-битный PCM-аудиопоток");
                        WaveFileWriter.CreateWaveFile(temporary, reader);
                    }
                }
                if (!ValidWave(temporary)) throw new InvalidDataException("Декодер вернул пустой аудиопоток");
                if (File.Exists(output)) File.Delete(output);
                File.Move(temporary, output);
                PlaybackDiagnostics.Write("PCM ready: " + Path.GetFileName(path));
                return output;
            }
            catch (Exception error)
            {
                PlaybackDiagnostics.Write("PCM decode failed: " + Path.GetFileName(path) + "; " + error);
                throw;
            }
            finally { try { if (File.Exists(temporary)) File.Delete(temporary); } catch { } }
        }

        internal static void DecodeOpus(string source, string target)
        {
            // Asking Opus for stereo works for both mono and stereo input.
            OpusDecoder decoder = OpusDecoder.Create(48000, 2);
            using (FileStream input = File.OpenRead(source))
            using (WaveFileWriter output = new WaveFileWriter(target, new WaveFormat(48000, 16, 2)))
            {
                OpusOggReadStream stream = new OpusOggReadStream(decoder, input);
                while (stream.HasNextPacket)
                {
                    short[] samples = stream.DecodeNextPacket();
                    if (samples != null && samples.Length > 0) output.WriteSamples(samples, 0, samples.Length);
                }
            }
        }

        private static bool ValidWave(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                using (WaveFileReader reader = new WaveFileReader(path))
                    return reader.Length > 0 && reader.WaveFormat.Encoding == WaveFormatEncoding.Pcm && reader.WaveFormat.BitsPerSample == 16;
            }
            catch { return false; }
        }
    }

    // Fixed-output-rate PCM transport. Seeking changes the source sample index
    // and discards queued output buffers, so old audio cannot play after a seek.
    internal sealed class PcmTransport : IWaveProvider, IDisposable
    {
        private readonly WaveFileReader _reader;
        private readonly byte[] _cache = new byte[32768];
        private readonly object _gate = new object();
        private long _cacheFrame = -1;
        private int _cacheLength;
        private bool _disposed;
        public double FramePosition { get; set; }
        public double Rate { get; set; }
        public double Volume { get; set; }
        public WaveFormat WaveFormat { get { return _reader.WaveFormat; } }
        public long Frames { get { return _reader.Length / WaveFormat.BlockAlign; } }
        public TimeSpan Duration { get { return TimeSpan.FromSeconds((double)Frames / WaveFormat.SampleRate); } }

        public PcmTransport(string path)
        {
            _reader = new WaveFileReader(path);
            if (_reader.WaveFormat.Encoding != WaveFormatEncoding.Pcm || _reader.WaveFormat.BitsPerSample != 16)
                throw new InvalidDataException("PCM transport requires 16-bit PCM");
            Rate = 1;
            Volume = 1;
        }

        public int Read(byte[] buffer, int offset, int count)
        {
            lock (_gate)
            {
                if (_disposed) return 0;
                int written = 0;
                int align = WaveFormat.BlockAlign;
                while (written + align <= count && FramePosition < Frames)
                {
                    long frame = (long)FramePosition;
                    double fraction = FramePosition - frame;
                    for (int channel = 0; channel < WaveFormat.Channels; channel++)
                    {
                        int a = Sample(frame, channel);
                        int b = Sample(Math.Min(Frames - 1, frame + 1), channel);
                        int sample = (int)Math.Round((a + (b - a) * fraction) * Volume);
                        int destination = offset + written + channel * 2;
                        buffer[destination] = (byte)(sample & 255);
                        buffer[destination + 1] = (byte)((sample >> 8) & 255);
                    }
                    written += align;
                    FramePosition += Rate;
                }
                return written;
            }
        }

        private short Sample(long frame, int channel)
        {
            int align = WaveFormat.BlockAlign;
            if (frame < _cacheFrame || (frame - _cacheFrame) * align + align > _cacheLength)
            {
                long framesPerBlock = _cache.Length / align;
                _cacheFrame = frame / framesPerBlock * framesPerBlock;
                _reader.Position = _cacheFrame * align;
                _cacheLength = _reader.Read(_cache, 0, (int)(framesPerBlock * align));
            }
            int index = (int)((frame - _cacheFrame) * align) + channel * 2;
            return index + 1 < _cacheLength ? (short)(_cache[index] | _cache[index + 1] << 8) : (short)0;
        }

        public void Dispose() { lock (_gate) { _disposed = true; _reader.Dispose(); } }
    }

    internal interface IPcmOutput : IDisposable
    {
        bool IsPlaying { get; }
        long PositionBytes { get; }
        event Action<Exception> Stopped;
        void Init(IWaveProvider source);
        void Play();
        void Pause();
        void Stop();
    }

    internal sealed class WinMmPcmOutput : IPcmOutput
    {
        private readonly WaveOutEvent _output = new WaveOutEvent { DesiredLatency = 100, NumberOfBuffers = 2 };
        public event Action<Exception> Stopped;
        public bool IsPlaying { get { return _output.PlaybackState == PlaybackState.Playing; } }
        public long PositionBytes { get { return _output.GetPosition(); } }
        public WinMmPcmOutput()
        {
            _output.PlaybackStopped += delegate(object sender, StoppedEventArgs e)
            {
                Action<Exception> stopped = Stopped; if (stopped != null) stopped(e.Exception);
            };
        }
        public void Init(IWaveProvider source) { _output.Init(source); }
        public void Play() { _output.Play(); }
        public void Pause() { _output.Pause(); }
        public void Stop() { _output.Stop(); }
        public void Dispose() { _output.Dispose(); }
    }

    internal sealed class PcmAudioPlayer : IDisposable
    {
        private readonly object _stateGate = new object();
        private readonly string _path;
        private PcmTransport _transport;
        private IPcmOutput _output;
        private readonly Func<IPcmOutput> _createOutput;
        private TimeSpan _origin;
        private TimeSpan _duration;
        private double _volume = 1, _rate = 1;
        private bool _disposed;
        private volatile bool _ended;
        public bool HasEnded { get { return _ended; } }
        public int Revision { get; private set; }
        public event Action Ended;
        public event Action<int> Completed;
        public event Action<Exception> Failed;
        public TimeSpan Duration { get { return _duration; } }
        public bool IsPlaying { get { return _output != null && _output.IsPlaying; } }
        public double Volume { get { return _volume; } set { _volume = Math.Max(0, Math.Min(1, value)); if (_transport != null) _transport.Volume = _volume; } }
        public double Rate
        {
            get { return _rate; }
            set
            {
                double rate = Math.Max(0.5, Math.Min(2, value));
                if (Math.Abs(rate - _rate) < 0.001) return;
                TimeSpan position = Position; bool playing = IsPlaying;
                _rate = rate; Seek(position, playing);
            }
        }
        public TimeSpan Position
        {
            get
            {
                if (_output == null || _transport == null) return _origin;
                if (_ended) return _duration;
                double seconds = (double)_output.PositionBytes / _transport.WaveFormat.AverageBytesPerSecond * _rate;
                return TimeSpan.FromTicks(Math.Min(_duration.Ticks, _origin.Ticks + (long)(seconds * TimeSpan.TicksPerSecond)));
            }
        }

        public PcmAudioPlayer(string path) : this(path, delegate { return new WinMmPcmOutput(); }) { }
        internal PcmAudioPlayer(string path, Func<IPcmOutput> createOutput) { _path = path; _createOutput = createOutput; Seek(TimeSpan.Zero, false); }
        public void Play() { if (_output != null) _output.Play(); }
        public void Pause() { if (_output != null) _output.Pause(); }

        public void Seek(TimeSpan position, bool resume)
        {
            if (_disposed) return;
            CloseOutput();
            _transport = new PcmTransport(_path) { Rate = _rate, Volume = _volume };
            _duration = _transport.Duration;
            _origin = TimeSpan.FromTicks(Math.Max(0, Math.Min(_duration.Ticks, position.Ticks)));
            _transport.FramePosition = _origin.TotalSeconds * _transport.WaveFormat.SampleRate;
            IPcmOutput output = _createOutput();
            _output = output;
            output.Stopped += delegate(Exception error)
            {
                int revision;
                lock (_stateGate)
                {
                    if (_disposed || !ReferenceEquals(_output, output) || _ended) return;
                    if (error == null) _ended = true;
                    revision = Revision;
                }
                if (error != null) { Action<Exception> failed = Failed; if (failed != null) failed(error); }
                else
                {
                    Action<int> completed = Completed; if (completed != null) completed(revision);
                    Action ended = Ended; if (ended != null) ended();
                }
            };
            try { output.Init(_transport); if (resume) output.Play(); }
            catch { CloseOutput(); throw; }
        }

        private void CloseOutput()
        {
            IPcmOutput output;
            PcmTransport transport;
            lock (_stateGate)
            {
                output = _output; _output = null;
                transport = _transport; _transport = null;
                Revision++; _ended = false;
            }
            if (output != null) { output.Stop(); output.Dispose(); }
            if (transport != null) transport.Dispose();
        }
        public void Dispose() { _disposed = true; CloseOutput(); }
    }
}
