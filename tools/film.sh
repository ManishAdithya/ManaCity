#!/usr/bin/env bash
# The showcase film: short rides through several areas at different times of day, with the game's own sound, between two title cards.
# Usage: bash tools/film.sh [number of one clip to film again | join]   Result: Builds/film/chowrastha-v3.mp4   Needs ffmpeg, Microsoft Edge (for the cards) and an NVIDIA GPU.
cd "$(dirname "$0")/.." || exit 1
. tools/lock.sh; EXE="${EXE:-Builds/V3.0.1/Chowrastha.exe}"; D="$PWD/Builds/film"; mkdir -p "$D"; n=0; only=$1
clip() { # seconds, then game arguments
  n=$((n+1)); local s=$1; shift; [ -n "$only" ] && [ "$only" != $n ] && return 0
  timeout $((s + 60)) "$EXE" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -autoplay -record "$(cygpath -w "$D/$n.mp4")" -recordSeconds "$s" -logFile "$(cygpath -w "$D/$n.log")" "$@" >/dev/null
  echo "clip $n: $(grep -aE "HR RECORD [0-9]|HR PRESS" "$D/$n.log" | tr '\n' ' ' || echo failed)"
}
clip 12 -start "Suchitra Junction" -hour Morning
clip 9 -start Kompally -hour Morning -press F10@.1
clip 9 -start 3746,1539 -vehicle auto -hour Morning
clip 10 -start 3966,258 -hour Sunset -destination 3990,520
clip 9 -start "Pet Basheerabad" -hour Sunset -press F10@.1
clip 9 -start -1540,914 -hour Sunset -destination -1300,912
clip 9 -start -297,-2640 -hour Night -destination -270,-2100
clip 12 -start "Suchitra Junction" -hour Night -monsoon

# Title cards in the colours of the game
edge="/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe"; W="$(cygpath -m "$D")"
card() { # name, html
  echo "<style>@font-face{font-family:A;src:url(../../Game/Assets/HR/UI/Fonts/AnekTelugu-CondensedBold.ttf)}body{margin:0;width:1920px;height:1080px;background:#15130f;color:#f4ecd8;font-family:A;display:flex;flex-direction:column;align-items:center;justify-content:center;text-align:center}h1{font-size:190px;margin:0;line-height:1}b{color:#f2a51f;font-size:92px;font-weight:400}p{font-size:46px;margin:34px 0 0;color:#cfc6b0;line-height:1.35}small{font-size:30px;margin-top:70px;color:#9a917d;line-height:1.5}</style>$2" > "$D/$1.html"
  "$edge" --headless=new --disable-gpu --hide-scrollbars --allow-file-access-from-files --user-data-dir="$W/edge" --window-size=1920,1080 --screenshot="$W/$1.png" "file:///$W/$1.html" 2>/dev/null; }
card intro '<meta charset=utf-8><img src=../../Game/Assets/HR/UI/Brand/logo-latin.png width=1500 style=margin-bottom:-235px><img src=../../Game/Assets/HR/UI/Brand/logo-telugu.png height=230 style=margin-bottom:0><p>North Hyderabad, free to ride</p>'
card outro '<meta charset=utf-8><img src=../../Game/Assets/HR/UI/Brand/logo-latin.png width=1500 style=margin-bottom:-235px><img src=../../Game/Assets/HR/UI/Brand/logo-telugu.png height=230 style=margin-bottom:0><p>github.com/ManishAdithya/ManaCity</p><small>Everything shown was recorded in the game.<br>Map data © OpenStreetMap contributors, ODbL. Buildings: Microsoft, Google Open Buildings. Ground: Copernicus DEM.</small>'

# Short fades between the parts, and the sound raised to the usual level for video
in=(-loop 1 -framerate 30 -t 2.5 -i "$W/intro.png" -f lavfi -t 2.5 -i anullsrc=r=48000:cl=stereo); f="[0:v]format=yuv420p,setsar=1,fade=in:0:12,fade=out:63:12[v0];[1:a]anull[a0];"; j="[v0][a0]"
for i in $(seq 1 $n); do
  in+=(-i "$W/$i.mp4"); k=$((i+1)); s=$(ffprobe -v error -select_streams v -show_entries stream=duration -of csv=p=0 "$W/$i.mp4" | tr -d '\r'); o=$(awk "BEGIN{print $s-0.3}")
  f+="[$k:v]setsar=1,fps=30,fade=t=in:d=0.3,fade=t=out:st=$o:d=0.3[v$i];[$k:a]aresample=48000,aformat=channel_layouts=stereo,afade=t=in:d=0.3,afade=t=out:st=$o:d=0.3[a$i];"; j+="[v$i][a$i]"
done
k=$((n+2)); in+=(-loop 1 -framerate 30 -t 4 -i "$W/outro.png" -f lavfi -t 4 -i anullsrc=r=48000:cl=stereo)
f+="[$k:v]format=yuv420p,setsar=1,fade=in:0:12,fade=out:108:12[ve];[$((k+1)):a]anull[ae];$j[ve][ae]concat=n=$((n+2)):v=1:a=1[v][m];[m]loudnorm=I=-17:TP=-1.5[a]"
ffmpeg -nostdin -v error -y "${in[@]}" -filter_complex "$f" -map "[v]" -map "[a]" -c:v h264_nvenc -preset p7 -rc vbr -cq 22 -b:v 14M -maxrate 20M -bufsize 30M -pix_fmt yuv420p -c:a aac -b:a 192k -ar 48000 -movflags +faststart "$W/chowrastha-v3.mp4" && ffprobe -v error -show_entries format=duration,size -of csv=p=0 "$W/chowrastha-v3.mp4"
