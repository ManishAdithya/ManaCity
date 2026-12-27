# Sourced by the Unity and play scripts: one heavy process at a time across every checkout (16 GB machine, and timings must not overlap).
_L="$LOCALAPPDATA/Temp/manacity.lock"
until mkdir "$_L" 2>/dev/null; do
  _p=$(cat "$_L/pid" 2>/dev/null); if [ -n "$_p" ] && ! kill -0 "$_p" 2>/dev/null; then rm -f "$_L/pid"; rmdir "$_L" 2>/dev/null; continue; fi
  [ -z "$_w" ] && echo "waiting for the other checkout (pid $_p)" && _w=1; sleep 2
done
echo $$ > "$_L/pid"; trap 'rm -f "$_L/pid"; rmdir "$_L" 2>/dev/null' EXIT
