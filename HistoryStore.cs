using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

internal sealed class HistoryStore
{
    internal const int Limit = 20;
    readonly string directory;

    internal HistoryStore(string directory)
    {
        this.directory = directory;
        Directory.CreateDirectory(directory);
        File.Delete(Path.Combine(directory, "pending.tmp"));
        Prune();
    }

    string[] Entries()
    {
        return Directory.GetFiles(directory, "*.png")
            .Where(path => long.TryParse(Path.GetFileNameWithoutExtension(path), out long ticks) &&
                ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks)
            .OrderByDescending(path => path, StringComparer.Ordinal).ToArray();
    }

    internal string[] List() { return Entries().Take(Limit).ToArray(); }

    internal void Save(Image image)
    {
        string pending = Path.Combine(directory, "pending.tmp");
        long ticks = DateTime.UtcNow.Ticks;
        string path;
        do
        {
            path = Path.Combine(directory, ticks.ToString("D19") + ".png");
            ticks++;
        } while (File.Exists(path));
        // Publish a complete PNG before discarding any older item.
        try
        {
            image.Save(pending, ImageFormat.Png);
            File.Move(pending, path);
        }
        finally { File.Delete(pending); }
        Prune();
    }

    void Prune()
    {
        foreach (string path in Entries().Skip(Limit)) File.Delete(path);
    }

    internal void Clear()
    {
        foreach (string path in Entries()) File.Delete(path);
    }

    internal static DateTime CapturedAt(string path)
    {
        return new DateTime(long.Parse(Path.GetFileNameWithoutExtension(path)),
            DateTimeKind.Utc).ToLocalTime();
    }
}

