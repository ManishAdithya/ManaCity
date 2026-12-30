#!/usr/bin/env bash
# Times the built game with single effects switched off. Usage: bash tools/perf.sh "" planar shadows ...   (runs one at a time so results stay comparable)
cd "$(dirname "$0")/.." || exit 1
. tools/lock.sh; EXE="${EXE:-Builds/V3.0.1/Chowrastha.exe}"
for o in "$@"; do d="$PWD/Builds/perf/${o:-all}"; mkdir -p "$d"; timeout 60 "$EXE" -screen-fullscreen 0 -screen-width ${W:-1920} -screen-height ${H:-1080} -autoplay -shots "$(cygpath -w "$d")" -seconds "${S:-9}" -perf -off "${o:-none}" -logFile "$(cygpath -w "$d/player.log")" >/dev/null; c=$?; printf '%-22s exit %s  %s\n' "${o:-all on}" $c "$(cat "$d/perf.json")"; done
