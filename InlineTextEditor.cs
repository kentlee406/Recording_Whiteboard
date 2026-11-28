using System;
using System.Drawing;
using System.Windows.Forms;

namespace Recording_Whiteboard
{
    /// <summary>
    /// Paint-style inline text editor: a small floating TextBox that appears at the
    /// click position on the canvas. No popup dialog — text is entered directly on screen.
    /// </summary>
    public class InlineTextEditor : Form
    {
        private readonly TextBox _tb;
        private readonly Point _canvasClientPt;   // canvas client coordinates of the anchor

        public event EventHandler<string>? Committed;   // fires with the entered text
        public event EventHandler? Cancelled;

        public Point CanvasClientPt => _canvasClientPt;
        public string GetText() => _tb.Text.Trim();

        /// <summary>Pre-fill the editor with existing text (for re-edit mode).</summary>
        public void SetInitialText(string text)
        {
            _tb.Text = text;
            _tb.SelectionStart  = text.Length;
            _tb.SelectionLength = 0;
        }

        /// <summary>Called by canvas to close without triggering OnDeactivate commit loop.</summary>
        public void ForceClose()
        {
            _done = true;
            if (!IsDisposed) Close();
        }

        public InlineTextEditor(Point screenLocation, Point canvasClientPt,
                                Color textColor, float fontSize)
        {
            _canvasClientPt = canvasClientPt;

            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = false;
            KeyPreview = true;
            StartPosition = FormStartPosition.Manual;
            Opacity = 0.92;

            int fh = Math.Max(40, (int)(fontSize * 2.4f));
            BackColor = Color.FromArgb(25, 25, 25);
            Size = new Size(260, fh + 16);
            Location = screenLocation;

            _tb = new TextBox
            {
                Multiline = true,
                AcceptsReturn = true,    // Enter = newline
                WordWrap = false,
                ScrollBars = ScrollBars.None,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(25, 25, 25),
                ForeColor = textColor,
                Font = new Font("Microsoft JhengHei", Math.Max(10f, fontSize), FontStyle.Bold),
                Location = new Point(5, 6),
                Size = new Size(Width - 10, Height - 12),
                Text = ""
            };

            _tb.TextChanged += OnTextChanged;
            _tb.KeyDown   += OnKeyDown;
            Controls.Add(_tb);

            // Draw a colored border around the editing area
            Paint += (s, e) =>
            {
                using var pen = new Pen(textColor, 1.5f);
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _tb.Focus();
            ActiveControl = _tb;
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            // Clicking away from the editor commits the text (Paint behaviour)
            DoCommit();
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                DoCancel();
            }
        }

        private void OnTextChanged(object? sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_tb.Text)) return;

            using var g = _tb.CreateGraphics();
            var lines = _tb.Text.Split('\n');
            int lineCount = lines.Length;

            // Measure widest line for width
            float maxW = 0;
            foreach (var line in lines)
            {
                float w = g.MeasureString(line + "W", _tb.Font).Width;
                if (w > maxW) maxW = w;
            }

            // Calculate required height: line height × number of lines + padding
            var lineSize = g.MeasureString("Ag", _tb.Font);
            int lineH    = (int)(lineSize.Height * 1.25f);
            int newH     = Math.Max(40, lineCount * lineH + 16);
            int newW     = Math.Max(260, (int)maxW + 20);

            bool changed = false;
            if (newW != Width)  { Width  = newW; _tb.Width  = Width - 10; changed = true; }
            if (newH != Height) { Height = newH; _tb.Height = Height - 12; changed = true; }
            if (changed) Invalidate();
        }

        private bool _done = false;

        private void DoCommit()
        {
            if (_done) return;
            _done = true;
            string text = _tb.Text.Trim();
            Committed?.Invoke(this, text);
            Close();
        }

        private void DoCancel()
        {
            if (_done) return;
            _done = true;
            Cancelled?.Invoke(this, EventArgs.Empty);
            Close();
        }
    }
}
