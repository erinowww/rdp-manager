namespace RdpManager.Services;

// Turns files and folders copied on the Mac into the list the RDP bridge offers to the server.
public static class ClipboardFiles
{
    public const long MaxItems = 5000;

    // One line per item: "D\t<rel>" for a folder, "F\t<size>\t<rel>\t<path>" for a file.
    // Folders are listed before their contents, as Windows expects.
    public static string Spec(IReadOnlyList<string> paths)
    {
        var lines = new List<string>();
        foreach (var path in paths)
        {
            var full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
            var name = Path.GetFileName(full);
            if (name.Length == 0) continue;
            Add(full, name, lines);
            if (lines.Count >= MaxItems) break;
        }
        return string.Join("\n", lines);
    }

    private static void Add(string full, string rel, List<string> lines)
    {
        if (rel.Contains('\t') || rel.Contains('\n')) return;
        if (Directory.Exists(full))
        {
            lines.Add($"D\t{rel}");
            IEnumerable<string> children;
            try { children = Directory.EnumerateFileSystemEntries(full).OrderBy(x => x, StringComparer.Ordinal).ToList(); }
            catch (Exception) { return; }
            foreach (var child in children)
            {
                if (lines.Count >= MaxItems) return;
                var info = new FileInfo(child);
                if (info.LinkTarget is not null) continue; // no links: they could point anywhere
                Add(child, rel + "/" + Path.GetFileName(child), lines);
            }
        }
        else if (File.Exists(full) && !full.Contains('\t'))
        {
            lines.Add($"F\t{new FileInfo(full).Length}\t{rel}\t{full}");
        }
    }

    // Removes copies older than a day.
    public static void CleanOld()
    {
        try
        {
            var dir = new DirectoryInfo(AppPaths.ClipboardDir);
            if (!dir.Exists) return;
            foreach (var batch in dir.EnumerateDirectories())
                if (batch.CreationTimeUtc < DateTime.UtcNow.AddDays(-1)) batch.Delete(true);
        }
        catch (Exception ex) { Logger.Warn($"Eski pano dosyaları silinemedi: {ex.Message}"); }
    }
}
