using System.ComponentModel;
using System.Text.Json.Serialization;

namespace RdpManager.Models;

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

    // Kartta gösterilen kullanıcı: profil seçiliyse profilin adı (liste yenilenirken doldurulur).
    [JsonIgnore]
    public string DisplayUser { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? LastConnectedAt { get; set; }

    // Port varsayılansa "sunucu", değilse "sunucu:port"
    [JsonIgnore]
    public string Address => Port == 3389 ? Host : $"{Host}:{Port}";

    [JsonIgnore]
    public string LastConnectedText =>
        IsConnected ? Services.Loc.T("Conn.Connected")
        : LastConnectedAt is { } t ? Services.Loc.T("Conn.LastConnected", t) : Services.Loc.T("Conn.NeverConnected");

    // Bu uygulamanın açtığı Uzak Masaüstü penceresi hâlâ açık mı (kaydedilmez).
    private bool _isConnected;
    [JsonIgnore]
    public bool IsConnected
    {
        get => _isConnected;
        set
        {
            if (_isConnected == value) return;
            _isConnected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsConnected)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LastConnectedText)));
        }
    }

    // Sol menüde şu an bu oturum mu gösteriliyor (kaydedilmez).
    private bool _isShown;
    [JsonIgnore]
    public bool IsShown
    {
        get => _isShown;
        set
        {
            if (_isShown == value) return;
            _isShown = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsShown)));
        }
    }

    // Açık oturumlar arasındaki sırası (1, 2, 3...); geçiş çubuğunda gösterilir (kaydedilmez).
    private int _slotNumber;
    [JsonIgnore]
    public int SlotNumber
    {
        get => _slotNumber;
        set
        {
            if (_slotNumber == value) return;
            _slotNumber = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SlotNumber)));
        }
    }

    // Kare görünümdeki son ekran görüntüsü (diskten yüklenir, kaydedilmez).
    private System.Windows.Media.ImageSource? _thumbnail;
    [JsonIgnore]
    public System.Windows.Media.ImageSource? Thumbnail
    {
        get => _thumbnail;
        set
        {
            _thumbnail = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Thumbnail)));
        }
    }

    // Bu sürümün tanımadığı alanlar (ör. daha yeni bir sürümün eklediği klasör bilgisi) okunur ve
    // kaydederken aynen geri yazılır; eski sürümle açıp kaydetmek veri kaybettirmez.
    [JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? ExtensionData { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    // Dil değişince listede görünen hesaplanmış metni yeniden okut.
    public void RefreshTexts() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LastConnectedText)));
}
