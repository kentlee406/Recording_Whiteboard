using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Recording_Whiteboard
{
    public partial class Form1 : Form
    {
        private readonly ScreenRecorder _recorder = new();
        private WhiteboardCanvas? _whiteboardCanvas;
        private WhiteboardToolbar? _whiteboardToolbar;
        private System.Windows.Forms.Timer _uiTimer = new();
        private DateTime _recordingStart;

        // 設定檔路徑
        private static readonly string SettingsDir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                         "Recording_Whiteboard");
        private static readonly string SettingsFile = Path.Combine(SettingsDir, "savepath.txt");

        public Form1()
        {
            InitializeComponent();
            SetupRecorder();
            SetupTimer();
            txtPath.Text = LoadSavedPath();
        }

        private string LoadSavedPath()
        {
            try
            {
                if (File.Exists(SettingsFile))
                {
                    string saved = File.ReadAllText(SettingsFile).Trim();
                    if (Directory.Exists(saved)) return saved;
                }
            }
            catch { }
            return Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
        }

        private void SavePath(string dir)
        {
            try
            {
                Directory.CreateDirectory(SettingsDir);
                File.WriteAllText(SettingsFile, dir);
            }
            catch { }
        }

        private void SetupRecorder()
        {
            _recorder.ErrorOccurred += (s, msg) =>
                Invoke(() => MessageBox.Show(msg, "錄影錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning));
            _recorder.RecordingStarted += (s, e) =>
                Invoke(() => { lblStatus.Text = "● 錄影中"; lblStatus.ForeColor = Color.Red; btnStart.Enabled = false; btnStop.Enabled = true; });
            _recorder.RecordingStopped += (s, e) =>
            {
                Invoke(() =>
                {
                    lblStatus.Text = "⌛ MP4 轉碼中...";
                    lblStatus.ForeColor = Color.Orange;
                    btnStart.Enabled = false;
                    btnStop.Enabled = false;
                });

                Task.Run(async () =>
                {
                    string aviPath = _recorder.OutputPath ?? "";
                    string? finalPath = null;

                    if (File.Exists(aviPath))
                        finalPath = await TryConvertToMp4Async(aviPath);

                    Invoke(() =>
                    {
                        lblStatus.Text = "⬛ 停止";
                        lblStatus.ForeColor = Color.Gray;
                        btnStart.Enabled = true;
                        btnStop.Enabled = false;

                        if (!string.IsNullOrEmpty(aviPath))
                        {
                            string restoredDir = Path.GetDirectoryName(aviPath) ?? txtPath.Text;
                            txtPath.Text = restoredDir;
                            SavePath(restoredDir);
                        }

                        finalPath ??= File.Exists(aviPath) ? aviPath : null;
                        if (!string.IsNullOrEmpty(finalPath))
                        {
                            var result = MessageBox.Show(
                                $"錄影已儲存至:\n{finalPath}\n\n是否開啟所在資料夾?",
                                "錄影完成",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Information);
                            if (result == DialogResult.Yes)
                            {
                                try { System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{finalPath}\""); }
                                catch { }
                            }
                        }
                    });
                });
            };
        }

        private void SetupTimer()
        {
            _uiTimer.Interval = 500;
            _uiTimer.Tick += (s, e) =>
            {
                if (_recorder.IsRecording)
                {
                    var elapsed = DateTime.Now - _recordingStart;
                    lblTimer.Text = elapsed.ToString(@"hh\:mm\:ss");
                }
            };
            _uiTimer.Start();
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            string dir = txtPath.Text.Trim();
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                MessageBox.Show("請先設定有效的存放資料夾。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string filename = $"錄影_{DateTime.Now:yyyyMMdd_HHmmss}.avi";
            string path = Path.Combine(dir, filename);

            _recordingStart = DateTime.Now;
            lblTimer.Text = "00:00:00";
            txtPath.Text = path;  // 顯示完整存檔路徑
            _recorder.StartRecording(path);
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using var dlg = new FolderBrowserDialog
            {
                Description = "選擇錄影檔案存放資料夾",
                UseDescriptionForTitle = true,
                SelectedPath = Directory.Exists(txtPath.Text)
                    ? txtPath.Text
                    : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)
            };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                txtPath.Text = dlg.SelectedPath;
                SavePath(dlg.SelectedPath);
            }
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            if (!_recorder.IsRecording) return;
            btnStop.Enabled = false;
            lblStatus.Text = "⌛ 儲存中...";
            lblStatus.ForeColor = Color.Orange;
            // Run on background thread — joins capture/writer threads and finalises the temporary AVI file.
            // RecordingStopped then converts the final file to MP4 and updates the UI.
            Task.Run(() => _recorder.StopRecording());
        }

        private void btnWhiteboard_Click(object sender, EventArgs e)
        {
            if (_whiteboardCanvas == null || _whiteboardCanvas.IsDisposed)
            {
                _whiteboardCanvas = new WhiteboardCanvas();
                _whiteboardToolbar = new WhiteboardToolbar(_whiteboardCanvas);
                _whiteboardCanvas.OverlayToolbar = _whiteboardToolbar;
                _whiteboardCanvas.FormClosed += (s, ev) => { _whiteboardToolbar?.Close(); btnWhiteboard.Text = "🖊 白板工具"; };
            }

            if (_whiteboardCanvas.Visible)
            {
                _whiteboardCanvas.Hide();
                _whiteboardToolbar?.Hide();
                btnWhiteboard.Text = "🖊 白板";
            }
            else
            {
                _whiteboardCanvas.Show();
                _whiteboardToolbar?.Show();
                btnWhiteboard.Text = "✕ 關閉白板";
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_recorder.IsRecording)
            {
                var result = MessageBox.Show("錄影中，確定要結束嗎?", "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.No) { e.Cancel = true; return; }
                _recorder.StopRecording();
            }
            _uiTimer.Stop();
            _whiteboardCanvas?.Close();
            _recorder.Dispose();
            base.OnFormClosing(e);
        }

        /// <summary>
        /// 對指定 AVI 檔使用 ffmpeg 轉換成 MP4。
        /// 若找不到 ffmpeg 或轉換失敗則回傳 null，AVI 檔仍然保留。
        /// </summary>
        private static async Task<string?> TryConvertToMp4Async(string aviPath)
        {
            string? ffmpeg = FindFfmpeg();
            if (ffmpeg == null)
            {
                System.Diagnostics.Debug.WriteLine("[FFmpeg] ffmpeg.exe was not found.");
                return null;
            }

            string mp4Path = Path.ChangeExtension(aviPath, ".mp4");
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName              = ffmpeg,
                    Arguments             = $"-y -i \"{aviPath}\" -c:v libx264 -preset fast -crf 23 -c:a aac -b:a 192k \"{mp4Path}\"",
                    UseShellExecute       = false,
                    CreateNoWindow        = true,
                };
                using var proc = System.Diagnostics.Process.Start(psi);
                if (proc == null) return null;

                using var timeout = new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(10));
                try
                {
                    await proc.WaitForExitAsync(timeout.Token);
                }
                catch (System.OperationCanceledException)
                {
                    if (!proc.HasExited) proc.Kill(true);
                    System.Diagnostics.Debug.WriteLine("[FFmpeg] Conversion timed out after 10 minutes.");
                    return null;
                }

                if (proc.ExitCode == 0 && File.Exists(mp4Path))
                {
                    File.Delete(aviPath);
                    string diagWav = Path.ChangeExtension(aviPath, null) + "_mic_diag.wav";
                    if (File.Exists(diagWav)) File.Delete(diagWav);
                    return mp4Path;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[FFmpeg] Conversion failed: {ex.Message}");
                return null;
            }
            return null;
        }

        private static string? FindFfmpeg()
        {
            foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                string candidate = Path.Combine(dir.Trim(), "ffmpeg.exe");
                if (File.Exists(candidate)) return candidate;
            }
            string[] known = [
                Path.Combine(AppContext.BaseDirectory, "Tools", "ffmpeg", "ffmpeg.exe"),
                Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe"),
                @"C:\ffmpeg\bin\ffmpeg.exe",
                @"C:\Program Files\ffmpeg\bin\ffmpeg.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                             @"Microsoft\WinGet\Packages\ffmpeg.exe"),
            ];
            foreach (string p in known)
                if (File.Exists(p)) return p;
            return null;
        }
    }
}