#!/usr/bin/env bash
# Runs the built game without a picture and watches every vehicle for 3 minutes (15 with S=900) per start. Usage: bash tools/traffic.sh <name> [start …|parked]
# Two starts run side by side under one lock (J=1 for one at a time); the steps are fixed, so the result does not depend on speed, only msPerStep does.
# Passes when nothing stands for over a minute except at a red light, nobody crosses on red and nothing overlaps. Logs: Builds/traffic/<name>/
cd "$(dirname "$0")/.." || exit 1
N="$1"; shift; [ $# = 0 ] && set -- "Suchitra Junction" Kompally "Pet Basheerabad" Alwal Bolarum Bowenpally "Jeedimetla Village" Quthbullapur parked
EXE="${EXE:-Builds/V2/Chowrastha.exe}"; D="$PWD/Builds/traffic/$N"; J="${J:-2}"; mkdir -p "$D"
one() { local f="$D/${1// /_}.log" p="" at="$1"; [ "$1" = parked ] && p="-parkTraffic" && at="Suchitra Junction"
  timeout "${T:-240}" "$EXE" -batchmode -nographics -off props -autoplay -start "$at" -checkTraffic "${S:-180}" $p -trafficTrace -logFile "$(cygpath -w "$f")" >/dev/null; }
( . tools/lock.sh; for s in "$@"; do while [ "$(jobs -rp | wc -l)" -ge "$J" ]; do wait -n; done; one "$s" & sleep 2; done; wait )
for s in "$@"; do echo "== $s"; grep -a "HR CHECK" "$D/${s// /_}.log" | cut -c10-330 || echo "no result"; done
