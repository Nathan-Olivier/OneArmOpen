#!/bin/bash
# usage: run_match.sh PLAYER.app OUTDIR rules|brawl|cards   Two headless copies per condition. Compares both screens.
APP="$1/Contents/MacOS/One Arm Open"; OUT="$2"; MODE="$3"; HERE="$(cd "$(dirname "$0")" && pwd)"; mkdir -p "$OUT"
[ "$MODE" = rules ] && { H=-probeHost; J=-probeJoin; X=; BASE=7900; L=100; } || { H=-lagHost; J=-lagJoin; X=-lagBrawl; BASE=8000; L=58; }
# Fights with cards. Health starts higher, or Cornered would work all the time.
[ "$MODE" = cards ] && { X="-lagBrawl -lagCards -lagHealth 60"; BASE=8500; }
one(){ # name rtt jitter loss offset
  local d="$OUT/$1" q=$((BASE+$5)); mkdir -p "$d"
  python3 "$HERE/lag_proxy.py" $((q+1)) $q $2 $3 $4 $L "$d/net.json" & local px=$!
  "$APP" -batchmode -nographics -logFile "$d/host.log" $H $q $X -lagOut "$d/host.csv" >/dev/null 2>&1 & local h=$!
  "$APP" -batchmode -nographics -logFile "$d/guest.log" $J $((q+1)) $X -lagOut "$d/guest.csv" >/dev/null 2>&1 & local g=$!
  ( sleep $L; kill $h $g 2>/dev/null ) >/dev/null 2>&1 & local w=$!
  wait $h $g; kill $px 2>/dev/null; pkill -P $w 2>/dev/null; kill $w 2>/dev/null
  if [ "$MODE" = rules ]; then for s in host guest; do grep -oE 'PROBE SEE .*' "$d/$s.log" | sort > "$d/$s.see"; done
  else for s in host guest; do grep -oE 'round [0-9]+ .*' "$d/$s.csv" > "$d/$s.see"; done
    # The two copies stop at slightly different moments, so compare the rounds both finished.
    n=$(( $(wc -l < "$d/host.see") < $(wc -l < "$d/guest.see") ? $(wc -l < "$d/host.see") : $(wc -l < "$d/guest.see") )); for s in host guest; do head -$n "$d/$s.see" > "$d/t"; mv "$d/t" "$d/$s.see"; done; fi
  local n=$(wc -l < "$d/host.see"); cmp -s "$d/host.see" "$d/guest.see" && [ $n -gt 0 ] && r=AGREE || r=DIFFER
  if [ "$MODE" = rules ]; then e=log; else e=csv; fi; local num="$(python3 "$HERE/compare_numbers.py" "$d/host.$e" "$d/guest.$e")"
  echo "$1: $r on $n events; $num; done host $(grep -c 'PROBE DONE' "$d/host.log") guest $(grep -c 'PROBE DONE' "$d/guest.log"); failed checks $(grep -c 'CHECK.*False' "$d/host.log"); errors $(cat "$d"/*.log | grep -cE '^[A-Za-z.]+Exception|^Error') $(grep -hoE '(BRAWL|STEPS) .*' "$d/guest.csv" 2>/dev/null | tr '\n' ' ') | host $(grep -hoE 'in range [0-9]+ missed [0-9]+|STEPS .*' "$d/host.csv" 2>/dev/null | tr '\n' ' ')"
}
one rtt0 0 0 0 1 & one rtt50 50 0 0 11 & one rtt100 100 0 0 21 & one rtt150 150 0 0 31 &
one rtt50_jit20 50 20 0 41 & one rtt100_jit30 100 30 0 51 & one rtt150_jit40 150 40 0 61 & one rtt100_jit30_loss5 100 30 5 71 & one rtt300 300 0 0 81 & one rtt300_jit30 300 30 0 91 & wait
