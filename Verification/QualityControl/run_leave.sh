#!/bin/bash
# usage: run_leave.sh PLAYER.app OUTDIR   Needs a build with LeaveProbe.cs. About 30 s.
APP="$1/Contents/MacOS/One Arm Open"; OUT="$2"; mkdir -p "$OUT"
go(){ perl -e 'alarm 55; exec @ARGV' "$APP" -batchmode -nographics "$1" "$2" -logFile "$OUT/$3.log" >/dev/null 2>&1; }
go -leaveHost 9301 host & go -leaveJoin 9301 guest & go -leaveNobody 9391 nobody & wait
grep -hE '^LEAVE |^[A-Za-z.]+Exception' "$OUT"/host.log "$OUT"/guest.log "$OUT"/nobody.log
