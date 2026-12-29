#!/bin/bash
# usage: run_more.sh PLAYER.app OUTDIR [glove]   Rejoin, real online service, glove drawing (opens six small windows) and more random fights at 300 ms (about 60 s).
APP="$1/Contents/MacOS/One Arm Open"; OUT="$2"; HERE="$(cd "$(dirname "$0")" && pwd)"; mkdir -p "$OUT"
N="-batchmode -nographics"; W="-screen-fullscreen 0 -screen-width 480 -screen-height 300"
one(){ # name rtt jitter loss port guest-mode extra-arguments
  local d="$OUT/$1" n=$1 r=$2 j=$3 l=$4 p=$5 m=$6; shift 6; mkdir -p "$d"
  python3 "$HERE/lag_proxy.py" $((p+1)) $p $r $j $l 58 "$d/net.json" & local px=$!
  "$APP" ${HOST:-$N} -logFile "$d/host.log" -lagHost $p "$@" -lagOut "$d/host.csv" >/dev/null 2>&1 & local h=$!
  "$APP" $m -logFile "$d/guest.log" -lagJoin $((p+1)) "$@" -lagOut "$d/guest.csv" >/dev/null 2>&1 & local g=$!
  ( sleep 60; kill $h $g 2>/dev/null ) >/dev/null 2>&1 & local w=$!
  wait $h $g; kill $px 2>/dev/null; pkill -P $w 2>/dev/null; kill $w 2>/dev/null
  for s in host guest; do grep -hoE '(visit|relay|GLOVE|UNSEEN|BRAWL|round) .*' "$d/$s.csv" | sed "s/^/$n $s: /"; done
  case $n in glove*) python3 "$HERE/../ReadableFight/compare_hits.py" "$d/host.csv" "$d/guest.csv" | sed "s/^/$n hits on /";; esac
  case $n in glove*|brawl*) echo "$n $(python3 "$HERE/compare_numbers.py" "$d/host.csv" "$d/guest.csv")";; esac
  grep -hE '^[A-Za-z.]+Exception' "$d"/*.log | sort | uniq -c | head -2
}
code="$OUT/invite.txt"; [ -e "$code" ] && mv "$code" "$code.old"
[ "$3" = glove ] || { one rejoin 100 30 5 8601 "$N" -lagRejoin & one relay 0 0 0 8611 "$N" -lagBrawl -lagRelay "$code" & }
HOST="$W"
one glove100 100 0 0 8621 "$W" -lagBrawl & one glove150_jit30 150 30 2 8631 "$W" -lagBrawl & one glove300 300 0 0 8641 "$W" -lagBrawl & HOST=
[ "$3" = glove ] || for k in 1 2 3 4 5; do one brawl300_$k 300 $((k*4)) 0 $((8641+k*10)) "$N" -lagBrawl & done; wait
