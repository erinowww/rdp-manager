using System.Text.Json;
using RdpManager.Models;

namespace RdpManager.Services;

// Brings connections (and credential profiles) over from the Windows app. The JSON format is the
// same; passwords are not in those files (they stay in Windows Credential Manager), so imported
// connections ask for the password in Windows App until one is saved again on the Mac.
public static class ImportService
{
    public sealed record Result(int Connections, int Profiles, int Skipped);

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    // connectionsFile: a Windows connections.json. A profiles.json next to it is imported too.
    public static Result Import(string connectionsFile, List<RdpConnection> into, List<CredentialProfile> profilesInto)
    {
        var incoming = JsonSerializer.Deserialize<List<RdpConnection>>(File.ReadAllText(connectionsFile), JsonOptions)
                       ?? new List<RdpConnection>();

        var profileCount = 0;
        var profilesFile = Path.Combine(Path.GetDirectoryName(connectionsFile) ?? "", "profiles.json");
        if (File.Exists(profilesFile))
        {
            var profiles = JsonSerializer.Deserialize<List<CredentialProfile>>(File.ReadAllText(profilesFile), JsonOptions)
                           ?? new List<CredentialProfile>();
            foreach (var p in profiles.Where(p => profilesInto.All(e => e.Id != p.Id)))
            {
                profilesInto.Add(p);
                profileCount++;
            }
        }

        var added = 0;
        var skipped = 0;
        foreach (var c in incoming)
        {
            if (into.Any(e => e.Id == c.Id) || string.IsNullOrWhiteSpace(c.Host))
            {
                skipped++;
                continue;
            }
            // The password did not come along; don't claim one is saved.
            c.SavePassword = false;
            into.Add(c);
            added++;
        }
        return new Result(added, profileCount, skipped);
    }
}
