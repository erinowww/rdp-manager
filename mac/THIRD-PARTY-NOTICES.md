# Third-party software in RDP Manager for macOS

The macOS app ships these components. Their licenses travel with the app in
`RDP Manager.app/Contents/Resources/Licenses/`.

| Component | Used for | License |
| --- | --- | --- |
| [FreeRDP](https://github.com/FreeRDP/FreeRDP) 3.34.2 (with WinPR) | Built-in Remote Desktop engine | Apache License 2.0 |
| [OpenSSL](https://www.openssl.org/) 3 | TLS / NLA encryption inside FreeRDP | Apache License 2.0 |
| [Avalonia](https://avaloniaui.net/) 11 | User interface | MIT |
| [SkiaSharp](https://github.com/mono/SkiaSharp), [HarfBuzzSharp](https://github.com/mono/SkiaSharp) | Drawing and text (via Avalonia) | MIT |
| [.NET](https://dotnet.microsoft.com/) 8 runtime | Runs the app | MIT |

FreeRDP and OpenSSL are compiled from their unmodified sources by `mac/native/build-native.sh`
and linked into `librdpbridge.dylib` together with the app's own bridge code (`mac/native/rdpbridge`, MIT).
