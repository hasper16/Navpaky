#!/bin/bash
# Checks an archive of package.sh as a user gets it: unpacked into a folder of their own.
# Usage: check.sh <arm64|x86_64> <archive>
set -euo pipefail

folder=$(mktemp -d "$HOME/navpaky-check.XXXXXX")
ditto -x -k "$2" "$folder"
app="$folder/Navpaky prototype.app"
program="$app/Contents/MacOS/NavpakyPrototype"

codesign --verify --deep --strict --verbose=2 "$app"
[ "$(lipo -archs "$program")" = "$1" ]
[ "$(plutil -extract LSMinimumSystemVersion raw "$app/Contents/Info.plist")" = 15.0 ]

"$program" &
process=$!
sleep 10
# Fails when the program has ended.
kill -0 $process
kill $process
rm -r "$folder"
echo "ok: $1"
