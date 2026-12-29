#!/bin/bash
# usage: run_lag.sh PLAYER.app OUTDIR   Runs two headless copies per condition, all conditions together (about 50 s, under half of one core).
APP="$1/Contents/MacOS/One Arm Open"; OUT="$2"; HERE="$(cd "$(dirname "$0")" && pwd)"; mkdir -p "$OUT"
one(){ # name rtt jitter loss port
  local d="$OUT/$1"; mkdir -p "$d"
  python3 "$HERE/lag_proxy.py" $(($5+1)) $5 $2 $3 $4 50 "$d/net.json" & local px=$!
  "$APP" -batchmode -nographics -logFile "$d/host.log" -lagHost $5 -lagOut "$d/host.csv" >/dev/null 2>&1 & local h=$!
  "$APP" -batchmode -nographics -logFile "$d/guest.log" -lagJoin $(($5+1)) -lagOut "$d/guest.csv" >/dev/null 2>&1 & local g=$!
  ( sleep 62; kill $h $g 2>/dev/null ) & local w=$!
  wait $h $g $px; pkill -P $w 2>/dev/null; kill $w 2>/dev/null; true
}
one rtt0 0 0 0 7801 & one rtt50 50 0 0 7811 & one rtt100 100 0 0 7821 & one rtt150 150 0 0 7831 &
one rtt50_jit20 50 20 0 7841 & one rtt100_jit30 100 30 0 7851 & one rtt150_jit40 150 40 0 7861 & one rtt100_jit30_loss5 100 30 5 7871 & one rtt300 300 0 0 7881 & one rtt300_jit30 300 30 0 7891 & wait
