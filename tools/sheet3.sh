#!/usr/bin/env bash
# Puts pictures side by side: bash tools/sheet3.sh <out.jpg> <columns> <width> <picture>…
o=$1; c=$2; w=$3; shift 3; h=$((w * 9 / 16)); n=$#; f=""; l=""; a=(); i=0; for p in "$@"; do a+=(-i "$p"); f="$f[$i]scale=$w:$h[v$i];"; l="$l${l:+|}$((i % c * w))_$((i / c * h))"; i=$((i + 1)); done
v=""; for ((k = 0; k < n; k++)); do v="$v[v$k]"; done; ffmpeg -v error -y "${a[@]}" -filter_complex "$f${v}xstack=inputs=$n:fill=black:layout=$l" -q:v 3 "$o"
