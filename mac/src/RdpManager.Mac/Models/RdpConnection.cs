using System.ComponentModel;
using System.Text.Json.Serialization;
using RdpManager.Services;

namespace RdpManager.Models;

// Same saved fields as the Windows app's RdpConnection, so connections.json is interchangeable.
// The Windows-only parts (in-app session state, screenshot thumbnails) are left out.
public class RdpConnection : INotifyPropertyChanged
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 3389;
    public string Username { get; set; } = "";
    public bool SavePassword { get; set; }
    public bool FullScreen { get; set; } = true;
    public bool IgnoreCertificateWarning { get; set; }
    public Guid? ProfileId { get; set; }
    public bool IsFavorite { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? LastConnectedAt { get; set; }

    // The user's own groups (e.g. "Ortak") this connection is in; it still shows under All connections.
    // Left out of the file when empty; the Windows app keeps it as an unknown field.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Groups { get; set; }

    public bool InGroup(string name) => Groups?.Contains(name, StringComparer.CurrentCultureIgnoreCase) == true;

    // Fields this version does not know (e.g. folders added by a newer Windows build) are kept and
    // written back unchanged, so saving on the Mac never drops data.
    [JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? ExtensionData { get; set; }

    // Shown on the card: the profile name when a profile is used (filled in when the list refreshes).
    private string _displayUser = "";
    [JsonIgnore]
    public string DisplayUser
    {
        get => _displayUser;
        set { _displayUser = value; Changed(nameof(DisplayUser)); Changed(nameof(HasUser)); }
    }

    [JsonIgnore]
    public bool HasUser => DisplayUser.Length > 0;

    [JsonIgnore]
    public string Address => Port == 3389 ? Host : $"{Host}:{Port}";

    [JsonIgnore]
    public string Initial => (Name.Trim().Length > 0 ? Name.Trim()[..1] : "?").ToUpperInvariant();

    [JsonIgnore]
    public string LastConnectedText =>
        LastConnectedAt is { } t ? MacText.T("Conn.LastConnected", t) : MacText.T("Conn.NeverConnected");

    // Card background: a calm two-color gradient picked from the connection id, so a card keeps its color.
    private static readonly (string From, string To)[] Gradients =
    {
        ("#3B5BDB", "#1C7ED6"), ("#0B7285", "#1098AD"), ("#5F3DC4", "#7048E8"), ("#2B8A3E", "#37B24D"),
        ("#C2255C", "#E64980"), ("#D9480F", "#F76707"), ("#364FC7", "#4C6EF5"), ("#495057", "#868E96"),
    };

    [JsonIgnore]
    public Avalonia.Media.IBrush PreviewBrush
    {
        get
        {
            var (from, to) = Gradients[(Id.GetHashCode() & 0x7fffffff) % Gradients.Length];
            return new Avalonia.Media.LinearGradientBrush
            {
                StartPoint = new Avalonia.RelativePoint(0, 0, Avalonia.RelativeUnit.Relative),
                EndPoint = new Avalonia.RelativePoint(1, 1, Avalonia.RelativeUnit.Relative),
                GradientStops =
                {
                    new Avalonia.Media.GradientStop(Avalonia.Media.Color.Parse(from), 0),
                    new Avalonia.Media.GradientStop(Avalonia.Media.Color.Parse(to), 1),
                },
            };
        }
    }

    [JsonIgnore]
    public string FavoriteGlyph => IsFavorite ? "★" : "☆";

    [JsonIgnore]
    public string FavoriteTip => MacText.T(IsFavorite ? "Main.FavoriteRemove" : "Main.FavoriteAdd");

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Changed(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    // Re-read every computed text (language change, edit, favorite toggle).
    public void RefreshTexts()
    {
        foreach (var name in new[] { nameof(Name), nameof(Address), nameof(Initial), nameof(LastConnectedText),
                     nameof(FavoriteGlyph), nameof(FavoriteTip), nameof(IsFavorite) })
            Changed(name);
    }
}
