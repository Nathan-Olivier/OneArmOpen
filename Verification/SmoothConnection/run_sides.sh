#!/bin/bash
# usage: run_sides.sh PLAYER.app OUTDIR PING [FIRSTSEED] [EXTRA OPTIONS]   Who wins random fights: five sets of random numbers, each played both ways round (about 50 s).
# Each ping has its own ports, so two pings can run at the same time. Extra options add 1000 to the ports.
# Options: -lagOldStamina, -lagHostDelay MS (the host gets the delays of a guest), -lagHealth N (health at the start, normally 45).
APP="$1/Contents/MacOS/One Arm Open"; OUT="$2"; HERE="$(cd "$(dirname "$0")" && pwd)"; mkdir -p "$OUT"
one(){ # name port extra-arguments
  local d="$OUT/$1" p=$2; shift 2; mkdir -p "$d"
  python3 "$HERE/lag_proxy.py" $((p+1)) $p $PING 0 0 58 "$d/net.json" & local px=$!
  "$APP" -batchmode -nographics -logFile "$d/host.log" -lagHost $p -lagBrawl "$@" -lagOut "$d/host.csv" >/dev/null 2>&1 & local h=$!
  "$APP" -batchmode -nographics -logFile "$d/guest.log" -lagJoin $((p+1)) -lagBrawl "$@" -lagOut "$d/guest.csv" >/dev/null 2>&1 & local g=$!
  ( sleep 60; kill $h $g 2>/dev/null ) >/dev/null 2>&1 & local w=$!
  wait $h $g; kill $px 2>/dev/null; pkill -P $w 2>/dev/null; kill $w 2>/dev/null
}
PING=$3; F=$((${4:-1}-1)); X="${*:5}"; B=$((9000+PING*2+${X:+1000}+0)); for k in 1 2 3 4 5; do one s$k $((B+k*4)) $X -lagSeed $((F+k)) & one s${k}swap $((B+k*4+2)) $X -lagSeed $((F+k)) -lagSwap & done; wait
echo "ping $3: rounds won by host $(cat "$OUT"/*/host.csv | grep -c 'winner 0'), by guest $(cat "$OUT"/*/host.csv | grep -c 'winner 1'), nobody $(cat "$OUT"/*/host.csv | grep -c 'winner -1')"
for s in host guest; do cat "$OUT"/*/$s.csv | grep -oE 'BRAWL frames [0-9]+ punches [0-9]+ in range [0-9]+ missed [0-9]+' | awk -v s=$s '{p+=$5;r+=$8;m+=$10} END {print s" clicks "p" in range "r" missed "m}'; done
