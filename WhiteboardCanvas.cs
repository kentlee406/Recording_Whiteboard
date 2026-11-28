using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Recording_Whiteboard
{
    public class WhiteboardCanvas : Form
    {
        [DllImport("user32.dll", SetLastError = true)]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", SetLastError = true)]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, LowLevelMouseProc fn, IntPtr hMod, uint tid);
        [DllImport("user32.dll")] static extern bool   UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int code, IntPtr wParam, IntPtr lParam);

        delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        struct MSLLHOOKSTRUCT { public HOOKPT pt; public uint mouseData, flags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)]
        struct HOOKPT { public int x, y; }

        const int GWL_EXSTYLE       = -20;
        const int WS_EX_TRANSPARENT = 0x00000020;
        const int WS_EX_NOACTIVATE  = 0x08000000;
        static readonly IntPtr HWND_TOPMOST = new(-1);
        const uint SWP_NOMOVE       = 0x0002;
        const uint SWP_NOSIZE       = 0x0001;
        const uint SWP_NOZORDER     = 0x0004;
        const uint SWP_NOACTIVATE_F = 0x0010;
        const uint SWP_FRAMECHANGED = 0x0020;
        const int WH_MOUSE_LL       = 14;
        const int WM_LBUTTONDOWN    = 0x0201;
        const int WM_LBUTTONUP      = 0x0202;
        const int WM_MOUSEMOVE      = 0x0200;
        const int WM_RBUTTONDOWN    = 0x0204;

        private readonly List<DrawingObject> _objects = new();
        private DrawingObject? _previewObject;
        private bool _isDrawing;
        private Point _startPoint;
        private Bitmap? _canvasBitmap;
        private Graphics? _canvasGraphics;

        private IntPtr _hookHandle = IntPtr.Zero;
        private LowLevelMouseProc? _hookProc;
        private bool _editingText = false;
        private InlineTextEditor? _inlineEditor = null;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DrawingTool CurrentTool { get; private set; } = DrawingTool.None;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color DrawColor { get; set; } = Color.Red;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float DrawWidth { get; set; } = 3f;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float FontSize { get; set; } = 24f;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Form? OverlayToolbar { get; set; }

        private static readonly Color BackKeyColor = Color.FromArgb(1, 0, 1);

        public WhiteboardCanvas()
        {
            FormBorderStyle = FormBorderStyle.None;
            BackColor       = BackKeyColor;
            TransparencyKey = BackKeyColor;
            TopMost         = true;
            ShowInTaskbar   = false;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true);
            DoubleBuffered = true;
            Bounds = SystemInformation.VirtualScreen;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            InitCanvas();
            // Always click-through — drawing via global hook
            if (IsHandleCreated)
            {
                int ex = GetWindowLong(Handle, GWL_EXSTYLE);
                SetWindowLong(Handle, GWL_EXSTYLE, ex | WS_EX_TRANSPARENT);
            }
        }

        private void InitCanvas()
        {
            _canvasBitmap?.Dispose();
            _canvasGraphics?.Dispose();
            _canvasBitmap   = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            _canvasGraphics = Graphics.FromImage(_canvasBitmap);
            _canvasGraphics.Clear(BackKeyColor);
        }

        // ── Tool selection ────────────────────────────────────────────────────────
        public void SetTool(DrawingTool tool)
        {
            CurrentTool = tool;
            if (tool != DrawingTool.None) InstallHook();
            else                          UninstallHook();
            Cursor = tool == DrawingTool.None ? Cursors.Default : Cursors.Cross;
        }

        public void ClearAll()
        {
            CommitTextEdit();
            _objects.Clear();
            _canvasGraphics?.Clear(BackKeyColor);
            _previewObject = null;
            _isDrawing     = false;
            Invalidate();
        }

        public void UndoLast()
        {
            CommitTextEdit();
            if (_objects.Count == 0) return;
            _objects.RemoveAt(_objects.Count - 1);
            RedrawCanvas();
            Invalidate();
        }

        private void RedrawCanvas()
        {
            if (_canvasGraphics == null || _canvasBitmap == null) return;
            _canvasGraphics.Clear(BackKeyColor);
            foreach (var obj in _objects)
                obj.Draw(_canvasGraphics);
        }

        // ── Global WH_MOUSE_LL hook ───────────────────────────────────────────────
        private void InstallHook()
        {
            if (_hookHandle != IntPtr.Zero) return;
            _hookProc   = HookCallback;
            _hookHandle = SetWindowsHookEx(WH_MOUSE_LL, _hookProc, IntPtr.Zero, 0);
        }

        private void UninstallHook()
        {
            if (_hookHandle == IntPtr.Zero) return;
            CommitTextEdit();
            UnhookWindowsHookEx(_hookHandle);
            _hookHandle    = IntPtr.Zero;
            _hookProc      = null;
            _isDrawing     = false;
            _previewObject = null;
            Invalidate();
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && CurrentTool != DrawingTool.None)
            {
                var info     = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                var screenPt = new Point(info.pt.x, info.pt.y);

                // ── Text editing mode: let clicks reach the inline editor ──────────
                if (_editingText)
                {
                    bool overEditor  = _inlineEditor?.Visible == true
                                       && _inlineEditor.Bounds.Contains(screenPt);
                    bool overToolbar = OverlayToolbar?.Visible == true
                                       && OverlayToolbar.Bounds.Contains(screenPt);
                    if (!overEditor && !overToolbar && wParam == (IntPtr)WM_LBUTTONDOWN)
                    {
                        // Click outside editor and toolbar: commit and block click
                        BeginInvoke(CommitTextEdit);
                        return new IntPtr(1);
                    }
                    return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
                }

                // ── Normal drawing mode ───────────────────────────────────────────
                bool overTb = OverlayToolbar?.Visible == true
                              && OverlayToolbar.Bounds.Contains(screenPt);
                if (!overTb)
                {
                    var clientPt = PointToClient(screenPt);
                    if      (wParam == (IntPtr)WM_LBUTTONDOWN) HandleMouseDown(clientPt);
                    else if (wParam == (IntPtr)WM_MOUSEMOVE)   HandleMouseMove(clientPt);
                    else if (wParam == (IntPtr)WM_LBUTTONUP)   HandleMouseUp(clientPt);
                    else if (wParam == (IntPtr)WM_RBUTTONDOWN) { BeginInvoke(() => DeleteObjectAt(clientPt)); return new IntPtr(1); }

                    if (wParam == (IntPtr)WM_LBUTTONDOWN || wParam == (IntPtr)WM_LBUTTONUP)
                        return new IntPtr(1);
                }
            }
            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        private void HandleMouseDown(Point clientPt)
        {
            _startPoint = clientPt;
            switch (CurrentTool)
            {
                case DrawingTool.Pen:
                    var stroke = new PenStroke { Color = DrawColor, Width = DrawWidth };
                    stroke.Points.Add(clientPt);
                    _previewObject = stroke;
                    _isDrawing = true;
                    break;
                case DrawingTool.Eraser:
                    var eraser = new EraserStroke { Color = DrawColor, Width = DrawWidth, BackColor = BackKeyColor };
                    eraser.Points.Add(clientPt);
                    _previewObject = eraser;
                    _isDrawing = true;
                    break;
                case DrawingTool.Line:
                    _previewObject = new LineShape { Color = DrawColor, Width = DrawWidth, Start = clientPt, End = clientPt };
                    _isDrawing = true;
                    break;
                case DrawingTool.Rectangle:
                    _previewObject = new RectangleShape { Color = DrawColor, Width = DrawWidth, Start = clientPt, End = clientPt };
                    _isDrawing = true;
                    break;
                case DrawingTool.Ellipse:
                    _previewObject = new EllipseShape { Color = DrawColor, Width = DrawWidth, Start = clientPt, End = clientPt };
                    _isDrawing = true;
                    break;
                case DrawingTool.Text:
                    _isDrawing = false;
                    // Check if clicking on an existing TextLabel -> re-edit it
                    var existingLabel = FindTextLabelAt(clientPt);
                    if (existingLabel != null) ReEditTextLabel(existingLabel);
                    else StartTextEdit(clientPt);
                    break;
            }
            Invalidate();
        }

        private void HandleMouseMove(Point clientPt)
        {
            if (!_isDrawing || _previewObject == null) return;
            switch (_previewObject)
            {
                case PenStroke ps:      ps.Points.Add(clientPt); break;
                case EraserStroke es:   es.Points.Add(clientPt); break;
                case LineShape ls:      ls.End = clientPt; break;
                case RectangleShape rs: rs.End = clientPt; break;
                case EllipseShape el:   el.End = clientPt; break;
            }
            Invalidate();
        }

        private void HandleMouseUp(Point clientPt)
        {
            if (!_isDrawing || _previewObject == null) return;
            _isDrawing = false;
            _previewObject.Draw(_canvasGraphics!);
            _objects.Add(_previewObject);
            _previewObject = null;
            Invalidate();
        }

        // ── Object hit-test helpers ───────────────────────────────────────────────
        private DrawingObject? HitTopObject(Point clientPt)
        {
            // Search from last (top) to first (bottom)
            for (int i = _objects.Count - 1; i >= 0; i--)
                if (_objects[i].HitTest(clientPt)) return _objects[i];
            return null;
        }

        private TextLabel? FindTextLabelAt(Point clientPt)
        {
            for (int i = _objects.Count - 1; i >= 0; i--)
                if (_objects[i] is TextLabel tl && tl.HitTest(clientPt)) return tl;
            return null;
        }

        private void DeleteObjectAt(Point clientPt)
        {
            var obj = HitTopObject(clientPt);
            if (obj == null) return;
            _objects.Remove(obj);
            RedrawCanvas();
            Invalidate();
        }

        private void ReEditTextLabel(TextLabel label)
        {
            // Remove the label first, then open editor pre-filled with its text
            _objects.Remove(label);
            RedrawCanvas();
            Invalidate();

            CommitTextEdit();
            var screenPt  = PointToScreen(label.Location);
            _inlineEditor = new InlineTextEditor(screenPt, label.Location, label.Color, label.FontSize);
            _inlineEditor.SetInitialText(label.Text);
            _inlineEditor.Committed  += (s, text) => BeginInvoke(() => FinishTextEdit(label.Location, text));
            _inlineEditor.Cancelled  += (s, _)    => BeginInvoke(() =>
            {
                // Restore the original label if cancelled
                label.Draw(_canvasGraphics!);
                _objects.Add(label);
                CancelTextEdit();
                Invalidate();
            });
            _inlineEditor.FormClosed += (s, _) => BeginInvoke(() => { if (_editingText) CancelTextEdit(); });
            _editingText  = true;
            _inlineEditor.Show();
        }

        // ── Inline text editor (Paint-style) ─────────────────────────────────────
        private void StartTextEdit(Point clientPt)
        {
            CommitTextEdit(); // commit any active editor first
            var screenPt = PointToScreen(clientPt);
            _inlineEditor = new InlineTextEditor(screenPt, clientPt, DrawColor, FontSize);
            _inlineEditor.Committed += (s, text)  => BeginInvoke(() => FinishTextEdit(clientPt, text));
            _inlineEditor.Cancelled += (s, _)     => BeginInvoke(() => CancelTextEdit());
            _inlineEditor.FormClosed += (s, _)    => BeginInvoke(() => { if (_editingText) CancelTextEdit(); });
            _editingText = true;
            _inlineEditor.Show();
        }

        private void FinishTextEdit(Point clientPt, string text)
        {
            _editingText  = false;
            _inlineEditor = null;
            if (string.IsNullOrWhiteSpace(text)) return;
            var label = new TextLabel
            {
                Text     = text,
                Location = clientPt,
                Color    = DrawColor,
                FontSize = FontSize,
                Width    = DrawWidth
            };
            label.Draw(_canvasGraphics!);
            _objects.Add(label);
            Invalidate();
        }

        private void CommitTextEdit()
        {
            if (!_editingText || _inlineEditor == null) return;
            var pt   = _inlineEditor.CanvasClientPt;
            var text = _inlineEditor.GetText();
            _editingText = false;
            var ed = _inlineEditor;
            _inlineEditor = null;
            ed.ForceClose();
            if (!string.IsNullOrWhiteSpace(text))
            {
                var label = new TextLabel
                {
                    Text     = text,
                    Location = pt,
                    Color    = DrawColor,
                    FontSize = FontSize,
                    Width    = DrawWidth
                };
                label.Draw(_canvasGraphics!);
                _objects.Add(label);
                Invalidate();
            }
        }

        private void CancelTextEdit()
        {
            _editingText  = false;
            _inlineEditor = null;
        }

        // ── Rendering ────────────────────────────────────────────────────────────
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackKeyColor);
            if (_canvasBitmap != null)
                e.Graphics.DrawImage(_canvasBitmap, 0, 0);
            _previewObject?.Draw(e.Graphics);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                if (_editingText) CommitTextEdit();
                else SetTool(DrawingTool.None);
                return true;
            }
            if (keyData == (Keys.Control | Keys.Z))
            {
                UndoLast();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UninstallHook();
                _canvasGraphics?.Dispose();
                _canvasBitmap?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
