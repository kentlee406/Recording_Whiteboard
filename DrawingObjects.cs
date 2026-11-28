using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Recording_Whiteboard
{
    public enum DrawingTool { None, Pen, Line, Rectangle, Ellipse, Text, Eraser }

    public abstract class DrawingObject
    {
        public Color Color { get; set; } = Color.Red;
        public float Width { get; set; } = 3f;
        public abstract void Draw(Graphics g);
        public abstract bool HitTest(Point pt);

        // Helper: distance from point to segment
        protected static float PointToSegDist(PointF p, PointF a, PointF b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float lenSq = dx * dx + dy * dy;
            if (lenSq < 0.001f) return (float)Math.Sqrt((p.X - a.X) * (p.X - a.X) + (p.Y - a.Y) * (p.Y - a.Y));
            float t = Math.Max(0, Math.Min(1, ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lenSq));
            float px = a.X + t * dx - p.X, py = a.Y + t * dy - p.Y;
            return (float)Math.Sqrt(px * px + py * py);
        }
    }

    public class PenStroke : DrawingObject
    {
        public List<Point> Points { get; } = new();
        public override void Draw(Graphics g)
        {
            if (Points.Count < 2) return;
            using var pen = new Pen(Color, Width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawLines(pen, Points.ToArray());
        }
        public override bool HitTest(Point pt)
        {
            float thresh = Math.Max(8f, Width * 2);
            for (int i = 0; i + 1 < Points.Count; i++)
                if (PointToSegDist(pt, Points[i], Points[i + 1]) <= thresh) return true;
            return false;
        }
    }

    public class LineShape : DrawingObject
    {
        public Point Start { get; set; }
        public Point End { get; set; }
        public override void Draw(Graphics g)
        {
            using var pen = new Pen(Color, Width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawLine(pen, Start, End);
        }
        public override bool HitTest(Point pt) =>
            PointToSegDist(pt, Start, End) <= Math.Max(8f, Width * 2);
    }

    public class RectangleShape : DrawingObject
    {
        public Point Start { get; set; }
        public Point End { get; set; }
        public override void Draw(Graphics g)
        {
            var rect = MakeRect(Start, End);
            using var pen = new Pen(Color, Width);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawRectangle(pen, rect);
        }
        public static Rectangle MakeRect(Point a, Point b) =>
            new Rectangle(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
        public override bool HitTest(Point pt)
        {
            var r = MakeRect(Start, End);
            float thresh = Math.Max(8f, Width * 2);
            // Hit on any of the four sides
            return PointToSegDist(pt, new Point(r.Left,  r.Top),    new Point(r.Right, r.Top))    <= thresh
                || PointToSegDist(pt, new Point(r.Right, r.Top),    new Point(r.Right, r.Bottom)) <= thresh
                || PointToSegDist(pt, new Point(r.Right, r.Bottom), new Point(r.Left,  r.Bottom)) <= thresh
                || PointToSegDist(pt, new Point(r.Left,  r.Bottom), new Point(r.Left,  r.Top))    <= thresh;
        }
    }

    public class EllipseShape : DrawingObject
    {
        public Point Start { get; set; }
        public Point End { get; set; }
        public override void Draw(Graphics g)
        {
            var rect = RectangleShape.MakeRect(Start, End);
            using var pen = new Pen(Color, Width);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawEllipse(pen, rect);
        }
        public override bool HitTest(Point pt)
        {
            var r = RectangleShape.MakeRect(Start, End);
            if (r.Width < 2 || r.Height < 2) return false;
            float cx = r.Left + r.Width  / 2f;
            float cy = r.Top  + r.Height / 2f;
            float a  = r.Width  / 2f;
            float b  = r.Height / 2f;
            float dx = (pt.X - cx) / a;
            float dy = (pt.Y - cy) / b;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float thresh = Math.Max(8f, Width * 2) / Math.Min(a, b);
            return Math.Abs(dist - 1f) <= thresh;
        }
    }

    public class TextLabel : DrawingObject
    {
        public string Text { get; set; } = "";
        public Point Location { get; set; }
        public float FontSize { get; set; } = 20f;
        public override void Draw(Graphics g)
        {
            if (string.IsNullOrEmpty(Text)) return;
            using var font = new Font("Microsoft JhengHei", FontSize, FontStyle.Bold);
            using var brush = new SolidBrush(Color);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawString(Text, font, brush, Location);
        }
        public Rectangle GetBounds()
        {
            if (string.IsNullOrEmpty(Text)) return Rectangle.Empty;
            using var bmp = new Bitmap(1, 1);
            using var g   = Graphics.FromImage(bmp);
            using var font = new Font("Microsoft JhengHei", FontSize, FontStyle.Bold);
            var sz = g.MeasureString(Text, font);
            return new Rectangle(Location, new Size((int)sz.Width + 4, (int)sz.Height + 4));
        }
        public override bool HitTest(Point pt) => GetBounds().Contains(pt);
    }

    public class EraserStroke : DrawingObject
    {
        public List<Point> Points { get; } = new();
        public Color BackColor { get; set; } = Color.Black;
        public override void Draw(Graphics g)
        {
            if (Points.Count < 2) return;
            using var pen = new Pen(BackColor, Width * 5) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.DrawLines(pen, Points.ToArray());
        }
        public override bool HitTest(Point pt)
        {
            float thresh = Math.Max(8f, Width * 5);
            for (int i = 0; i + 1 < Points.Count; i++)
                if (PointToSegDist(pt, Points[i], Points[i + 1]) <= thresh) return true;
            return false;
        }
    }
}
