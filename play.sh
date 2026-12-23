#!/bin/bash
# play.sh OUT [args]: runs the bot in a small window and waits
O="Build/shots/$1"; shift; rm -rf "$O"; mkdir -p "$O"; python calm.py --rest ${REST:-45} --need 1.5 --limit ${T:-130} Build/Playtest/Emberfin.exe -screen-fullscreen 0 -screen-width ${W:-1600} -screen-height ${H:-740} -playtest "$O" -logFile "$O/log.txt" "$@" >"$O/calm.txt" 2>&1; cat "$O/calm.txt"; cat "$O"/L*.txt 2>/dev/null; grep -E "Exception:|Error:" -A4 "$O/log.txt" | head -20 | cut -c1-200
