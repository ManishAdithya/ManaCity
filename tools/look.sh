#!/usr/bin/env bash
# Takes one still picture from each given place. Usage: bash tools/look.sh <folder> name=x,y,z,yaw,pitch[@start] …   Result: Builds/shots/<folder>/<name>.png and sheet.jpg
cd "$(dirname "$0")/.." || exit 1
D="$PWD/Builds/shots/$1"; shift; mkdir -p "$D"; EXE="${EXE:-Builds/V1.2/ManaCity6PM.exe}"
for a in "$@"; do n="${a%%=*}"; v="${a#*=}"; T="$D/$n.d"; rm -rf "$T"; mkdir -p "$T"
  ( . tools/lock.sh; "$EXE" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -autoplay -camera " $v" -shots "$(cygpath -w "$T")" -seconds "${S:-14}" -logFile "$(cygpath -w "$T/log.txt")" >/dev/null & p=$!; for i in $(seq 1 60); do sleep 1; kill -0 $p 2>/dev/null || break; done; kill $p 2>/dev/null; true )
  f=$(ls "$T"/ride-*.png 2>/dev/null | tail -1); [ -n "$f" ] && mv "$f" "$D/$n.png" && rm -rf "$T" || echo "$n: no picture"
done
