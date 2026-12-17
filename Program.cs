using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var instance = new Mutex(true, @"Local\ScreenshotTray", out bool primary))
        {
            if (!primary)
            {
                MessageBox.Show("截图暂存盒已经在运行，请从任务栏通知区域打开。", "截图暂存盒");
                return;
            }

            try
            {
                string directory = Path.Combine(Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData), "ScreenshotTray", "History");
                using (var app = new TrayApp(new HistoryStore(directory)))
                    Application.Run(app);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                error is Win32Exception || error is ExternalException)
            {
                MessageBox.Show("启动失败。\n" + error.Message, "截图暂存盒",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

internal sealed class TrayApp : ApplicationContext
{
    readonly HistoryStore history;
    readonly NotifyIcon tray;
    readonly Gallery gallery;
    readonly FloatingButton floating;
    readonly ClipboardListener listener;
    readonly ContextMenuStrip menu;

    internal TrayApp(HistoryStore history)
    {
        this.history = history;
        gallery = new Gallery(CopyImage, Capture, Pin);
        menu = new ContextMenuStrip();
        menu.Items.Add("打开暂存盒", null, (sender, args) => Open());
        var showButton = new ToolStripMenuItem("显示悬浮按钮") { CheckOnClick = true, Checked = true };
        floating = new FloatingButton(Open, () => showButton.Checked = false);
        showButton.CheckedChanged += (sender, args) => floating.Visible = showButton.Checked;
        menu.Items.Add(showButton);
        floating.ContextMenuStrip = menu;
        menu.Items.Add("截取屏幕", null, (sender, args) => Capture());
        var pause = new ToolStripMenuItem("暂停收图") { CheckOnClick = true };
        pause.CheckedChanged += (sender, args) =>
        {
            listener.Paused = pause.Checked;
            gallery.SetPaused(pause.Checked);
            tray.Text = pause.Checked ? "截图暂存盒（已暂停）" : "截图暂存盒";
        };
        menu.Items.Add(pause);
        menu.Items.Add("清空历史…", null, (sender, args) => Clear());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (sender, args) => ExitThread());

        tray = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath),
            Text = "截图暂存盒",
            ContextMenuStrip = menu
        };
        try
        {
            listener = new ClipboardListener(Save, Report);
            tray.MouseClick += (sender, args) =>
            {
                if (args.Button == MouseButtons.Left) Open();
            };
            tray.Visible = true;
            floating.Show();
            Open();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    void Capture()
    {
        gallery.Hide();
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-screenclip:")
                { UseShellExecute = true });
        }
        catch (Exception error) when (error is Win32Exception || error is InvalidOperationException)
        {
            Open();
            gallery.SetStatus("请按 Win + Shift + S 启动系统截图。");
        }
    }

    void Open()
    {
        Refresh();
        gallery.Reveal();
    }

    void Refresh()
    {
        try { gallery.ShowImages(history.List()); }
        catch (Exception error) when (IsStorageError(error)) { Report("读取历史失败，请检查目录权限。"); }
    }

    void Save(Image image)
    {
        try
        {
            history.Save(image);
            if (gallery.Visible) Refresh();
        }
        catch (Exception error) when (IsStorageError(error))
        {
            Report("保存失败，请检查磁盘空间与目录权限。");
        }
    }

    void Pin(string path)
    {
        try
        {
            using var source = new Bitmap(path);
            var note = new StickyNote(source);
            note.Show();
            gallery.Hide();
        }
        catch (Exception error) when (IsStorageError(error))
        {
            gallery.SetStatus("无法打开贴图，请重新选择图片。");
        }
    }

    void CopyImage(string path)
    {
        try
        {
            using (var image = new Bitmap(path))
                ClipboardListener.CopyImage(image);
            gallery.Hide();
        }
        catch (Exception error) when (IsStorageError(error))
        {
            gallery.SetStatus("复制失败。剪贴板可能正被占用，请再点一次。");
        }
    }

    void Clear()
    {
        if (MessageBox.Show("删除暂存盒内的全部历史图片？", "清空历史",
            MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            return;
        try
        {
            history.Clear();
            Refresh();
        }
        catch (Exception error) when (IsStorageError(error))
        {
            Refresh();
            Report("部分图片无法删除，请检查目录权限。");
        }
    }

    void Report(string message)
    {
        if (gallery.Visible) gallery.SetStatus(message);
        else tray.ShowBalloonTip(3000, "截图暂存盒", message, ToolTipIcon.Warning);
    }

    static bool IsStorageError(Exception error)
    {
        return error is IOException || error is UnauthorizedAccessException ||
            error is ExternalException || error is ArgumentException || error is OutOfMemoryException;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (listener != null) listener.Dispose();
            floating?.Dispose();
            foreach (var note in Application.OpenForms.OfType<StickyNote>().ToArray()) note.Dispose();
            if (tray != null)
            {
                tray.Visible = false;
                if (tray.Icon != null) tray.Icon.Dispose();
                tray.Dispose();
            }
            if (menu != null) menu.Dispose();
            if (gallery != null) gallery.Dispose();
        }
        base.Dispose(disposing);
    }
}
