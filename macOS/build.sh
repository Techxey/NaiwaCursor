#!/bin/bash
set -eu
cd "$(dirname "$0")"
app="$PWD/build/NaiwaCursor.app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources/UI"
cp Info.plist "$app/Contents/"
cp ../art/poses.pak Frog.icns "$app/Contents/Resources/"
cp UI/*.png "$app/Contents/Resources/UI/"
xcrun clang++ -std=c++17 -O2 -fobjc-arc -fblocks -fno-exceptions -fno-rtti -fno-objc-exceptions \
  -mmacosx-version-min=12.0 -arch arm64 -arch x86_64 main.mm \
  -framework Cocoa -framework Carbon -o "$app/Contents/MacOS/NaiwaCursor"
codesign --force --sign - --timestamp=none "$app"
codesign --verify --strict --verbose=2 "$app"
"$app/Contents/MacOS/NaiwaCursor" --check
printf 'Built %s\n' "$app"
