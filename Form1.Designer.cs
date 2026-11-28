namespace Recording_Whiteboard
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Button btnStart = null!;
        private System.Windows.Forms.Button btnStop = null!;
        private System.Windows.Forms.Button btnWhiteboard = null!;
        private System.Windows.Forms.Label lblTimer = null!;
        private System.Windows.Forms.Label lblStatus = null!;
        private System.Windows.Forms.Label lblTitle = null!;
        private System.Windows.Forms.Label lblPathLabel = null!;
        private System.Windows.Forms.TextBox txtPath = null!;
        private System.Windows.Forms.Button btnBrowse = null!;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            SuspendLayout();

            // Form — 860px 寬，確保所有文字完整顯示
            Text = "銀幕錄影白板工具";
            ClientSize = new System.Drawing.Size(860, 112);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            TopMost = true;
            BackColor = System.Drawing.Color.FromArgb(30, 30, 30);
            ForeColor = System.Drawing.Color.White;
            Font = new System.Drawing.Font("Microsoft JhengHei", 9f);

            // ── 第一列：標題 ──────────────────────────────────────
            lblTitle = new System.Windows.Forms.Label
            {
                Text = "🎬 銀幕錄影白板工具",
                Location = new System.Drawing.Point(8, 8),
                Size = new System.Drawing.Size(220, 20),
                ForeColor = System.Drawing.Color.LightGray,
                Font = new System.Drawing.Font("Microsoft JhengHei", 9f)
            };

            // ── 第二列：控制按鈕 ──────────────────────────────────
            // btnStart  x=8  w=165
            btnStart = new System.Windows.Forms.Button
            {
                Text = "🔴 開始錄影",
                Location = new System.Drawing.Point(8, 34),
                Size = new System.Drawing.Size(165, 30),
                FlatStyle = System.Windows.Forms.FlatStyle.Flat,
                BackColor = System.Drawing.Color.FromArgb(60, 150, 60),
                ForeColor = System.Drawing.Color.White,
                Font = new System.Drawing.Font("Microsoft JhengHei", 9.5f, System.Drawing.FontStyle.Bold),
                Cursor = System.Windows.Forms.Cursors.Hand
            };
            btnStart.FlatAppearance.BorderSize = 0;
            btnStart.Click += btnStart_Click;

            // btnStop  x=180  w=165
            btnStop = new System.Windows.Forms.Button
            {
                Text = "⬛ 停止錄影",
                Location = new System.Drawing.Point(180, 34),
                Size = new System.Drawing.Size(165, 30),
                FlatStyle = System.Windows.Forms.FlatStyle.Flat,
                BackColor = System.Drawing.Color.FromArgb(150, 60, 60),
                ForeColor = System.Drawing.Color.White,
                Font = new System.Drawing.Font("Microsoft JhengHei", 9.5f, System.Drawing.FontStyle.Bold),
                Enabled = false,
                Cursor = System.Windows.Forms.Cursors.Hand
            };
            btnStop.FlatAppearance.BorderSize = 0;
            btnStop.Click += btnStop_Click;

            // btnWhiteboard  x=352  w=160
            btnWhiteboard = new System.Windows.Forms.Button
            {
                Text = "🖊 白板工具",
                Location = new System.Drawing.Point(352, 34),
                Size = new System.Drawing.Size(160, 30),
                FlatStyle = System.Windows.Forms.FlatStyle.Flat,
                BackColor = System.Drawing.Color.FromArgb(60, 100, 160),
                ForeColor = System.Drawing.Color.White,
                Font = new System.Drawing.Font("Microsoft JhengHei", 9.5f, System.Drawing.FontStyle.Bold),
                Cursor = System.Windows.Forms.Cursors.Hand
            };
            btnWhiteboard.FlatAppearance.BorderSize = 0;
            btnWhiteboard.Click += btnWhiteboard_Click;

            // lblTimer  x=520  w=180  Consolas 15pt Bold
            lblTimer = new System.Windows.Forms.Label
            {
                Text = "00:00:00",
                Location = new System.Drawing.Point(520, 34),
                Size = new System.Drawing.Size(180, 30),
                ForeColor = System.Drawing.Color.LimeGreen,
                Font = new System.Drawing.Font("Consolas", 15f, System.Drawing.FontStyle.Bold),
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            };

            // lblStatus  x=706  w=146
            lblStatus = new System.Windows.Forms.Label
            {
                Text = "⬛ 停止",
                Location = new System.Drawing.Point(706, 34),
                Size = new System.Drawing.Size(146, 30),
                ForeColor = System.Drawing.Color.Gray,
                Font = new System.Drawing.Font("Microsoft JhengHei", 10f, System.Drawing.FontStyle.Bold),
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            };

            // ── 第三列：存放路徑 ──────────────────────────────────
            lblPathLabel = new System.Windows.Forms.Label
            {
                Text = "存放路徑：",
                Location = new System.Drawing.Point(8, 76),
                Size = new System.Drawing.Size(100, 28),
                ForeColor = System.Drawing.Color.LightGray,
                Font = new System.Drawing.Font("Microsoft JhengHei", 9f),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            };

            txtPath = new System.Windows.Forms.TextBox
            {
                Location = new System.Drawing.Point(112, 76),
                Size = new System.Drawing.Size(634, 28),
                BackColor = System.Drawing.Color.FromArgb(50, 50, 55),
                ForeColor = System.Drawing.Color.White,
                Font = new System.Drawing.Font("Microsoft JhengHei", 9f),
                ReadOnly = true,
                BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            };

            btnBrowse = new System.Windows.Forms.Button
            {
                Text = "📁 瀏覽",
                Location = new System.Drawing.Point(754, 76),
                Size = new System.Drawing.Size(98, 28),
                FlatStyle = System.Windows.Forms.FlatStyle.Flat,
                BackColor = System.Drawing.Color.FromArgb(80, 80, 90),
                ForeColor = System.Drawing.Color.White,
                Font = new System.Drawing.Font("Microsoft JhengHei", 9f),
                Cursor = System.Windows.Forms.Cursors.Hand
            };
            btnBrowse.FlatAppearance.BorderSize = 0;
            btnBrowse.Click += btnBrowse_Click;

            Controls.AddRange(new System.Windows.Forms.Control[]
            {
                lblTitle, btnStart, btnStop, btnWhiteboard, lblTimer, lblStatus,
                lblPathLabel, txtPath, btnBrowse
            });
            ResumeLayout(false);
        }
    }
}
