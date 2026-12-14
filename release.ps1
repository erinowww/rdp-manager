# Yeni sürümü kullanıcılara yayınlar: test edilmiş publish\RDPManager.exe'yi güncelleme klasörüne kopyalar
# ve version.json yazar. Kullanıcılar uygulamayı açtığında "Güncelle" bildirimini görür.
# Kullanım: powershell -File release.ps1 -Folder \\sunucu\paylasim\RDPManager -Notes "Yenilikler"
param(
    [Parameter(Mandatory = $true)][string]$Folder,
    [string]$Notes = "",
    [string]$Exe = (Join-Path $PSScriptRoot "publish\RDPManager.exe")
)
$ErrorActionPreference = "Stop"
if (-not (Test-Path $exe)) { throw "Önce build.cmd ile derleyin: $exe yok." }
$version = (Get-Item $exe).VersionInfo.FileVersion
if (-not $version) { throw "Exe sürüm bilgisi okunamadı: $exe" }
if (-not (Test-Path $Folder)) { New-Item -ItemType Directory -Path $Folder | Out-Null }

# Önce exe, sonra version.json: kullanıcı yarım kopyalanmış exe'yi asla görmez.
Copy-Item $exe (Join-Path $Folder "RDPManager.exe.tmp") -Force
Move-Item (Join-Path $Folder "RDPManager.exe.tmp") (Join-Path $Folder "RDPManager.exe") -Force
# Sha256: uygulama indirdiği exe'yi bu özetle doğrular (paylaşımdaki dosya sonradan değişirse güncellemez).
$sha256 = (Get-FileHash (Join-Path $Folder "RDPManager.exe") -Algorithm SHA256).Hash
@{ Version = $version; Notes = $Notes; Published = (Get-Date).ToString("yyyy-MM-dd HH:mm"); Sha256 = $sha256 } |
    ConvertTo-Json | Set-Content (Join-Path $Folder "version.json") -Encoding UTF8
Write-Host "Yayınlandı: $version -> $Folder"