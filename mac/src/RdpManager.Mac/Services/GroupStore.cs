using System.Text.Json;
using RdpManager.Models;

namespace RdpManager.Services;

// The user's groups, in their order. Kept in settings.json as an extra field (the Windows app keeps it
// untouched), so a group stays even while it is empty. Membership is stored on each connection.
public static class GroupStore
{
    private const string Key = "MacGroups";
    private const string HiddenKey = "MacHiddenGroups";

    public static List<string> Load(IEnumerable<RdpConnection> connections)
    {
        var names = new List<string>();
        var data = AppSettings.Current.ExtensionData;
        if (data is not null && data.TryGetValue(Key, out var value) && value.ValueKind == JsonValueKind.Array)
            foreach (var item in value.EnumerateArray())
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } n) AddName(names, n);
        foreach (var c in connections)
            foreach (var g in c.Groups ?? new()) AddName(names, g);
        return names;
    }

    public static void Save(IReadOnlyList<string> names)
    {
        var settings = AppSettings.Current;
        settings.ExtensionData ??= new Dictionary<string, JsonElement>();
        settings.ExtensionData[Key] = JsonSerializer.SerializeToElement(names);
        try { settings.Save(); }
        catch (Exception ex) { Logger.Error("Gruplar kaydedilemedi", ex); }
    }

    // Groups whose connections are left out of "All connections" (they still show in the group and in search).
    public static HashSet<string> LoadHidden()
    {
        var set = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        var data = AppSettings.Current.ExtensionData;
        if (data is not null && data.TryGetValue(HiddenKey, out var value) && value.ValueKind == JsonValueKind.Array)
            foreach (var item in value.EnumerateArray())
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } n) set.Add(n);
        return set;
    }

    public static void Save(IReadOnlyList<string> names, ISet<string> hidden)
    {
        var settings = AppSettings.Current;
        settings.ExtensionData ??= new Dictionary<string, JsonElement>();
        settings.ExtensionData[HiddenKey] = JsonSerializer.SerializeToElement(names.Where(hidden.Contains).ToList());
        Save(names);
    }

    // A connection is left out of "All connections" when any of its groups is hidden.
    public static bool IsHidden(RdpConnection c, ISet<string> hidden) =>
        hidden.Count > 0 && c.Groups is { Count: > 0 } groups && groups.Any(hidden.Contains);

    public static string Clean(string? name) => (name ?? "").Trim().Replace("\n", " ").Replace("\t", " ");

    private static void AddName(List<string> names, string name)
    {
        if (!names.Contains(name, StringComparer.CurrentCultureIgnoreCase)) names.Add(name);
    }

    public static void AddTo(RdpConnection c, string group)
    {
        c.Groups ??= new();
        if (!c.InGroup(group)) c.Groups.Add(group);
    }

    public static void RemoveFrom(RdpConnection c, string group)
    {
        c.Groups?.RemoveAll(g => string.Equals(g, group, StringComparison.CurrentCultureIgnoreCase));
        if (c.Groups is { Count: 0 }) c.Groups = null;
    }
}

// A row in the sidebar's group list.
public sealed record GroupItem(string Name, int Count, bool Hidden = false)
{
    public string CountText => Count > 0 ? Count.ToString() : "";
}
