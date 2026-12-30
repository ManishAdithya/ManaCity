#!/usr/bin/env bash
# Rides the built game by itself at each start and records every frame. Usage: [EXE=…] [S=22] [OFF=…] bash tools/trace.sh <name> [start ...]
# Results: Builds/trace/<name>/<start>.csv (one line per frame, with the cause of slow ones) and .json, summary on the screen.
cd "$(dirname "$0")/.." || exit 1
N="$1"; shift; [ $# = 0 ] && set -- "Suchitra Junction" Kompally "Pet Basheerabad" Alwal Bolarum Bowenpally "Jeedimetla Village" Quthbullapur
EXE="${EXE:-Builds/V3.0.1/Chowrastha.exe}"; D="$PWD/Builds/trace/$N"; mkdir -p "$D"
for s in "$@"; do f="$D/${s// /_}"; rm -f "$f.csv" "$f.json"
  if [ "${TOUR:-0}" = 1 ]; then
    # Keep the player and its per-process sampler together under one lock.
    ( . tools/lock.sh
      : > "$f.log"
      export TOUR_BASE="$(cygpath -w "$f")"
      powershell.exe -NoProfile -NonInteractive -Command '
        $file = $env:TOUR_BASE
        $limit = (Get-Date).AddSeconds(115)
        do {
          Start-Sleep -Milliseconds 500
          $match = Select-String -LiteralPath ($file+".log") -Pattern "HR TOUR sample 0 .*pid (\d+)" | Select-Object -First 1
        } until ($match -or (Get-Date) -gt $limit)
        if (!$match) { exit 1 }
        $gameId = [int]$match.Matches[0].Groups[1].Value
        $clock = [Diagnostics.Stopwatch]::StartNew()
        "minute,seconds,ws,dedicated,shared" | Set-Content -LiteralPath ($file+".memory.csv") -Encoding ascii
        for ($m=0; $m -le [int]$env:MINUTES; $m++) {
          # Sample before the minute boundary, including before the player exits.
          while ($clock.Elapsed.TotalSeconds -lt 60*$m-4) {
            Start-Sleep -Milliseconds 500
            if (!(Get-Process -Id $gameId -ErrorAction SilentlyContinue)) { exit 1 }
          }
          $game = Get-Process -Id $gameId -ErrorAction Stop
          $at = [Math]::Round($clock.Elapsed.TotalSeconds)
          $mem = Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUPROCESSMEMORY | Where-Object { $_.Name -like "pid_${gameId}_*" }
          $dedicated = ($mem | Measure-Object -Property DedicatedUsage -Sum).Sum
          $shared = ($mem | Measure-Object -Property SharedUsage -Sum).Sum
          "$m,$at,$($game.WorkingSet64),$dedicated,$shared" | Add-Content -LiteralPath ($file+".memory.csv") -Encoding ascii
        }' &
      sampler=$!
      timeout "$((S+120))" "$EXE" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -force-d3d11 -tour -start "$s" -seconds "$S" -trace "$TOUR_BASE.csv" $X -logFile "$TOUR_BASE.log" >/dev/null
      result=$?
      wait "$sampler" || echo "Missing memory samples"
      exit "$result"
    ) || exit 1
    node tools/long.mjs "$f" "$MINUTES" || exit 1
    continue
  fi
  ( . tools/lock.sh; "$EXE" -screen-fullscreen 0 -screen-width ${W:-1920} -screen-height ${H:-1080} -autoplay -start "$s" -seconds "${S:-22}" -trace "$(cygpath -w "$f.csv")" -off "${OFF:-none}" $X -logFile "$(cygpath -w "$f.log")" >/dev/null & p=$!; for i in $(seq 1 90); do sleep 1; [ -f "$f.json" ] && break; kill -0 $p 2>/dev/null || break; done; sleep 1; kill $p 2>/dev/null; wait $p 2>/dev/null; true ); [ -f "$f.json" ] || echo "$s: no result"; sleep 3 # lets the other checkout in
done
if [ "${TOUR:-0}" != 1 ]; then node tools/trace.mjs "$D"; fi
