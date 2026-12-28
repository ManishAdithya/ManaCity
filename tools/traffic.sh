#!/usr/bin/env bash
# Runs the built game without a picture and watches every vehicle for 3 minutes (15 with S=900) per start. Usage: bash tools/traffic.sh <name> [start …|parked]
# Passes when nothing stands for over a minute except at a red light, nobody crosses on red and nothing overlaps. Logs: Builds/traffic/<name>/
cd "$(dirname "$0")/.." || exit 1
N="$1"; shift; [ $# = 0 ] && set -- "Suchitra Circle" Kompally "Pet Basheerabad" Alwal Bolarum Bowenpally Jeedimetla Quthbullapur parked
EXE="${EXE:-Builds/V1.2/ManaCity6PM.exe}"; D="$PWD/Builds/traffic/$N"; mkdir -p "$D"
for s in "$@"; do f="$D/${s// /_}.log"; p=""; at="$s"; [ "$s" = parked ] && p="-parkTraffic" && at="Suchitra Circle"
  ( . tools/lock.sh; timeout "${T:-165}" "$EXE" -batchmode -nographics -off props -autoplay -start "$at" -checkTraffic "${S:-180}" $p -trafficTrace -logFile "$(cygpath -w "$f")" >/dev/null )
  echo "== $s"; grep -a "HR CHECK" "$f" | cut -c10-330 || echo "no result"; sleep 1
done
