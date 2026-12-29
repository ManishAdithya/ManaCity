#!/usr/bin/env bash
# The showcase film: short rides through several areas at different times of day, joined. Result: Builds/film/chowrastha-v3.mp4
# Usage: bash tools/film.sh [number of one clip to film again]   Needs ffmpeg and an NVIDIA GPU.
cd "$(dirname "$0")/.." || exit 1
. tools/lock.sh; EXE="${EXE:-Builds/V3/Chowrastha.exe}"; D="$PWD/Builds/film"; mkdir -p "$D"; n=0
clip() { # seconds, then game arguments
  n=$((n+1)); local s=$1; shift; [ -n "$only" ] && [ "$only" != $n ] && return 0
  timeout $((s + 60)) "$EXE" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -autoplay -record "$(cygpath -w "$D/$n.mp4")" -recordSeconds "$s" -logFile "$(cygpath -w "$D/$n.log")" "$@" >/dev/null
  echo "clip $n: $(grep -a "HR RECORD" "$D/$n.log" || echo failed)"
}
only=$1
clip 12 -start "Suchitra Junction" -hour Morning
clip 9 -start Kompally -hour Morning -press F10@.5
clip 9 -start Alwal -hour Morning
clip 9 -start "Pet Basheerabad" -hour Sunset -press F10@.5
clip 9 -start Quthbullapur -hour Sunset
clip 9 -start Bowenpally -hour Night
clip 12 -start "Suchitra Junction" -hour Night -monsoon
rm -f "$D/list.txt"; for i in $(seq 1 $n); do echo "file '$i.mp4'" >> "$D/list.txt"; done
(cd "$D" && ffmpeg -nostdin -v error -y -f concat -safe 0 -i list.txt -c copy -movflags +faststart chowrastha-v3.mp4 && ffprobe -v error -show_entries format=duration,size -of csv=p=0 chowrastha-v3.mp4)
