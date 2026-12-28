#!/usr/bin/env bash
# Puts pictures of one folder on a contact sheet, two in a row. Usage: bash tools/sheet.sh <folder> <name> <name> …   Result: Builds/shots/<folder>/sheet.jpg
cd "$(dirname "$0")/../Builds/shots/$1" || exit 1; shift; I=(); F=""; L=""; n=0
for a in "$@"; do I+=(-i "$a.png"); F="$F[$n]scale=960:540[a$n];"; L="$L[a$n]"; P="$P${P:+|}$((n % 2 * 960))_$((n / 2 * 540))"; n=$((n + 1)); done
ffmpeg -v error -y "${I[@]}" -filter_complex "$F${L}xstack=inputs=$n:layout=$P:fill=black" -q:v 3 sheet.jpg
