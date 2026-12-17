using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class Gallery : Form
{
    readonly FlowLayoutPanel grid;
    readonly Label status;
    readonly Label empty;
    readonly Label subtitle;
    readonly Action<string> copy;
    readonly Action<string> pin;
    string[] shown;

    internal Gallery(Action<string> copy, Action capture, Action<string> pin)
    {
        this.copy = copy;
        this.pin = pin;
        Text = "截图暂存盒";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(560, 510);
        MinimumSize = new Size(400, 340);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft YaHei UI", 9);
        ForeColor = Color.FromArgb(26, 43, 62);
        BackColor = Color.FromArgb(242, 246, 250);
        KeyPreview = true;
        KeyDown += (sender, args) => { if (args.KeyCode == Keys.Escape) Hide(); };

        var header = new Panel { Dock = DockStyle.Top, Width = ClientSize.Width, Height = 92, BackColor = Color.White };
        header.Controls.Add(new Label
        {
            Text = "截图暂存盒", AutoSize = true, Location = new Point(20, 14),
            Font = new Font(Font.FontFamily, 18, FontStyle.Bold)
        });
        subtitle = new Label
        {
            Location = new Point(22, 58), AutoSize = true, ForeColor = Color.FromArgb(80, 98, 118)
        };
        header.Controls.Add(subtitle);
        var captureButton = new Button
        {
            Text = "截取屏幕", Size = new Size(102, 34), Location = new Point(436, 21),
            Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(33, 93, 170), ForeColor = Color.White, Cursor = Cursors.Hand
        };
        captureButton.FlatAppearance.BorderSize = 0;
        captureButton.Click += (sender, args) => capture();
        header.Controls.Add(captureButton);
        status = new Label
        {
            Dock = DockStyle.Bottom, Height = 36, Padding = new Padding(20, 0, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.White,
            ForeColor = Color.FromArgb(80, 98, 118)
        };
        grid = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, Padding = new Padding(12)
        };
        empty = new Label
        {
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            Text = "截图后，就会出现在这里\n\n按 Win + Shift + S 试试",
            ForeColor = Color.FromArgb(80, 98, 118), Font = new Font(Font.FontFamily, 11)
        };
        Controls.Add(grid);
        Controls.Add(empty);
        Controls.Add(status);
        Controls.Add(header);
        FormClosing += (sender, args) =>
        {
            if (args.CloseReason == CloseReason.UserClosing)
            {
                args.Cancel = true;
                Hide();
            }
        };
        SetPaused(false);
    }

    internal void SetPaused(bool paused)
    {
        subtitle.Text = paused ? "已暂停收图 · 历史图片仍可复制" : "点击图片复制，选择「贴图」在桌面批注";
    }

    internal void Reveal()
    {
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    internal void SetStatus(string text) { status.Text = text; }

    internal void ShowImages(string[] files)
    {
        if (shown != null && files.SequenceEqual(shown)) return;
        grid.SuspendLayout();
        try
        {
            foreach (Control control in grid.Controls.Cast<Control>().ToArray()) control.Dispose();
            foreach (string file in files)
            {
                try
                {
                    using (var source = Image.FromFile(file))
                    {
                        var button = new ThumbnailButton(source, HistoryStore.CapturedAt(file));
                        button.Click += (sender, args) => copy(file);
                        var card = new Panel { Size = new Size(162, 138), Margin = new Padding(4), BackColor = Color.White };
                        var pinButton = new Button
                        {
                            Text = "贴图", FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                            ForeColor = Color.FromArgb(33, 93, 170), BackColor = Color.AliceBlue,
                            Bounds = new Rectangle(106, 106, 51, 27), AccessibleName = "贴图 " + button.Text
                        };
                        pinButton.FlatAppearance.BorderSize = 0;
                        pinButton.Click += (sender, args) => pin(file);
                        card.Controls.Add(pinButton);
                        card.Controls.Add(new Label { Text = button.Text, Bounds = new Rectangle(5, 106, 100, 27),
                            TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.SlateGray });
                        button.Text = "";
                        card.Controls.Add(button);
                        if (IsHandleCreated && DeviceDpi != 96)
                            card.Scale(new SizeF(DeviceDpi / 96f, DeviceDpi / 96f));
                        grid.Controls.Add(card);
                    }
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                    error is ArgumentException || error is OutOfMemoryException || error is ExternalException)
                {
                    // Keep the gallery usable if a single history image is unreadable.
                }
            }
            shown = files;
            empty.Visible = grid.Controls.Count == 0;
            grid.Visible = grid.Controls.Count > 0;
            status.Text = string.Format("最近 {0} / {1} 张 · 关闭窗口后继续收图",
                grid.Controls.Count, HistoryStore.Limit);
        }
        finally { grid.ResumeLayout(); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && Icon != null) Icon.Dispose();
        base.Dispose(disposing);
    }

    sealed class ThumbnailButton : Button
    {
        internal ThumbnailButton(Image source, DateTime captured)
        {
            Size = new Size(162, 102);
            Margin = new Padding(4, 4, 6, 6);
            Text = captured.ToString("MM-dd HH:mm");
            AccessibleName = "复制 " + Text + " 的图片";
            var preview = new Bitmap(146, 86);
            using (var graphics = Graphics.FromImage(preview))
            {
                graphics.Clear(Color.FromArgb(242, 246, 250));
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                double scale = Math.Min(146.0 / source.Width, 86.0 / source.Height);
                int width = Math.Max(1, (int)(source.Width * scale));
                int height = Math.Max(1, (int)(source.Height * scale));
                graphics.DrawImage(source, (146 - width) / 2, (86 - height) / 2, width, height);
            }
            Image = preview;
            TextImageRelation = TextImageRelation.ImageAboveText;
            BackColor = Color.White;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderColor = Color.FromArgb(210, 221, 232);
            FlatAppearance.MouseOverBackColor = Color.FromArgb(222, 237, 252);
            Cursor = Cursors.Hand;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && Image != null) Image.Dispose();
            base.Dispose(disposing);
        }
    }
}
