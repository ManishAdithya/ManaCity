#!/usr/bin/env bash
# Compiles the C# in a few seconds without opening Unity, so mistakes show before a slow run: bash tools/check.sh
cd "$(dirname "$0")/../Game" || exit 1
D="/c/Program Files/Unity/Hub/Editor/6000.3.31f1/Editor/Data"; CSC=$(find "$D" -maxdepth 5 -name csc.dll 2>/dev/null | head -1); NET=$(find "$D" -maxdepth 5 -name dotnet.exe 2>/dev/null | head -1); O="$(mktemp -d)"; bad=0
for a in HR.Core HR.World HR.Game HR.UI HR.Editor; do
  r=$(ls -t Library/Bee/artifacts/*E.dag/$a.rsp Library/Bee/artifacts/*/$a.rsp 2>/dev/null | head -1); [ -z "$r" ] && echo "no build record for $a" && continue
  # same options as Unity, but with today's file list, and with the parts just compiled
  dir=$(case $a in HR.Core) echo Core;; HR.World) echo World;; HR.Game) echo Game;; HR.UI) echo UI;; HR.Editor) echo Editor;; esac)
  { grep -vE '^"?Assets/HR/|^[-/](out|refout|analyzer|additionalfile)' "$r" | sed -E "s#\"?Library/Bee/artifacts/[^\"]*/(HR\.[A-Za-z]+)\.ref\.dll\"?#\"$(cygpath -m "$O")/\1.dll\"#"; find Assets/HR/$dir -name '*.cs' -not -path '*/Tests/*' | sed 's/.*/"&"/'; echo "-out:\"$(cygpath -m "$O")/$a.dll\""; } > "$O/$a.rsp"
  "$NET" exec "$CSC" -nologo -noconfig "@$(cygpath -w "$O/$a.rsp")" 2>&1 | grep -E "error" | sort -u | head -${1:-20}; [ -f "$O/$a.dll" ] || bad=1
done
rm -rf "$O"; [ $bad = 0 ] && echo "compiles"; exit $bad
