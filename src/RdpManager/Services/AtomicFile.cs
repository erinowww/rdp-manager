using System.IO;

namespace RdpManager.Services;

// Writes a file so that a crash or power loss during the write never leaves a half-written file behind:
// the content goes to "<file>.tmp" first and then replaces the original in one step.
// The previous version is kept as "<file>.bak" when a backup path is given.
public static class AtomicFile
{
    public static void WriteAllText(string path, string content, bool keepBackup = false)
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, content);
        if (File.Exists(path))
            File.Replace(temp, path, keepBackup ? path + ".bak" : null);
        else
            File.Move(temp, path);
    }
}
