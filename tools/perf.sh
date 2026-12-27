#!/usr/bin/env bash
# Times the built game with single effects switched off. Usage: bash tools/perf.sh "" planar shadows ...   (runs one at a time so results stay comparable)
cd "$(dirname "$0")/.." || exit 1
for o in "$@"; do d="$PWD/Builds/perf/${o:-all}"; mkdir -p "$d"; timeout 60 Builds/HyderabadRush/HyderabadRush.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -autoplay -shots "$(cygpath -w "$d")" -seconds "${S:-9}" -perf -off "${o:-none}" -logFile "$(cygpath -w "$d/player.log")" >/dev/null; c=$?; printf '%-22s exit %s  %s\n' "${o:-all on}" $c "$(cat "$d/perf.json")"; done
