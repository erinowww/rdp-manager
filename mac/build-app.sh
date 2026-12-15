#!/usr/bin/env bash
# Builds "RDP Manager.app" for macOS and zips it.
#   ./build-app.sh            -> Apple silicon (osx-arm64)
#   ./build-app.sh osx-x64    -> Intel Macs
# Run native/build-native.sh <rid> first (builds the RDP engine; needs a Mac).
# Output: mac/dist/RDPManager-<version>-<rid>.zip  (contains "RDP Manager.app")
# Needs the .NET 8 SDK. Runs on macOS or Linux. The app is ad-hoc signed (required on Apple
# silicon) with codesign on macOS, or with rcodesign on Linux if it is installed. It is not notarized, see README.md for the first launch.
set -euo pipefail

RID="${1:-osx-arm64}"
case "$RID" in osx-arm64|osx-x64) ;; *) echo "Unknown runtime: $RID (use osx-arm64 or osx-x64)" >&2; exit 1 ;; esac

HERE="$(cd "$(dirname "$0")" && pwd)"
PROJECT="$HERE/src/RdpManager.Mac/RdpManager.Mac.csproj"
DIST="$HERE/dist"
PUBLISH="$DIST/publish-$RID"
APP="$DIST/$RID/RDP Manager.app"

export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 AVALONIA_TELEMETRY_OPTOUT=1

VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$PROJECT" | head -1)"
rm -rf "$PUBLISH" "$DIST/$RID"
# Single file: the managed .dll files go inside the executable, so Contents/MacOS holds only Mach-O
# files (the executable and native .dylib files). Loose .dll files there cannot be sealed by the code
# signature and make macOS report the app as "damaged".
dotnet publish "$PROJECT" -c Release -r "$RID" --self-contained true -o "$PUBLISH" \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=false -p:EnableCompressionInSingleFile=false

mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$PUBLISH/." "$APP/Contents/MacOS/"
cp "$HERE/src/RdpManager.Mac/Packaging/RDPManager.icns" "$APP/Contents/Resources/"

# Built-in Remote Desktop engine (FreeRDP + bridge), from native/build-native.sh.
NATIVE="$HERE/native/out/$RID"
if [ -f "$NATIVE/librdpbridge.dylib" ]; then
  cp "$NATIVE/librdpbridge.dylib" "$APP/Contents/MacOS/"
  mkdir -p "$APP/Contents/Resources/Licenses"
  cp "$NATIVE/licenses/"* "$APP/Contents/Resources/Licenses/"
  cp "$HERE/THIRD-PARTY-NOTICES.md" "$APP/Contents/Resources/Licenses/"
else
  echo "error: $NATIVE/librdpbridge.dylib is missing; run native/build-native.sh $RID first" >&2
  exit 1
fi
sed "s/@VERSION@/$VERSION/g" "$HERE/src/RdpManager.Mac/Packaging/Info.plist" > "$APP/Contents/Info.plist"
printf 'APPL????' > "$APP/Contents/PkgInfo"
chmod +x "$APP/Contents/MacOS/RDPManager"

if command -v codesign >/dev/null 2>&1; then
  codesign --force --deep --sign - "$APP"
  codesign --verify --deep --strict "$APP"
elif command -v rcodesign >/dev/null 2>&1; then
  # Linux: ad-hoc signature with rcodesign (https://github.com/indygreg/apple-platform-rs).
  rcodesign sign "$APP"
else
  echo "warning: not signed (no codesign/rcodesign). Apple silicon Macs will refuse to start it." >&2
fi

ZIP="$DIST/RDPManager-$VERSION-$RID.zip"
rm -f "$ZIP"
if command -v ditto >/dev/null 2>&1; then
  ditto -c -k --sequesterRsrc --keepParent "$APP" "$ZIP"
else
  (cd "$DIST/$RID" && zip -qry "$ZIP" "RDP Manager.app")
fi
echo "Built $ZIP"
