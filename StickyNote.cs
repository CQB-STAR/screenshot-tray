using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class StickyNote : Form
{
    readonly Bitmap original;
    readonly List<List<PointF>> strokes = new();
    readonly ToolStripButton undo = new("撤销");
    readonly ToolStripButton pen = new("画笔") { CheckOnClick = true };
    readonly Panel canvas = new DrawingSurface();
    List<PointF> active;
    float thickness;

    internal StickyNote(Bitmap source)
    {
        // Own a detached copy so history rotation can remove the file while this window is open.
        original = new Bitmap(source);
        Text = "桌面贴图";
        Font = new Font("Microsoft YaHei UI", 9);
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(350, 170);
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        float scale = Math.Min(1, Math.Min(area.Width * .65f / source.Width, area.Height * .6f / source.Height));
        ClientSize = new Size(Math.Max(350, (int)(source.Width * scale)), (int)(source.Height * scale) + 38);
        thickness = Math.Max(2, 3 / scale);

        var tools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Font = Font,
            BackColor = Color.White, Padding = new Padding(4), RenderMode = ToolStripRenderMode.System };
        var pin = new ToolStripButton("置顶") { CheckOnClick = true, Checked = true };
        pin.CheckedChanged += (sender, args) => TopMost = pin.Checked;
        pen.CheckedChanged += (sender, args) => canvas.Cursor = pen.Checked ? Cursors.Cross : Cursors.Default;
        undo.Enabled = false;
        undo.Click += (sender, args) => Undo();
        tools.Items.Add(pin);
        tools.Items.Add(new ToolStripSeparator());
        tools.Items.Add(pen);
        tools.Items.Add(undo);
        tools.Items.Add(new ToolStripSeparator());
        tools.Items.Add("复制贴图", null, (sender, args) => Copy());
        canvas.Dock = DockStyle.Fill;
        canvas.BackColor = Color.FromArgb(242, 246, 250);
        canvas.Paint += (sender, args) => PaintImage(args.Graphics, ImageArea());
        canvas.MouseDown += BeginStroke;
        canvas.MouseMove += ContinueStroke;
        canvas.MouseUp += (sender, args) => { active = null; canvas.Capture = false; };
        canvas.MouseCaptureChanged += (sender, args) => { if (!canvas.Capture) active = null; };
        Controls.Add(canvas);
        Controls.Add(tools);
    }

    RectangleF ImageArea()
    {
        float scale = Math.Min((float)canvas.ClientSize.Width / original.Width,
            (float)canvas.ClientSize.Height / original.Height);
        float width = scale * original.Width;
        float height = scale * original.Height;
        return new RectangleF((canvas.ClientSize.Width - width) / 2, (canvas.ClientSize.Height - height) / 2,
            width, height);
    }


    PointF ImagePoint(Point point)
    {
        var area = ImageArea();
        return new PointF(Math.Clamp((point.X - area.X) / area.Width, 0, 1) * original.Width,
            Math.Clamp((point.Y - area.Y) / area.Height, 0, 1) * original.Height);
    }
    void BeginStroke(object sender, MouseEventArgs e)
    {
        if (!pen.Checked || e.Button != MouseButtons.Left || !ImageArea().Contains(e.Location)) return;
        active = new List<PointF> { ImagePoint(e.Location) };
        strokes.Add(active);
        undo.Enabled = true;
        canvas.Capture = true;
        canvas.Invalidate();
    }

    void ContinueStroke(object sender, MouseEventArgs e)
    {
        if (active == null || e.Button != MouseButtons.Left) return;
        active.Add(ImagePoint(e.Location));
        canvas.Invalidate();
    }

    void Undo()
    {
        if (strokes.Count == 0) return;
        active = null;
        strokes.RemoveAt(strokes.Count - 1);
        undo.Enabled = strokes.Count > 0;
        canvas.Invalidate();
    }

    void PaintImage(Graphics graphics, RectangleF area)
    {
        if (area.Width <= 0 || area.Height <= 0) return;
        var state = graphics.Save();
        graphics.SetClip(area);
        graphics.TranslateTransform(area.X, area.Y);
        graphics.ScaleTransform(area.Width / original.Width, area.Height / original.Height);
        graphics.DrawImage(original, 0, 0, original.Width, original.Height);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var ink = new Pen(Color.FromArgb(248, 50, 56), thickness)
        {
            StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
        };
        foreach (var stroke in strokes)
        {
            if (stroke.Count == 1)
                graphics.FillEllipse(ink.Brush, stroke[0].X - thickness / 2, stroke[0].Y - thickness / 2,
                    thickness, thickness);
            else graphics.DrawLines(ink, stroke.ToArray());
        }
        graphics.Restore(state);
    }

    void Copy()
    {
        try
        {
            using var result = new Bitmap(original.Width, original.Height);
            using (var graphics = Graphics.FromImage(result))
                PaintImage(graphics, new RectangleF(0, 0, result.Width, result.Height));
            ClipboardListener.CopyImage(result);
        }
        catch (ExternalException)
        {
            MessageBox.Show(this, "剪贴板暂时被占用，请重试。", Text);
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Z)) Undo();
        else if (keyData == (Keys.Control | Keys.C)) Copy();
        else return base.ProcessCmdKey(ref msg, keyData);
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            original?.Dispose();

        }
        base.Dispose(disposing);
    }

    sealed class DrawingSurface : Panel
    {
        internal DrawingSurface()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}
