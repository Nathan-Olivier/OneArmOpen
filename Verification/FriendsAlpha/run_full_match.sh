#!/bin/bash
# usage: run_full_match.sh PLAYER.app OUTDIR   Two copies play whole matches to nine and the rematch, with cards, on four connections. About five minutes.
APP="$1/Contents/MacOS/One Arm Open"; OUT="$2"; HERE="$(cd "$(dirname "$0")/../SmoothConnection" && pwd)"; mkdir -p "$OUT"
one(){ # name rtt jitter loss port
  local d="$OUT/$1" q=$5 L=330; mkdir -p "$d"; local X="-lagBrawl -lagCards -lagHealth 25 -lagSeconds 285 -lagSeed $5"
  python3 "$HERE/lag_proxy.py" $((q+1)) $q $2 $3 $4 $L "$d/net.json" & local px=$!
  "$APP" -batchmode -nographics -logFile "$d/host.log" -lagHost $q $X -lagOut "$d/host.csv" >/dev/null 2>&1 & local h=$!
  "$APP" -batchmode -nographics -logFile "$d/guest.log" -lagJoin $((q+1)) $X -lagOut "$d/guest.csv" >/dev/null 2>&1 & local g=$!
  ( sleep $L; kill $h $g 2>/dev/null ) >/dev/null 2>&1 & local w=$!
  wait $h $g; kill $px 2>/dev/null; pkill -P $w 2>/dev/null; kill $w 2>/dev/null
  for s in host guest; do grep -oE 'round [0-9]+ .*' "$d/$s.csv" > "$d/$s.see"; done
  local n=$(( $(wc -l < "$d/host.see") < $(wc -l < "$d/guest.see") ? $(wc -l < "$d/host.see") : $(wc -l < "$d/guest.see") ))
  cmp -s <(head -$n "$d/host.see") <(head -$n "$d/guest.see") && [ $n -gt 0 ] && r=AGREE || r=DIFFER
  echo "$1: $r on $n events; matches finished host $(grep -cE ' MATCH [0-9]' "$d/host.see") guest $(grep -cE ' MATCH [0-9]' "$d/guest.see"); rematches host $(grep -c REMATCH "$d/host.see") guest $(grep -c REMATCH "$d/guest.see"); errors $(cat "$d"/*.log | grep -cE '^[A-Za-z.]+Exception|^Error')"
  grep -E 'MATCH' "$d/guest.see" | sed 's/^/    /'
}
one ping0 0 0 0 9310 & one ping100 100 20 0 9320 & one ping300 300 0 0 9330 & one ping300_bad 300 30 3 9340 & wait
