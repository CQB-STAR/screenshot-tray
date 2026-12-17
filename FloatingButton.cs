using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class FloatingButton : Form
{
    readonly Action open;
    readonly Action hide;
    Point offset;
    bool dragging;

    internal FloatingButton(Action open, Action hide)
    {
        this.open = open;
        this.hide = hide;
        Text = "打开截图暂存盒";
        AccessibleName = Text;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(46, 46);
        BackColor = Color.FromArgb(26, 84, 166);
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.Right - Width - 18, area.Top + area.Height / 2);
        using var circle = new GraphicsPath();
        circle.AddEllipse(ClientRectangle);
        Region = new Region(circle);
    }

    protected override bool ShowWithoutActivation => true;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(Width / 46f, Height / 46f);
        using var pen = new Pen(Color.White, 2) { LineJoin = LineJoin.Round };
        g.DrawRectangle(pen, 14, 12, 21, 17);
        g.DrawLines(pen, new[] { new Point(10, 17), new Point(10, 33), new Point(30, 33) });
        g.DrawLines(pen, new[] { new Point(15, 26), new Point(21, 20), new Point(25, 24),
            new Point(29, 20), new Point(34, 25) });
        g.FillEllipse(Brushes.White, 26, 15, 3, 3);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        offset = e.Location;
        dragging = false;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!Capture || e.Button != MouseButtons.Left) return;
        if (!dragging && Math.Abs(e.X - offset.X) + Math.Abs(e.Y - offset.Y) < 5) return;
        dragging = true;
        var cursor = Cursor.Position;
        var area = Screen.FromPoint(cursor).WorkingArea;
        Location = new Point(Math.Clamp(cursor.X - offset.X, area.Left, area.Right - Width),
            Math.Clamp(cursor.Y - offset.Y, area.Top, area.Bottom - Height));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        Capture = false;
        if (!dragging) open();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            hide();
        }
        base.OnFormClosing(e);
    }
}
