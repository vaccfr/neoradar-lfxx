#!/usr/bin/env bash
# Builds and tests the plugins whose source lives here, and packs each as a .nrplugin in shared/package/plugins.
#
#   NEORADAR_PLUGINSDK_DIR=<plugin-sdk checkout> scripts/build-plugins.sh
#
# The SDK checkout is neoradar-project/plugin-sdk (or the client's extern/NeoRadar.PluginSdk) at the version the
# client ships: a plugin built on a newer SDK patch than the client's is refused. The archive is committed, like the
# vIFF CDM plugin's, so CI copies it and needs neither .NET nor the SDK.
# Needs the .NET 10 SDK and neoradar-cli (or NEORADAR_CLI="node <cli>/dist/index.js").
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cli="${NEORADAR_CLI:-neoradar-cli}"
out="$repo/shared/package/plugins"

if [[ -z "${NEORADAR_PLUGINSDK_DIR:-}" && ! -d "$repo/plugins/cofrance-light/extern/plugin-sdk" ]]; then
  echo "Set NEORADAR_PLUGINSDK_DIR to a checkout of the NeoRadar plugin SDK; nothing was built." >&2
  exit 1
fi

stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT

# name|solution|project|assembly
plugins=(
  "cofrance-light|plugins/cofrance-light/CoFranceLight.slnx|plugins/cofrance-light/src/CoFranceLight/CoFranceLight.csproj|CoFranceLight"
)

for entry in "${plugins[@]}"; do
  IFS='|' read -r name solution project assembly <<<"$entry"
  echo "== $name"
  dotnet build "$repo/$solution" -c Release
  dotnet test "$repo/$solution" -c Release --no-build
  # The project's own output, not -o: that would put the referenced SDK beside it.
  bin="$repo/$(dirname "$project")/bin/Release/net10.0"

  if [[ -e "$bin/NeoRadar.PluginSdk.dll" ]]; then
    echo "$name: the build carries NeoRadar.PluginSdk.dll, so the client would refuse it; nothing was packed." >&2
    exit 1
  fi

  # One managed assembly with no native code serves every platform; the archive keys pick a binary by platform.
  mkdir -p "$stage/plugins/$name"
  for target in windows.dll mac.dylib linux.so; do
    cp "$bin/$assembly.dll" "$stage/plugins/$name/$target"
  done
done

mkdir -p "$out"
(cd "$stage" && $cli create-plugin-archives "$stage/plugins" -o "$out" --no-confirmation)
for entry in "${plugins[@]}"; do
  echo "Packed $out/${entry%%|*}.nrplugin"
done
