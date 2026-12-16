using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class ClipboardListener : NativeWindow, IDisposable
{
    const int ClipboardUpdate = 0x031D;
    const string OwnFormat = "ScreenshotTray.OwnImage";
    readonly Timer timer = new Timer { Interval = 80 };
    readonly Action<Image> save;
    readonly Action<string> report;
    uint sequence;
    uint? processed;
    int attempts;
    bool paused;

    internal bool Paused
    {
        get { return paused; }
        set { paused = value; if (paused) timer.Stop(); }
    }

    internal ClipboardListener(Action<Image> save, Action<string> report)
    {
        this.save = save;
        this.report = report;
        CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
        if (!AddClipboardFormatListener(Handle))
        {
            int code = Marshal.GetLastWin32Error();
            DestroyHandle();
            timer.Dispose();
            throw new Win32Exception(code);
        }
        timer.Tick += (sender, args) => Read();
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == ClipboardUpdate && !Paused)
        {
            sequence = GetClipboardSequenceNumber();
            attempts = 0;
            Read();
        }
        base.WndProc(ref message);
    }

    void Read()
    {
        timer.Stop();
        if (Paused || sequence == processed || sequence != GetClipboardSequenceNumber()) return;
        Image image;
        try
        {
            var data = Clipboard.GetDataObject();
            if (data == null || data.GetDataPresent(OwnFormat, false) ||
                data.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing", false))
            {
                processed = sequence;
                return;
            }
            image = ReadImage(data);
        }
        catch (ExternalException)
        {
            if (++attempts < 10) timer.Start();
            else report("剪贴板持续被占用，本次图片未收录。");
            return;
        }
        catch (ArgumentException) { return; }
        catch (OutOfMemoryException) { return; }

        processed = sequence;
        using (image)
            if (image != null) save(image);
    }

    static Image ReadImage(IDataObject data)
    {
        // Prefer PNG for transparent images, with a bitmap fallback.
        if (data.GetDataPresent("PNG", false))
        {
            using (var stream = data.GetData("PNG", false) as Stream)
            {
                if (stream != null)
                {
                    try
                    {
                        using (var image = Image.FromStream(stream)) return new Bitmap(image);
                    }
                    catch (ArgumentException) { }
                    catch (OutOfMemoryException) { }
                }
            }
        }
        return data.GetData(DataFormats.Bitmap, true) as Image;
    }

    internal static void CopyImage(Image image)
    {
        using (var png = new MemoryStream())
        {
            image.Save(png, ImageFormat.Png);
            png.Position = 0;
            var data = new DataObject();
            data.SetImage(image);
            data.SetData("PNG", false, png);
            data.SetData(OwnFormat, false, "1");
            Clipboard.SetDataObject(data, true, 5, 60);
        }
    }

    public void Dispose()
    {
        timer.Dispose();
        RemoveClipboardFormatListener(Handle);
        DestroyHandle();
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool AddClipboardFormatListener(IntPtr handle);
    [DllImport("user32.dll")]
    static extern bool RemoveClipboardFormatListener(IntPtr handle);
    [DllImport("user32.dll")]
    static extern uint GetClipboardSequenceNumber();
}

