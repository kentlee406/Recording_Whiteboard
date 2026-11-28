using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using SharpAvi;
using SharpAvi.Codecs;
using SharpAvi.Output;

namespace Recording_Whiteboard
{
    public class ScreenRecorder : IDisposable
    {
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint p);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint p);

        private AviWriter? _writer;
        private IAviVideoStream? _videoStream;
        private IAviAudioStream? _audioStream;
        private WasapiLoopbackCapture? _loopbackCapture;
        private IWaveIn? _micCapture;
        private Thread? _recordingThread;
        private ConcurrentQueue<byte[]> _audioQueue = new();
        private ConcurrentQueue<byte[]> _micQueue  = new();
        private WaveFileWriter? _micDiagWriter;   // 診斷用：錄製純麥克風 WAV
        private bool _isRecording;
        private bool _disposed;
        private int _frameWidth;
        private int _frameHeight;
        private int _captureX;
        private int _captureY;
        private int _audioSampleRate = 44100;
        private byte[] _audioAccumulator = Array.Empty<byte>(); // 跨幀音訊緩衝
        private System.Diagnostics.Stopwatch? _frameStopwatch; // 追蹤每幀實際耗時
        private long _lastFrameMs = -1;                        // 上一幀時間戳記
        private volatile int _videoFramesWritten;              // 已寫入幀數（FPS 修正用）
        private volatile int _micCallbackCount;                // 診斷：micCallbackCount > 0 表示 mic 正常輸入
        private readonly object _writeLock = new();

        // IEEE-float sub-type GUID used by WASAPI Shared-mode (WaveFormatExtensible)
        private static readonly Guid SubTypeIeeeFloat = new("00000003-0000-0010-8000-00AA00389B71");

        public int FrameRate { get; set; } = 15;
        public string? OutputPath { get; private set; }
        /// <summary>null = full primary screen. Set before calling StartRecording.</summary>
        public Rectangle? CaptureRegion { get; set; }

        public event EventHandler<string>? ErrorOccurred;
        public event EventHandler? RecordingStarted;
        public event EventHandler? RecordingStopped;

        public bool IsRecording => _isRecording;

        public void StartRecording(string outputPath)
        {
            if (_isRecording) return;
            try
            {
                OutputPath = outputPath;

                // Determine capture bounds
                var screen = Screen.PrimaryScreen ?? Screen.AllScreens[0];
                var bounds = CaptureRegion ?? screen.Bounds;
                _captureX    = bounds.X;
                _captureY    = bounds.Y;
                _frameWidth  = bounds.Width  % 2 == 0 ? bounds.Width  : bounds.Width  - 1;
                _frameHeight = bounds.Height % 2 == 0 ? bounds.Height : bounds.Height - 1;

                _writer = new AviWriter(outputPath) { FramesPerSecond = FrameRate, EmitIndex1 = true };
                // Use GDI+ JPEG encoder (much faster than WPF-based MotionJpegVideoEncoderWpf)
                var encoder = new GdiJpegVideoEncoder(_frameWidth, _frameHeight, quality: 70);
                _videoStream = _writer.AddEncodingVideoStream(encoder, true, _frameWidth, _frameHeight);
                _videoStream.Name = "Video";

                try { using var tmp = new WasapiLoopbackCapture(); _audioSampleRate = tmp.WaveFormat.SampleRate; }
                catch { _audioSampleRate = 44100; }
                _audioStream = _writer.AddAudioStream(channelCount: 2, samplesPerSecond: _audioSampleRate, bitsPerSample: 16);
                _audioStream.Name = "Audio";

                _isRecording = true;
                _audioAccumulator = Array.Empty<byte>();
                _videoFramesWritten = 0;
                _lastFrameMs = -1;
                _frameStopwatch = System.Diagnostics.Stopwatch.StartNew();

                // 診斷用 WAV：停止後聆聽此檔案確認麥克風是否有錄到聲音
                string diagPath = Path.Combine(
                    Path.GetDirectoryName(outputPath) ?? ".",
                    Path.GetFileNameWithoutExtension(outputPath) + "_mic_diag.wav");
                _micDiagWriter = new WaveFileWriter(diagPath, new WaveFormat(_audioSampleRate, 16, 2));

                StartAudioCapture();

                // GDI+ encoder does not require STA; use regular background thread
                _recordingThread = new Thread(RecordingLoop) { IsBackground = true, Name = "RecordingThread" };
                _recordingThread.Start();

                RecordingStarted?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                _isRecording = false;
                ErrorOccurred?.Invoke(this, $"錄影啟動失敗: {ex.Message}");
                Cleanup();
            }
        }

        private void StartAudioCapture()
        {
            // ── 系統音訊 (WASAPI Loopback) ──
            try
            {
                _loopbackCapture = new WasapiLoopbackCapture();
                _loopbackCapture.DataAvailable += OnAudioData;
                _loopbackCapture.RecordingStopped += (s, e) =>
                {
                    if (e.Exception != null)
                        ErrorOccurred?.Invoke(this, $"系統音訊錄製中斷: {e.Exception.Message}");
                };
                _loopbackCapture.StartRecording();
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"無法錄製系統音訊: {ex.Message}");
                _loopbackCapture?.Dispose();
                _loopbackCapture = null;
            }

            // ── 麥克風 (WinMM WaveInEvent) ──
            // WaveInEvent bypasses WASAPI Communications mode and its Acoustic Echo
            // Cancellation, which silences the mic when loopback is captured simultaneously.
            try
            {
                var micCapture = new WaveInEvent
                {
                    DeviceNumber       = 0,  // device 0 = system default input
                    WaveFormat         = new WaveFormat(_audioSampleRate, 16, 2),
                    BufferMilliseconds = 50
                };
                _micCallbackCount = 0;
                micCapture.DataAvailable    += OnMicData;
                micCapture.RecordingStopped += (s, e) =>
                {
                    if (e.Exception != null)
                        ErrorOccurred?.Invoke(this, $"麥克風錄製中斷: {e.Exception.Message}");
                };
                _micCapture = micCapture; // assign BEFORE StartRecording to avoid null race
                micCapture.StartRecording();
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"無法錄製麥克風 (請至 Windows 設定 → 隱私 → 麥克風，確認允許桌面應用程式存取): {ex.Message}");
                _micCapture?.Dispose();
                _micCapture = null;
            }
        }

        private void OnAudioData(object? sender, WaveInEventArgs e)
        {
            if (!_isRecording || e.BytesRecorded == 0) return;
            try
            {
                var fmt = _loopbackCapture!.WaveFormat;
                byte[] pcm = ConvertToPcm16Stereo(e.Buffer, e.BytesRecorded, fmt);
                if (pcm.Length > 0) _audioQueue.Enqueue(pcm);
            }
            catch { }
        }

        private void OnMicData(object? sender, WaveInEventArgs e)
        {
            if (!_isRecording || e.BytesRecorded == 0) return;
            _micCallbackCount++;
            try
            {
                var fmt = _micCapture!.WaveFormat;
                byte[] pcm = ConvertToPcm16Stereo(e.Buffer, e.BytesRecorded, fmt);
                if (pcm.Length > 0)
                {
                    _micQueue.Enqueue(pcm);
                    _micDiagWriter?.Write(pcm, 0, pcm.Length);
                }
                else
                    System.Diagnostics.Debug.WriteLine($"[Mic] ConvertToPcm16Stereo returned empty: fmt={fmt.Encoding}/{fmt.SampleRate}/{fmt.BitsPerSample}ch{fmt.Channels}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Mic] OnMicData exception: {ex.Message}");
            }
        }

        private static byte[] ConvertToPcm16Stereo(byte[] buf, int len, WaveFormat fmt)
        {
            // WASAPI Shared-mode returns WaveFormatExtensible (Encoding == Extensible).
            // Map it to a plain WaveFormat and recurse so the existing cases handle it.
            if (fmt is WaveFormatExtensible wfe)
            {
                WaveFormat mapped = (wfe.SubFormat == SubTypeIeeeFloat)
                    ? WaveFormat.CreateIeeeFloatWaveFormat(fmt.SampleRate, fmt.Channels)
                    : new WaveFormat(fmt.SampleRate, wfe.BitsPerSample, fmt.Channels);
                return ConvertToPcm16Stereo(buf, len, mapped);
            }
            // Stereo 16-bit PCM: pass through directly
            if (fmt.Encoding == WaveFormatEncoding.Pcm && fmt.BitsPerSample == 16 && fmt.Channels == 2)
            {
                var r = new byte[len]; Array.Copy(buf, r, len); return r;
            }
            // Mono 16-bit PCM: duplicate each sample to L and R
            if (fmt.Encoding == WaveFormatEncoding.Pcm && fmt.BitsPerSample == 16 && fmt.Channels == 1)
            {
                int samples = len / 2;
                byte[] output = new byte[samples * 4];
                for (int i = 0; i < samples; i++)
                {
                    output[i * 4]     = buf[i * 2];
                    output[i * 4 + 1] = buf[i * 2 + 1];
                    output[i * 4 + 2] = buf[i * 2];
                    output[i * 4 + 3] = buf[i * 2 + 1];
                }
                return output;
            }
            // Stereo 24-bit PCM → 16-bit stereo
            if (fmt.Encoding == WaveFormatEncoding.Pcm && fmt.BitsPerSample == 24 && fmt.Channels == 2)
            {
                int frames = len / 6;
                byte[] output = new byte[frames * 4];
                for (int i = 0; i < frames; i++)
                {
                    int ls = buf[i * 6 + 0] | (buf[i * 6 + 1] << 8) | ((sbyte)buf[i * 6 + 2] << 16);
                    int rs = buf[i * 6 + 3] | (buf[i * 6 + 4] << 8) | ((sbyte)buf[i * 6 + 5] << 16);
                    short l16 = (short)(ls >> 8);
                    short r16 = (short)(rs >> 8);
                    output[i * 4]     = (byte)(l16 & 0xFF);
                    output[i * 4 + 1] = (byte)((l16 >> 8) & 0xFF);
                    output[i * 4 + 2] = (byte)(r16 & 0xFF);
                    output[i * 4 + 3] = (byte)((r16 >> 8) & 0xFF);
                }
                return output;
            }
            // Mono 24-bit PCM → 16-bit stereo
            if (fmt.Encoding == WaveFormatEncoding.Pcm && fmt.BitsPerSample == 24 && fmt.Channels == 1)
            {
                int frames = len / 3;
                byte[] output = new byte[frames * 4];
                for (int i = 0; i < frames; i++)
                {
                    int sv  = buf[i * 3 + 0] | (buf[i * 3 + 1] << 8) | ((sbyte)buf[i * 3 + 2] << 16);
                    short s16 = (short)(sv >> 8);
                    output[i * 4]     = (byte)(s16 & 0xFF);
                    output[i * 4 + 1] = (byte)((s16 >> 8) & 0xFF);
                    output[i * 4 + 2] = (byte)(s16 & 0xFF);
                    output[i * 4 + 3] = (byte)((s16 >> 8) & 0xFF);
                }
                return output;
            }
            // IEEE Float (stereo or mono): convert to 16-bit stereo
            if (fmt.Encoding == WaveFormatEncoding.IeeeFloat)
            {
                int inChannels = fmt.Channels;
                int frames = len / (inChannels * 4);
                byte[] output = new byte[frames * 4];
                for (int i = 0; i < frames; i++)
                {
                    float l  = BitConverter.ToSingle(buf, i * inChannels * 4);
                    float r2 = inChannels >= 2 ? BitConverter.ToSingle(buf, (i * inChannels + 1) * 4) : l;
                    l  = Math.Max(-1f, Math.Min(1f, l));
                    r2 = Math.Max(-1f, Math.Min(1f, r2));
                    short ls = (short)(l  * 32767);
                    short rs = (short)(r2 * 32767);
                    output[i * 4]     = (byte)(ls & 0xFF);
                    output[i * 4 + 1] = (byte)((ls >> 8) & 0xFF);
                    output[i * 4 + 2] = (byte)(rs & 0xFF);
                    output[i * 4 + 3] = (byte)((rs >> 8) & 0xFF);
                }
                return output;
            }
            return Array.Empty<byte>();
        }

        private void RecordingLoop()
        {
            timeBeginPeriod(1); // Raise Windows timer resolution to 1 ms
            try
            {
                int frameIntervalMs = 1000 / FrameRate;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                long expectedMs = frameIntervalMs;

                while (_isRecording)
                {
                    try { CaptureAndWriteFrame(); }
                    catch (Exception ex)
                    {
                        if (_isRecording)
                            ErrorOccurred?.Invoke(this, $"幀寫入錯誤: {ex.Message}");
                    }
                    long sleepMs = expectedMs - sw.ElapsedMilliseconds;
                    if (sleepMs > 0) Thread.Sleep((int)sleepMs);
                    expectedMs += frameIntervalMs;
                }
            }
            finally
            {
                timeEndPeriod(1);
            }
        }

        private void CaptureAndWriteFrame()
        {
            byte[] frameData;
            using (var bmp = new Bitmap(_frameWidth, _frameHeight, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                    g.CopyFromScreen(_captureX, _captureY, 0, 0,
                                     new Size(_frameWidth, _frameHeight),
                                     CopyPixelOperation.SourceCopy);

                var rect = new Rectangle(0, 0, _frameWidth, _frameHeight);
                var bd   = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                // Top-down copy (GdiJpegVideoEncoder expects top-down BGRA32)
                frameData = new byte[Math.Abs(bd.Stride) * _frameHeight];
                Marshal.Copy(bd.Scan0, frameData, 0, frameData.Length);
                bmp.UnlockBits(bd);
            }

            lock (_writeLock)
            {
                long now = _frameStopwatch!.ElapsedMilliseconds;
                int intervalMs = _lastFrameMs < 0
                    ? (1000 / FrameRate)
                    : (int)Math.Clamp(now - _lastFrameMs, 10, 2000);
                _lastFrameMs = now;

                _videoStream?.WriteFrame(true, frameData, 0, frameData.Length);
                int audioTarget = (int)((long)intervalMs * _audioSampleRate * 4L / 1000L);
                audioTarget = Math.Max(4, (audioTarget / 4) * 4);
                WriteQueuedAudio(audioTarget);
                _videoFramesWritten++;
            }
        }

        private void WriteQueuedAudio(int targetBytes = 0)
        {
            if (targetBytes <= 0) targetBytes = (_audioSampleRate / FrameRate) * 4; // fallback: 1 nominal frame
            targetBytes = Math.Max(4, (targetBytes / 4) * 4);

            // 收集新音訊
            var sysChunks = new System.Collections.Generic.List<byte[]>();
            int sysTotal = 0;
            while (_audioQueue.TryDequeue(out var c)) { sysChunks.Add(c); sysTotal += c.Length; }

            var micChunks = new System.Collections.Generic.List<byte[]>();
            int micTotal = 0;
            while (_micQueue.TryDequeue(out var c)) { micChunks.Add(c); micTotal += c.Length; }

            System.Diagnostics.Debug.WriteLine($"[Mix] sys={sysTotal} mic={micTotal} target={targetBytes}");

            byte[] micPcm = CombineChunks(micChunks, micTotal);
            byte[] sysPcm = CombineChunks(sysChunks, sysTotal);

            // 診斷：記錄前 5 幀的峰値確認信號存在
            if (_videoFramesWritten < 5)
            {
                short mp = 0, sp = 0;
                for (int i = 0; i + 1 < micPcm.Length; i += 2) { short s = (short)Math.Abs((int)BitConverter.ToInt16(micPcm, i)); if (s > mp) mp = s; }
                for (int i = 0; i + 1 < sysPcm.Length; i += 2) { short s = (short)Math.Abs((int)BitConverter.ToInt16(sysPcm, i)); if (s > sp) sp = s; }
                System.Diagnostics.Debug.WriteLine($"[Peak] frame={_videoFramesWritten} mic={mp} sys={sp}");
            }

            if (micPcm.Length > 0) micPcm = BoostGain(micPcm, 8.0f);  // 麥克風增益 8×
            if (sysPcm.Length > 0) sysPcm = BoostGain(sysPcm, 0.6f);  // 系統音訊衰減至 60%，避免壓制麥克風

            byte[] newAudio = (sysPcm.Length == 0 && micPcm.Length == 0)
                ? Array.Empty<byte>()
                : MixAudio(sysPcm, micPcm);

            // 合併 accumulator + 新音訊
            byte[] combined;
            if (_audioAccumulator.Length == 0)
                combined = newAudio;
            else if (newAudio.Length == 0)
                combined = _audioAccumulator;
            else
            {
                combined = new byte[_audioAccumulator.Length + newAudio.Length];
                Array.Copy(_audioAccumulator, combined, _audioAccumulator.Length);
                Array.Copy(newAudio, 0, combined, _audioAccumulator.Length, newAudio.Length);
            }

            // 寫入 targetBytes 並把多餘音訊保留給下一幀
            if (combined.Length >= targetBytes)
            {
                _audioStream!.WriteBlock(combined, 0, targetBytes);
                int excess = combined.Length - targetBytes;
                if (excess > _audioSampleRate * 4) // 積壓超過 1 秒則丟棄
                    _audioAccumulator = Array.Empty<byte>();
                else
                {
                    _audioAccumulator = new byte[excess];
                    if (excess > 0)
                        Array.Copy(combined, targetBytes, _audioAccumulator, 0, excess);
                }
            }
            else
            {
                // 資料不足，補靜音至 targetBytes
                byte[] padded = new byte[targetBytes];
                Array.Copy(combined, padded, combined.Length);
                _audioStream!.WriteBlock(padded, 0, targetBytes);
                _audioAccumulator = Array.Empty<byte>();
            }
        }

        private static byte[] CombineChunks(System.Collections.Generic.List<byte[]> chunks, int total)
        {
            if (total == 0) return Array.Empty<byte>();
            var result = new byte[total]; int off = 0;
            foreach (var c in chunks) { Array.Copy(c, 0, result, off, c.Length); off += c.Length; }
            return result;
        }

        private static byte[] BoostGain(byte[] pcm, float gain)
        {
            var result = new byte[pcm.Length];
            for (int i = 0; i + 1 < pcm.Length; i += 2)
            {
                short s = BitConverter.ToInt16(pcm, i);
                short boosted = (short)Math.Clamp((int)(s * gain), short.MinValue, short.MaxValue);
                result[i]     = (byte)(boosted & 0xFF);
                result[i + 1] = (byte)((boosted >> 8) & 0xFF);
            }
            return result;
        }

        private static byte[] MixAudio(byte[] a, byte[] b)
        {
            if (a.Length == 0) return b;
            if (b.Length == 0) return a;
            int len = Math.Max(a.Length, b.Length);
            if (len % 4 != 0) len = (len / 4 + 1) * 4;
            var result = new byte[len];
            for (int i = 0; i + 3 < len; i += 4)
            {
                short aL = (i + 1 < a.Length) ? BitConverter.ToInt16(a, i)     : (short)0;
                short aR = (i + 3 < a.Length) ? BitConverter.ToInt16(a, i + 2) : (short)0;
                short bL = (i + 1 < b.Length) ? BitConverter.ToInt16(b, i)     : (short)0;
                short bR = (i + 3 < b.Length) ? BitConverter.ToInt16(b, i + 2) : (short)0;
                BitConverter.TryWriteBytes(result.AsSpan(i, 2),
                    (short)Math.Clamp(aL + bL, short.MinValue, short.MaxValue));
                BitConverter.TryWriteBytes(result.AsSpan(i + 2, 2),
                    (short)Math.Clamp(aR + bR, short.MinValue, short.MaxValue));
            }
            return result;
        }

        public void StopRecording()
        {
            if (!_isRecording) return;
            _isRecording = false;

            _loopbackCapture?.StopRecording();
            _loopbackCapture?.Dispose();
            _loopbackCapture = null;

            _micCapture?.StopRecording();
            _micCapture?.Dispose();
            _micCapture = null;

            _recordingThread?.Join(3000);
            _recordingThread = null;

            double elapsedSec = _frameStopwatch?.Elapsed.TotalSeconds ?? 0;
            int frameCount = _videoFramesWritten;

            lock (_writeLock)
            {
                WriteQueuedAudio(); // 把剩餘音訊 flush 出去
                _micDiagWriter?.Dispose();
                _micDiagWriter = null;
                _writer?.Close();
                _writer = null;
            }

            // 修補 AVI 標頭 FPS，讓播放速度等於實際錄影速度
            if (frameCount > 0 && elapsedSec > 0.5 && OutputPath != null)
                PatchAviFrameRate(OutputPath, frameCount, elapsedSec);

            System.Diagnostics.Debug.WriteLine($"[Mic] Total callbacks received: {_micCallbackCount}");
            if (_micCallbackCount == 0)
                ErrorOccurred?.Invoke(this, "[診斷] 麥克風回呼次數 = 0：WaveInEvent 未收到任何音訊資料。請確認麥克風未靜音，或裝置編號是否正確。");

            RecordingStopped?.Invoke(this, EventArgs.Empty);
        }

        // 修補 AVI 檔案標頭中的 FPS 欄位，使播放速度等於實際錄影速度。
        // SharpAVI 不允許在寫入影格後更改 FPS，因此在 Close() 之後直接修改二進位標頭。
        // 偏移量為 SharpAVI 輸出格式的固定位置（經實測確認）：
        //   offset  32 : AVIMAINHEADER.dwMicroSecPerFrame
        //   offset 128 : video AVISTREAMHEADER.dwScale
        //   offset 132 : video AVISTREAMHEADER.dwRate
        private static void PatchAviFrameRate(string path, int frames, double elapsedSec)
        {
            if (!File.Exists(path)) return;
            try
            {
                uint microSecPerFrame = (uint)Math.Round(elapsedSec * 1_000_000.0 / frames);
                const uint scale = 1000u; // ms 精度
                uint rate = (uint)Math.Max(1, Math.Round(frames * 1000.0 / elapsedSec));

                using var fs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite);
                fs.Seek(32, SeekOrigin.Begin);
                fs.Write(BitConverter.GetBytes(microSecPerFrame), 0, 4);
                fs.Seek(128, SeekOrigin.Begin);
                fs.Write(BitConverter.GetBytes(scale), 0, 4);
                fs.Write(BitConverter.GetBytes(rate), 0, 4); // offset 132，緊接著 scale
            }
            catch { } // best-effort，失敗不影響檔案完整性
        }

        private void Cleanup()
        {
            _loopbackCapture?.StopRecording();
            _loopbackCapture?.Dispose();
            _loopbackCapture = null;
            _micCapture?.StopRecording();
            _micCapture?.Dispose();
            _micCapture = null;
            try { _writer?.Close(); } catch { }
            _writer = null;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                if (_isRecording) StopRecording();
                else Cleanup();
                _disposed = true;
            }
        }
    }
}
