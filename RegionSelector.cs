using System;
using System.Drawing;
using System.Windows.Forms;

namespace Recording_Whiteboard
{
    /// <summary>
    /// Full-screen overlay for dragging a capture region. Shows the live screenshot
    /// with a dark overlay; the user's selection appears as a bright cutout.
    /// </summary>
    public class RegionSelector : Form
    {
        private readonly Bitmap _screenshot;
        private Point     _start;
        private Rectangle _current;
        private bool      _dragging;

        public Rectangle? SelectedRegion { get; private set; }

        public RegionSelector()
        {
            var bounds = Screen.PrimaryScreen?.Bounds ?? Screen.AllScreens[0].Bounds;

            // Capture current screen before showing overlay
            _screenshot = new Bitmap(bounds.Width, bounds.Height);
            using (var g = Graphics.FromImage(_screenshot))
                g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);

            FormBorderStyle = FormBorderStyle.None;
            Bounds          = bounds;
            TopMost         = true;
            ShowInTaskbar   = false;
            Cursor          = Cursors.Cross;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.DoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;

            // Draw screenshot as background
            g.DrawImage(_screenshot, 0, 0);

            // Dark overlay over entire screen
            using var overlay = new SolidBrush(Color.FromArgb(100, 0, 0, 0));
            g.FillRectangle(overlay, ClientRectangle);

            if (_dragging && _current.Width > 2 && _current.Height > 2)
            {
                // "Cut out" the selected region: draw original screenshot through it
                g.DrawImage(_screenshot, _current, _current, GraphicsUnit.Pixel);

                // Blue border around selection
                using var border = new Pen(Color.FromArgb(255, 50, 150, 255), 2);
                g.DrawRectangle(border, _current);

                // Dimension label
                string info = $"{_current.Width} × {_current.Height}";
                using var font   = new Font("Microsoft JhengHei", 11, FontStyle.Bold);
                using var shadow = new SolidBrush(Color.FromArgb(160, 0, 0, 0));
                using var text   = new SolidBrush(Color.White);
                float tx = _current.X + 4, ty = _current.Y + 4;
                g.DrawString(info, font, shadow, tx + 1, ty + 1);
                g.DrawString(info, font, text,   tx,     ty);
            }

            // Instruction bar
            const string hint = "拖曳選取錄影範圍    •    放開滑鼠確認    •    Escape 取消";
            using var hFont   = new Font("Microsoft JhengHei", 13, FontStyle.Bold);
            using var hShadow = new SolidBrush(Color.FromArgb(180, 0, 0, 0));
            using var hText   = new SolidBrush(Color.White);
            var hSz = g.MeasureString(hint, hFont);
            float hx = (Width - hSz.Width) / 2f, hy = 18;
            g.DrawString(hint, hFont, hShadow, hx + 1, hy + 1);
            g.DrawString(hint, hFont, hText,   hx,     hy);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _start   = e.Location;
            _current = Rectangle.Empty;
            _dragging = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!_dragging) return;
            _current = MakeRect(_start, e.Location);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!_dragging) return;
            _dragging = false;
            _current  = MakeRect(_start, e.Location);

            if (_current.Width > 10 && _current.Height > 10)
            {
                SelectedRegion = _current;
                DialogResult   = DialogResult.OK;
            }
            else
            {
                DialogResult = DialogResult.Cancel;
            }
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _screenshot.Dispose();
            base.Dispose(disposing);
        }

        private static Rectangle MakeRect(Point a, Point b) =>
            new Rectangle(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y),
                          Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
    }
}
