#!/bin/zsh
set -euo pipefail
cd "${0:A:h}"
dest="../../星愿壁纸.app"
cache="$PWD/checks/ModuleCache"
mkdir -p checks/Star.iconset "$dest/Contents/MacOS" "$dest/Contents/Resources"
if [[ ! -e checks/Star.icns || Icon.swift -nt checks/Star.icns ]]; then
    xcrun swiftc -module-cache-path "$cache" Icon.swift -o checks/icon
    checks/icon
    node icons.cjs
fi
cp checks/Star.icns "$dest/Contents/Resources/"
cp Info.plist "$dest/Contents/"
node package.cjs "$dest/Contents/Resources/Noel.html"
xcrun swiftc -module-cache-path "$cache" -O -target arm64-apple-macos14.0 main.swift Verify.swift -o checks/NoelDesktop
cp checks/NoelDesktop "$dest/Contents/MacOS/"
codesign --force -s - --identifier local.siqi.NoelDesktop "$dest"
codesign --verify --deep --strict "$dest"
plutil -lint "$dest/Contents/Info.plist"
