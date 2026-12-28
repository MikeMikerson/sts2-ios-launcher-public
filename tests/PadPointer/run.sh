#!/usr/bin/env bash
# Run after ./setup.sh --prepare-only. Optionally pass the UDID of a booted arm64 iPad simulator.
set -euo pipefail
cd "$(dirname "$0")/../.."
export DOTNET_ROOT="$PWD/tools/ios-dotnet" DOTNET_CLI_HOME="$PWD/.tools/dotnet-home"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false
export PATH="$DOTNET_ROOT:$PATH" NUGET_PACKAGES="$PWD/.tools/nuget/packages"
out="$PWD/.work/pointer-tests"
mkdir -p "$out"
dotnet build tests/PadPointer/InputTest.csproj --verbosity quiet
scripts/godot.sh --headless --path tests/PadPointer --quit-after 150 | tee "$out/godot.log"
grep -q 'Pointer tests complete' "$out/godot.log"
if [[ -n "${1:-}" ]]; then
    xcrun --sdk iphonesimulator clang++ -std=c++17 -I src/STS2Mobile.FullGame/native -fobjc-arc \
        -target arm64-apple-ios15.0-simulator -framework CoreGraphics -framework UIKit -framework Foundation \
        tests/PadPointer/UIKitInput.mm -o "$out/check"
    xcrun simctl spawn "$1" "$out/check"
fi
