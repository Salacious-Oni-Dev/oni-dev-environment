#!/usr/bin/env bash
# LiveDev setup for a dev install (LIVEDEV.md §2). Builds the oni-dev CLI and the OniLiveDev host
# from a LiveDev checkout, prints their md5s and, with --install, copies the host into the dev
# install's DevData mods/dev folder. It never edits mods.json (enable the mod in the game's Mods
# screen), never touches a firewall rule, and refuses while the game is running.
# Usage: setup-livedev.sh <livedev-checkout> <game-root> [--install] [--lib <game Managed dir>]
set -euo pipefail
SRC=${1:?usage: setup-livedev.sh <livedev-checkout> <game-root> [--install] [--lib DIR]}
GAME=${2:?usage: setup-livedev.sh <livedev-checkout> <game-root> [--install] [--lib DIR]}
shift 2
INSTALL=0
LIB="$GAME/OxygenNotIncluded_Data/Managed"
while [ $# -gt 0 ]; do
  case "$1" in
    --install) INSTALL=1; shift ;;
    --lib) LIB="$2"; shift 2 ;;
    *) echo "unknown option $1"; exit 2 ;;
  esac
done
[ -f "$SRC/cli/oni-dev.csproj" ] && [ -f "$SRC/host/OniLiveDev.csproj" ] || { echo "$SRC is not a LiveDev checkout"; exit 2; }
[ -f "$LIB/0Harmony.dll" ] && [ -f "$LIB/Assembly-CSharp.dll" ] || { echo "no game assemblies in $LIB (pass --lib)"; exit 2; }
export DOTNET_ROOT=${DOTNET_ROOT:-$HOME/.dotnet} PATH=$HOME/.dotnet:$PATH
dotnet --list-sdks | grep -q '^9\.' || { echo ".NET 9 SDK not found (install it, then set DOTNET_ROOT)"; exit 2; }

game_running() {
  command -v tasklist.exe >/dev/null || return 1
  local out rc=0
  out=$(tasklist.exe < /dev/null 2>&1) || rc=$?
  # A failed tasklist is UNKNOWN, never "not running".
  if [ "$rc" != 0 ] || ! grep -qE '^(System Idle Process|System) ' <<<"$out"; then echo "tasklist UNKNOWN - refusing"; exit 1; fi
  grep -qi "OxygenNotIncluded" <<<"$out"
}

dotnet build "$SRC/cli" -c Release -nologo -v:q
dotnet build "$SRC/host" -c Release -nologo -v:q -p:ModLibDir="$LIB/"
HOST_DLL="$SRC/host/bin/Release/OniLiveDev.dll"
echo "oni-dev: $SRC/cli/bin/Release/net9.0/oni-dev"
echo "host:    $HOST_DLL md5 $(md5sum "$HOST_DLL" | cut -c1-8)"
echo "Point oni-dev at these game assemblies with --lib $LIB (or ONI_LIVEDEV_LIB)."

if [ "$INSTALL" = 1 ]; then
  if game_running; then echo "the game is running - close it first"; exit 1; fi
  DEST="$GAME/DevData/OxygenNotIncluded/mods/dev/OniLiveDev"
  mkdir -p "$DEST"
  cp -f "$HOST_DLL" "$SRC/host/mod.yaml" "$SRC/host/mod_info.yaml" "$DEST/"
  echo "installed: $DEST (start ONI once, enable OniLiveDev in Mods, restart)"
fi
