#!/usr/bin/env bash
# Plays the built game by itself and makes a contact sheet. Usage: bash tools/shots.sh <name> [seconds] [extra game args]
cd "$(dirname "$0")/.." || exit 1
n=$1; s=${2:-26}; shift 2; d="$PWD/Builds/shots/$n"; rm -rf "$d"; mkdir -p "$d"
timeout $((s + 45)) Builds/HyderabadRush/HyderabadRush.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -autoplay -shots "$(cygpath -w "$d")" -seconds "$s" -perf -logFile "$(cygpath -w "$d/player.log")" "$@" >/dev/null; echo "exit $?"
grep -aE "Exception|Error|HR SHOT|Crash" "$d/player.log" | head -14; cat "$d/perf.json" 2>/dev/null; ls "$d"/*.png 2>/dev/null | wc -l
i=0; rm -f "$d"/s_*.jpg; for f in "$d"/*.png; do ffmpeg -nostdin -v error -y -i "$f" -vf scale=960:-1 "$d/s_$(printf %02d $i).jpg"; i=$((i+1)); done; ffmpeg -nostdin -v error -y -i "$d/s_%02d.jpg" -vf tile=2x3 -frames:v 1 "$d/sheet.jpg"
