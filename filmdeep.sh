#!/bin/bash
# filmdeep.sh OUT [lang]: films the guided dive through The Deep (build first with ./unity.sh DeepAndCapture)
O="Build/trailer/$1"; rm -rf "$O"; mkdir -p "$O"; python calm.py --need 2 --limit ${T:-1500} Build/Capture/Emberfin.exe -screen-fullscreen 0 -popupwindow -screen-width 1920 -screen-height 1080 -playtest "$O" -mode filmdeep -lang ${2:-ar} -seed 4 -logFile "$O/log.txt" >/dev/null 2>&1
cat "$O/film.txt"; grep -E "Exception:|Error:" -A4 "$O/log.txt" | head; 
