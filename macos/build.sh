#!/bin/bash
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/.." && pwd)"
BUILD="$ROOT/build-macos"
APP="$BUILD/Orbit.app"
VERSION="2.2.0"

rm -rf "$BUILD"
mkdir -p "$BUILD"

SDK="$(xcrun --sdk macosx --show-sdk-path)"

build_arch() {
    local arch="$1"
    xcrun swiftc -O -sdk "$SDK" -target "$arch-apple-macos12.0" \
        -o "$BUILD/Orbit-$arch" \
        "$HERE/main.swift" "$HERE/Model.swift" "$HERE/Views.swift" "$HERE/Island.swift" "$HERE/Updater.swift" \
        -framework AppKit -framework MediaPlayer -framework Carbon
}

build_arch arm64
build_arch x86_64
lipo -create "$BUILD/Orbit-arm64" "$BUILD/Orbit-x86_64" -output "$BUILD/Orbit"

mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$BUILD/Orbit" "$APP/Contents/MacOS/Orbit"
chmod +x "$APP/Contents/MacOS/Orbit"
cp "$HERE/Info.plist" "$APP/Contents/Info.plist"

if xcrun swift "$HERE/icon.swift" "$BUILD/icon.png" && [ -s "$BUILD/icon.png" ]; then
    mkdir -p "$BUILD/Orbit.iconset"
    sips -z 16 16 "$BUILD/icon.png" --out "$BUILD/Orbit.iconset/icon_16x16.png" >/dev/null
    sips -z 32 32 "$BUILD/icon.png" --out "$BUILD/Orbit.iconset/icon_16x16@2x.png" >/dev/null
    sips -z 32 32 "$BUILD/icon.png" --out "$BUILD/Orbit.iconset/icon_32x32.png" >/dev/null
    sips -z 64 64 "$BUILD/icon.png" --out "$BUILD/Orbit.iconset/icon_32x32@2x.png" >/dev/null
    sips -z 128 128 "$BUILD/icon.png" --out "$BUILD/Orbit.iconset/icon_128x128.png" >/dev/null
    sips -z 256 256 "$BUILD/icon.png" --out "$BUILD/Orbit.iconset/icon_128x128@2x.png" >/dev/null
    sips -z 256 256 "$BUILD/icon.png" --out "$BUILD/Orbit.iconset/icon_256x256.png" >/dev/null
    sips -z 512 512 "$BUILD/icon.png" --out "$BUILD/Orbit.iconset/icon_256x256@2x.png" >/dev/null
    sips -z 512 512 "$BUILD/icon.png" --out "$BUILD/Orbit.iconset/icon_512x512.png" >/dev/null
    cp "$BUILD/icon.png" "$BUILD/Orbit.iconset/icon_512x512@2x.png"
    iconutil -c icns "$BUILD/Orbit.iconset" -o "$APP/Contents/Resources/Orbit.icns"
fi

codesign --force --deep --sign - "$APP"

ZIP="$ROOT/Orbit-$VERSION-macos.zip"
rm -f "$ZIP"
ditto -c -k --keepParent "$APP" "$ZIP"
shasum -a 256 "$ZIP" | awk '{print $1}' > "$ROOT/Orbit-$VERSION-macos.sha256"

echo "Built $ZIP"
