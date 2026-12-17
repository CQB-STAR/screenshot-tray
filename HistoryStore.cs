using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;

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

    string[] Entries() => Entries(directory);

    static string[] Entries(string folder)
    {
        return Directory.GetFiles(folder, "*.png")
            .Where(path => long.TryParse(Path.GetFileNameWithoutExtension(path), out long ticks) &&
                ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks)
            .OrderByDescending(path => path, StringComparer.Ordinal).ToArray();
    }

    static long Timestamp(string path) => long.Parse(Path.GetFileNameWithoutExtension(path));

    static bool SameCapture(string older, string newer, long newTime)
    {
        long gap = newTime - Timestamp(older);
        if (gap < 0 || gap > TimeSpan.TicksPerSecond ||
            new FileInfo(older).Length != new FileInfo(newer).Length) return false;
        using var first = File.OpenRead(older);
        using var second = File.OpenRead(newer);
        return SHA256.HashData(first).SequenceEqual(SHA256.HashData(second));
    }

    internal string[] List()
    {
        var visible = new List<string>();
        foreach (var path in Entries())
        {
            if (visible.Count == 0 || !SameCapture(path, visible[^1], Timestamp(visible[^1])))
                visible.Add(path);
        }
        return visible.Take(Limit).ToArray();
    }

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
            var last = Entries().FirstOrDefault();
            if (last != null && SameCapture(last, pending, Timestamp(path))) return;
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
        return new DateTime(Timestamp(path), DateTimeKind.Utc).ToLocalTime();
    }
}
