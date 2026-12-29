#!/usr/bin/env bash
# bash tools/long.sh [minutes] [night] [start]. A continuous High 1080p ride.
set -eu
cd "$(dirname "$0")/.."
export MINUTES="${1:-20}"
[[ "$MINUTES" =~ ^[1-9][0-9]*$ ]] || { echo "minutes must be a positive integer"; exit 2; }
mode="${2:-day}"
case "$mode" in
  day) export X="-hour Morning" ;;
  night) export X="-hour Night -monsoon" ;;
  *) echo "use day or night"; exit 2 ;;
esac
export S=$((MINUTES*60)) TOUR=1
exec bash tools/trace.sh "tour-$mode-$(date +%Y%m%d-%H%M%S)" "${3:-Suchitra Junction}"
