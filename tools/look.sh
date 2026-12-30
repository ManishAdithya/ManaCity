#!/usr/bin/env bash
# Takes one still picture from each given place, all in one run of the game. Usage: bash tools/look.sh <folder> name=x,y,z,yaw,pitch[,field of view] …   Result: Builds/shots/<folder>/<name>.png
cd "$(dirname "$0")/.." || exit 1
D="$PWD/Builds/shots/$1"; shift; T="$D/run.d"; rm -rf "$T"; mkdir -p "$T"; EXE="${EXE:-Builds/V3.0.1/Chowrastha.exe}"; V=""; N=()
for a in "$@"; do N+=("${a%%=*}"); V="$V${V:+|}${a#*=}"; done
[ ${#N[@]} = 1 ] && V="$V|$V" # a single view is taken twice, the second one counts
( . tools/lock.sh; "$EXE" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -autoplay -camera " $V" -shots "$(cygpath -w "$T")" -logFile "$(cygpath -w "$T/log.txt")" ${ARGS:-} >/dev/null & p=$!; for i in $(seq 1 $((40 + 8 * ${#N[@]}))); do sleep 1; kill -0 $p 2>/dev/null || break; done; kill $p 2>/dev/null; true )
for i in "${!N[@]}"; do f=$(printf '%s/ride-%03d.png' "$T" $((i + 1))); [ -f "$f" ] && mv "$f" "$D/${N[$i]}.png" || echo "${N[$i]}: no picture"; done
grep -aE "Exception|Shader error" "$T/log.txt" | sort | uniq -c | head; true
