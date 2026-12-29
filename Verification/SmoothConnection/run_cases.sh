#!/bin/bash
# usage: run_cases.sh PLAYER.app OUTDIR [near|throw]   One pair of headless copies per reported problem, all together (about 50 s).
APP="$1/Contents/MacOS/One Arm Open"; OUT="$2"; HERE="$(cd "$(dirname "$0")" && pwd)"; mkdir -p "$OUT"
one(){ # name case rtt jitter loss port [stalls]
  local d="$OUT/$1"; mkdir -p "$d"
  LAG_STALLS="$7" python3 "$HERE/lag_proxy.py" $(($6+1)) $6 $3 $4 $5 56 "$d/net.json" & local px=$!
  "$APP" -batchmode -nographics -logFile "$d/host.log" -lagHost $6 -lagCase $2 -lagOut "$d/host.csv" >/dev/null 2>&1 & local h=$!
  "$APP" -batchmode -nographics -logFile "$d/guest.log" -lagJoin $(($6+1)) -lagCase $2 $OLD -lagOut "$d/guest.csv" >/dev/null 2>&1 & local g=$!
  ( sleep 58; kill $h $g 2>/dev/null ) >/dev/null 2>&1 & local w=$!
  wait $h $g; kill $px 2>/dev/null; pkill -P $w 2>/dev/null; kill $w 2>/dev/null
  if [ $2 = aim ]; then python3 "$HERE/case_aim.py" "$d/host.csv" "$d/guest.csv" | sed "s/^/$1: /"
  else grep -hoE 'CASE .*' "$d/guest.csv" | sed "s/^/$1: /"; fi
  grep -hE '^[A-Za-z.]+Exception' "$d"/*.log | head -2
}
if [ "$3" = throw ]; then
  # Two quick easy clicks while holding the rival, and combos. OLD=-lagOldThrow sends the clicks the way v0.8.0 did.
  k=0; for r in 0 150 300; do for c in throw throwrope combo; do one $c$r $c $r 0 0 $((8801+k)) & k=$((k+10)); done; done
  one throw300_jit30 throw 300 30 0 $((8801+k)) & wait; exit
fi
if [ "$3" = near ]; then
  k=0; for c in near0 near1 near2 near3 near4 near5 nearA nearP; do one $c $c 300 0 0 $((8701+k)) & k=$((k+10)); done; wait
  python3 "$HERE/case_near.py" "$OUT"; exit
fi
one miss300 miss 300 0 0 8401 & one miss200 miss 200 0 0 8411 & one miss300_jit30 miss 300 30 0 8421 & one lands300 lands 300 0 0 8431 &
one stall stall 100 10 0 8441 "12:0.8,21:0.5" & one hitch hitch 100 10 0 8451 & one practice practice 100 0 0 8461 &
one aim_loss30 aim 100 0 30 8471 & one rim300 rim 300 0 0 8481 & one rim200 rim 200 0 0 8491 & wait
