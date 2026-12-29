#!/usr/bin/env bash
# Rides the built game by itself at each start and records every frame. Usage: [EXE=…] [S=22] [OFF=…] bash tools/trace.sh <name> [start ...]
# Results: Builds/trace/<name>/<start>.csv (one line per frame, with the cause of slow ones) and .json, summary on the screen.
cd "$(dirname "$0")/.." || exit 1
N="$1"; shift; [ $# = 0 ] && set -- "Suchitra Junction" Kompally "Pet Basheerabad" Alwal Bolarum Bowenpally "Jeedimetla Village" Quthbullapur
EXE="${EXE:-Builds/V3/Chowrastha.exe}"; D="$PWD/Builds/trace/$N"; mkdir -p "$D"
for s in "$@"; do f="$D/${s// /_}"; rm -f "$f.csv" "$f.json"
  ( . tools/lock.sh; "$EXE" -screen-fullscreen 0 -screen-width ${W:-1920} -screen-height ${H:-1080} -autoplay -start "$s" -seconds "${S:-22}" -trace "$(cygpath -w "$f.csv")" -off "${OFF:-none}" $X -logFile "$(cygpath -w "$f.log")" >/dev/null & p=$!; for i in $(seq 1 90); do sleep 1; [ -f "$f.json" ] && break; kill -0 $p 2>/dev/null || break; done; sleep 1; kill $p 2>/dev/null; wait $p 2>/dev/null; true ); [ -f "$f.json" ] || echo "$s: no result"; sleep 3 # lets the other checkout in
done
node tools/trace.mjs "$D"
