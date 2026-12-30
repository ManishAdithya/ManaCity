#!/usr/bin/env bash
# Pictures of the game's screens from one run, at set seconds after the city is there, driven by scripted keys and clicks on the same clock.
# Usage: bash tools/screens.sh <folder> <name@second,...> [game args]   Result: Builds/shots/<folder>/<name>.png   Size: W=1280 H=720
cd "$(dirname "$0")/.." || exit 1
. tools/lock.sh; EXE="${EXE:-Builds/V3.0.1/Chowrastha.exe}"; D="$PWD/Builds/shots/$1"; at=$2; shift 2; mkdir -p "$D"; L="$D/${at%%@*}.log"; last=${at##*@}
timeout $((${last%.*} + ${LOAD:-35})) "$EXE" -screen-fullscreen 0 -screen-width ${W:-1920} -screen-height ${H:-1080} -shots "$(cygpath -w "$D")" -at "$at" -seconds 900 -logFile "$(cygpath -w "$L")" "$@" >/dev/null; echo "exit $?"
grep -aE "HR PICTURE|HR UI|HR CLICK|HR NEW ROUTE" "$L" | cut -c1-200; grep -aE -A2 "Exception|Shader error" "$L" | sort | uniq -c | sort -rn | head -8; true
