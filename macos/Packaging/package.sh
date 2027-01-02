#!/bin/bash
# Builds the prototype for one processor as an app signed ad hoc, and puts it into an archive.
# Usage: package.sh <arm64|x86_64> <folder of libnavpaky_engine.dylib> <archive>
set -euo pipefail

arch=$1
library=$(cd "$2" && pwd)
archive=$3
package=$(cd "$(dirname "$0")/.." && pwd)
flags=(
  --package-path "$package" --configuration release --arch "$arch" --product NavpakyPrototype
  -Xswiftc -warnings-as-errors
  -Xlinker "-L$library" -Xlinker -rpath -Xlinker @executable_path/../Frameworks
)

swift build "${flags[@]}"
work=$(mktemp -d)
app="$work/Navpaky prototype.app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Frameworks"
cp "$(swift build "${flags[@]}" --show-bin-path)/NavpakyPrototype" "$app/Contents/MacOS/"
cp "$library/libnavpaky_engine.dylib" "$app/Contents/Frameworks/"
cp "$package/Packaging/Info.plist" "$app/Contents/"

# "-" signs ad hoc: no certificate and no account (design D2a).
codesign --force --sign - "$app/Contents/Frameworks/libnavpaky_engine.dylib"
codesign --force --sign - "$app"
ditto -c -k --keepParent "$app" "$archive"
rm -r "$work"
