using System;
using System.Drawing;
using System.Windows.Forms;

namespace Recording_Whiteboard
{
    public class WhiteboardToolbar : Form
    {
        private WhiteboardCanvas _canvas;
        private Button? _activeToolBtn;
        private Panel _colorPreview = null!;
        private TrackBar _widthSlider = null!;
        private Label _lblWidth = null!;
        private bool _dragging;
        private Point _dragStart;
        private readonly ToolTip _tip = new ToolTip { ShowAlways = true, InitialDelay = 300 };

        public WhiteboardToolbar(WhiteboardCanvas canvas)
        {
            _canvas = canvas;
            InitComponents();
        }

        private void InitComponents()
        {
            Text = "白板工具";
            FormBorderStyle = FormBorderStyle.None;
            Size = new Size(68, 580);
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(45, 45, 48);
            StartPosition = FormStartPosition.Manual;
            Location = new Point(10, (Screen.PrimaryScreen?.Bounds.Height ?? 800) / 2 - 290);

            int y = 8;
            // Drag handle
            var dragPanel = new Panel { Location = new Point(0, 0), Size = new Size(68, 20), BackColor = Color.FromArgb(60, 60, 65), Cursor = Cursors.SizeAll };
            dragPanel.MouseDown += (s, e) => { _dragging = true; _dragStart = e.Location; };
            dragPanel.MouseMove += (s, e) => { if (_dragging) Location = new Point(Location.X + e.X - _dragStart.X, Location.Y + e.Y - _dragStart.Y); };
            dragPanel.MouseUp += (s, e) => _dragging = false;
            var dragLabel = new Label { Text = "⣿", Location = new Point(22, 2), Size = new Size(24, 16), ForeColor = Color.Gray, Font = new Font("Arial", 8) };
            dragPanel.Controls.Add(dragLabel);
            Controls.Add(dragPanel);
            y = 24;

            // Tool buttons
            AddToolButton("游標", DrawingTool.None, ref y, "🖱");
            AddToolButton("畫筆", DrawingTool.Pen, ref y, "✏");
            AddToolButton("直線", DrawingTool.Line, ref y, "／");
            AddToolButton("矩形", DrawingTool.Rectangle, ref y, "▭");
            AddToolButton("橢圓", DrawingTool.Ellipse, ref y, "⬭");
            AddToolButton("文字", DrawingTool.Text, ref y, "T");
            AddToolButton("橡皮", DrawingTool.Eraser, ref y, "⌫");

            // Separator
            var sep = new Panel { Location = new Point(5, y), Size = new Size(58, 2), BackColor = Color.FromArgb(80, 80, 85) };
            Controls.Add(sep);
            y += 8;

            // Clear button
            var btnClear = new Button
            {
                Text = "清除",
                Location = new Point(4, y),
                Size = new Size(60, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(180, 50, 50),
                ForeColor = Color.White,
                Font = new Font("Microsoft JhengHei", 9),
                Cursor = Cursors.Hand
            };
            btnClear.FlatAppearance.BorderSize = 0;
            btnClear.Click += (s, e) => _canvas.ClearAll();
            _tip.SetToolTip(btnClear, "清除所有白板內容");
            Controls.Add(btnClear);
            y += 36;

            // Undo button
            var btnUndo = new Button
            {
                Text = "復原",
                Location = new Point(4, y),
                Size = new Size(60, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(50, 80, 150),
                ForeColor = Color.White,
                Font = new Font("Microsoft JhengHei", 9),
                Cursor = Cursors.Hand
            };
            btnUndo.FlatAppearance.BorderSize = 0;
            btnUndo.Click += (s, e) => _canvas.UndoLast();
            _tip.SetToolTip(btnUndo, "復原上一步 (Ctrl+Z)");
            Controls.Add(btnUndo);
            y += 38;

            // Color picker
            var lblColor = new Label { Text = "顏色", Location = new Point(4, y), Size = new Size(60, 16), ForeColor = Color.LightGray, Font = new Font("Microsoft JhengHei", 8), TextAlign = ContentAlignment.MiddleCenter };
            Controls.Add(lblColor);
            y += 18;

            _colorPreview = new Panel
            {
                Location = new Point(14, y),
                Size = new Size(40, 20),
                BackColor = _canvas.DrawColor,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };
            _colorPreview.Click += PickColor;
            _tip.SetToolTip(_colorPreview, "點擊選擇與調色板顏色");
            Controls.Add(_colorPreview);
            y += 26;

            // Color presets
            Color[] presets = { Color.Red, Color.Yellow, Color.LimeGreen, Color.DeepSkyBlue, Color.White, Color.Orange, Color.Violet };
            int px = 4;
            foreach (var c in presets)
            {
                var swatch = new Panel { Size = new Size(16, 16), BackColor = c, Cursor = Cursors.Hand, BorderStyle = BorderStyle.FixedSingle };
                int cx = px; var sc = c;
                swatch.Click += (s, e) => { _canvas.DrawColor = sc; _colorPreview.BackColor = sc; };
                Controls.Add(swatch);
                swatch.Location = new Point(px, y);
                px += 18; if (px > 50) { px = 4; y += 18; }
            }
            y += 24;

            // Width slider
            var lblWidthLabel = new Label { Text = "粗細", Location = new Point(4, y), Size = new Size(60, 16), ForeColor = Color.LightGray, Font = new Font("Microsoft JhengHei", 8), TextAlign = ContentAlignment.MiddleCenter };
            Controls.Add(lblWidthLabel);
            y += 18;

            _widthSlider = new TrackBar
            {
                Location = new Point(4, y),
                Size = new Size(60, 30),
                Minimum = 1, Maximum = 20, Value = (int)_canvas.DrawWidth,
                TickFrequency = 5, SmallChange = 1
            };
            _widthSlider.ValueChanged += (s, e) =>
            {
                _canvas.DrawWidth = _widthSlider.Value;
                _lblWidth.Text = $"{_widthSlider.Value}px";
            };
            Controls.Add(_widthSlider);
            y += 32;

            _lblWidth = new Label { Text = $"{_canvas.DrawWidth}px", Location = new Point(4, y), Size = new Size(60, 16), ForeColor = Color.LightGray, Font = new Font("Microsoft JhengHei", 8), TextAlign = ContentAlignment.MiddleCenter };
            Controls.Add(_lblWidth);
            y += 20;

            Height = y + 8;

            // Close button
            var btnClose = new Button
            {
                Text = "✕",
                Location = new Point(44, 2),
                Size = new Size(22, 18),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.LightGray,
                Font = new Font("Arial", 8),
                Cursor = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => { _canvas.Hide(); Hide(); };
            Controls.Add(btnClose);

            // Activate cursor tool initially
            if (Controls.Count > 0)
            {
                foreach (Control c in Controls)
                {
                    if (c is Button b && b.Tag is DrawingTool dt && dt == DrawingTool.None)
                    {
                        SetActiveButton(b);
                        break;
                    }
                }
            }
        }

        private void AddToolButton(string label, DrawingTool tool, ref int y, string icon)
        {
            var btn = new Button
            {
                Text = $"{icon}\n{label}",
                Location = new Point(4, y),
                Size = new Size(60, 44),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(62, 62, 66),
                ForeColor = Color.White,
                Font = new Font("Microsoft JhengHei", 8),
                Tag = tool,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) =>
            {
                _canvas.SetTool(tool);
                SetActiveButton(btn);
            };
            _tip.SetToolTip(btn, label + "工具");
            Controls.Add(btn);
            y += 46;
        }

        private void SetActiveButton(Button btn)
        {
            if (_activeToolBtn != null)
                _activeToolBtn.BackColor = Color.FromArgb(62, 62, 66);
            _activeToolBtn = btn;
            btn.BackColor = Color.FromArgb(0, 122, 204);
        }

        private void PickColor(object? sender, EventArgs e)
        {
            using var dlg = new ColorDialog
            {
                Color = _canvas.DrawColor,
                FullOpen = true
            };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                _canvas.DrawColor = dlg.Color;
                _colorPreview.BackColor = dlg.Color;
            }
        }
    }
}
