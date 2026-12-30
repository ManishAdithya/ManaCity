#!/usr/bin/env bash
# Turns a finished build into a verified ZIP and a GitHub release draft. Never publishes.
# Usage: bash tools/release.sh pack|verify|draft|all <tag>
#   pack    Builds/<folder> -> Builds/release/<name>-<tag>-win-x64.zip, with guide, credits and licences
#   verify  unpacks the ZIP in a new folder outside the repository, compares every file, then lets the game ride itself there
#   draft   creates or updates the draft from docs/releases/<tag>.md; needs a passed verify
set -e; cd "$(dirname "$0")/.."; step=$1 tag=$2 out="$PWD/Builds/release"; mkdir -p "$out"
case "$tag" in # tag -> build folder, program, title. Add one line per version.
  v1)     dir=Builds/HyderabadRush exe=HyderabadRush title="Hyderabad Rush: North Edition (Version 1)" ;;
  v1.1.0) dir=Builds/V1.1 exe=ManaCity6PM title="Mana City, 6 PM: Version 1.1" ;;
  v1.2.0) dir=Builds/V1.2 exe=ManaCity6PM title="Mana City, 6 PM: Version 1.2" ;;
  v2.0.0) dir=Builds/V2 exe=Chowrastha title="Chowrastha: Version 2" ;;
  v3.0.0) dir=Builds/V3 exe=Chowrastha title="Chowrastha: Version 3" ;;
  v3.0.1) dir=Builds/V3.0.1 exe=Chowrastha title="Chowrastha: Version 3.0.1" ;;
  *) echo "unknown version $tag: add it to tools/release.sh"; exit 1 ;;
esac
git rev-parse -q --verify "refs/tags/$tag" >/dev/null || { echo "no tag $tag"; exit 1; }
name="$exe-$tag-win-x64" zip="$out/$exe-$tag-win-x64.zip"; TAR=/c/Windows/System32/tar.exe # this one writes ZIP files

pack() {
  local s="$out/stage-$tag/$name"; rm -rf "$out/stage-$tag"; mkdir -p "$s"
  for f in "$dir"/*; do case "$f" in *DoNotShip*|*BackUpThisFolder*|*.log) ;; *) cp -r "$f" "$s/" ;; esac; done
  for f in "$exe.exe" UnityPlayer.dll UnityCrashHandler64.exe MonoBleedingEdge "${exe}_Data/data.unity3d" "${exe}_Data/Managed/HR.Game.dll" "${exe}_Data/StreamingAssets/World/world.json"; do [ -e "$s/$f" ] || { echo "missing $f"; exit 1; }; done
  sed 's/$/\r/' docs/INSTALL.md > "$s/HOW TO PLAY.txt"; git show "$tag:ATTRIBUTION.md" | sed 's/$/\r/' > "$s/CREDITS.txt"; mkdir "$s/licenses"; cp docs/licenses/* "$s/licenses/"
  (cd "$s" && find . -type f ! -name files.sha256 -print0 | sort -z | xargs -0 sha256sum > "$out/$name.files"); rm -f "$zip" "$out/$name.passed"
  (cd "$out/stage-$tag" && "$TAR" -a -c -f "$(cygpath -w "$zip")" "$name"); rm -rf "$out/stage-$tag"
  (cd "$out" && sha256sum "$name.zip" > "$name.zip.sha256"); ls -l "$zip" | awk '{printf "packed %.0f MB\n", $5/1048576}'
}

verify() {
  local t; t="$(mktemp -d "$TEMP/manacity-check-XXXX")"; local w="$t/A folder with spaces"; mkdir "$w"; "$TAR" -x -f "$(cygpath -w "$zip")" -C "$(cygpath -w "$w")"
  (cd "$w/$name" && sha256sum -c --quiet "$out/$name.files") && echo "files match: $(wc -l < "$out/$name.files")"
  . tools/lock.sh; local shots="$out/$name-check"; rm -rf "$shots"; mkdir -p "$shots"
  # started from its own folder with a bare search path, so nothing installed for development can help it
  ( cd "$w/$name"; PATH="/c/Windows/System32:/c/Windows" ./"$exe.exe" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -autoplay -seconds 22 -perf -shots "$(cygpath -w "$shots")" -logFile "$(cygpath -w "$shots/player.log")" ) & local g=$! code=0
  sleep 12; powershell -NoProfile -Command "Get-Process $exe | Select -Expand Modules | Select -Expand FileName | Where { \$_ -notmatch '^C:\\\\Windows' }" 2>/dev/null | tr -d '\r' | sort -u > "$shots/modules.txt" || true
  wait $g || code=$?; local bad; bad=$(grep -acE "Exception|Crash!!!|could not be loaded|Failed to load" "$shots/player.log" || true)
  echo "exit $code, errors $bad, pictures $(ls "$shots"/*.png | wc -l), $(cat "$shots/perf.json")"; echo "loaded from outside the folder:"; grep -v "A folder with spaces" "$shots/modules.txt" || echo "  nothing"
  if grep -aiq "Documents/ManaCity" "$shots/player.log"; then echo "FAIL: it read the development folder"; exit 1; fi
  if [ "$code" = 0 ] && [ "$bad" = 0 ] && [ -s "$shots/perf.json" ]; then cp "$zip.sha256" "$out/$name.passed"; echo "PASS $name"; else echo "FAIL $name"; exit 1; fi
  rm -rf "$t" # made by this script a minute ago
}

draft() {
  cmp -s "$zip.sha256" "$out/$name.passed" || { echo "verify this ZIP first"; exit 1; }
  local n="$out/$tag.md"; sed "s/@SHA256@/$(cut -d' ' -f1 "$zip.sha256")/; s/@SIZE@/$(($(stat -c %s "$zip") / 1048576)) MB/" "docs/releases/$tag.md" > "$n"
  if [ "$(gh release view "$tag" --json isDraft -q .isDraft 2>/dev/null || echo none)" = false ]; then echo "$tag is already published, leaving it alone"; exit 1; fi
  if gh release view "$tag" >/dev/null 2>&1; then gh release edit "$tag" --draft --title "$title" --notes-file "$n"; gh release upload "$tag" "$zip" "$zip.sha256" --clobber
  else gh release create "$tag" --verify-tag --draft --title "$title" --notes-file "$n" "$zip" "$zip.sha256"; fi
}
case "$step" in pack) pack ;; verify) verify ;; draft) draft ;; all) pack; verify; draft ;; *) echo "pack, verify, draft or all"; exit 1 ;; esac
