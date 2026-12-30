#!/usr/bin/env bash
# Caches the North Hyderabad extract from OpenStreetMap (ODbL) in data/osm. Usage: bash tools/fetch-osm.sh
cd "$(dirname "$0")/.." && mkdir -p data/osm && cd data/osm || exit 1
extra() { echo "[out:json][timeout:80];(relation[type=restriction]$1;node[highway=crossing]$1;node[traffic_calming]$1;node[highway=traffic_signals]$1;node[barrier]$1;node[power]$1;node[man_made]$1;node[tourism]$1;node[historic]$1;way[power]$1;way[man_made]$1;way[highway=footway]$1;way[amenity]$1;way[landuse]$1;way[natural]$1;);out body;>;out skel qt;"; }
fetch() {
  local b="($2,$3,$4,$5)" q; [ "$6" ] && q="$(extra "$b")" || q="[out:json][timeout:80];(way[highway]$b;way[building]$b;relation[building]$b;way[natural~\"water|tree_row|wood\"]$b;way[waterway]$b;way[leisure]$b;way[landuse]$b;way[railway]$b;way[barrier]$b;node[highway]$b;node[amenity]$b;node[shop]$b;node[place]$b;node[natural=tree]$b;);out body;>;out skel qt;"
  for u in https://overpass-api.de/api/interpreter https://overpass.private.coffee/api/interpreter; do
    curl -sSf --compressed --max-time 100 -A "osm-extract-script/1.0" --data-urlencode "data=$q" "$u" -o "$1.part" &&
      node -e 'const d=JSON.parse(require("fs").readFileSync(process.argv[1]));if(d.remark||!d.elements.length)process.exit(1)' "$1.part" && mv "$1.part" "$1.json" && return 0
  done; echo "$1 failed" >&2; return 1; }
fetch south 17.460 78.430 17.510 78.530 & a=$!; fetch north 17.510 78.430 17.560 78.530 & b=$!
wait $a && wait $b || exit 1
# turn restrictions, water tanks, gates (tools/extras.mjs), one after the other to stay within the server's limits
mkdir -p ../osm-extra && fetch ../osm-extra/extra-south 17.460 78.430 17.510 78.530 more && fetch ../osm-extra/extra-north 17.510 78.430 17.560 78.530 more
# lakes that are stored as relations (tools/lakes.mjs)
curl -sSf --compressed --max-time 100 -A "osm-extract-script/1.0" --data-urlencode 'data=[out:json][timeout:80];relation[natural=water](17.455,78.430,17.560,78.530);out geom;' https://overpass-api.de/api/interpreter -o ../osm-extra/lakes.json
