#!/usr/bin/env bash
# Runs the built game without a picture and watches every vehicle for 3 minutes (15 with S=900) per start. Usage: bash tools/traffic.sh <name> [start ...|parked|menu]
# One start per lock, leaving other checkouts a turn between runs. X="-rush" exercises the larger fleet.
# Passes when nothing stands for over a minute except at a red light, nobody crosses on red and nothing overlaps. Logs: Builds/traffic/<name>/
cd "$(dirname "$0")/.." || exit 1
N="$1"; shift
starts=("Suchitra Junction" Kompally "Pet Basheerabad" Alwal Bolarum Bowenpally "Jeedimetla Village" Quthbullapur)
[ $# = 0 ] && set -- "${starts[@]}" parked
if [ "$1" = menu ]; then
  shift
  [ $# = 0 ] && set -- "${starts[@]}"
  for start in "$@"; do bash tools/traffic.sh "$N" "bike-$start" "auto-$start"; done
  exit
fi
EXE="${EXE:-Builds/V3.0.1/Chowrastha.exe}"; D="$PWD/Builds/traffic/$N"; mkdir -p "$D"
one() { local f="$D/${1// /_}.log" p="" at="$1" mode=-autoplay;
  case "$1" in
    bike-*) mode=-menu; at="${1#bike-}" ;;
    auto-*) mode=-menu; at="${1#auto-}"; p="-vehicle auto" ;;
  esac
  [ "$1" = parked ] && p="-parkTraffic" && at="Suchitra Junction"
  timeout "${T:-240}" "$EXE" -batchmode -nographics -off props "$mode" -start "$at" -checkTraffic "${S:-180}" $p $X -trafficTrace -logFile "$(cygpath -w "$f")" >/dev/null; }
bad=0
for s in "$@"; do
  ( . tools/lock.sh; one "$s" ) || bad=1
  f="$D/${s// /_}.log"; echo "== $s"
  grep -a "HR CHECK" "$f" | cut -c10-360
  grep -aq "HR CHECK flow at" "$f" || { echo "no result"; bad=1; }
  grep -aqE "HR CHECK .*FAIL|Exception:" "$f" && bad=1
  sleep 2
done
exit "$bad"
