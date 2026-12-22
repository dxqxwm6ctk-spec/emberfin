#!/bin/bash
# capture.sh: store-resolution gameplay from the watermark-free player (build it with ./unity.sh Capture). Sizes are doubled by -super 2.
cap(){ O="Build/store/$1"; W=$2; H=$3; shift 3; rm -rf "$O"; mkdir -p "$O"; timeout 60 Build/Capture/Emberfin.exe -screen-fullscreen 0 -screen-width $W -screen-height $H -super 2 -playtest "$O" -logFile "$O/log.txt" "$@" >/dev/null 2>&1; }
round(){ p=$1; W=$2; H=$3; (cap ${p}_menus $W $H -mode menus & cap ${p}_04 $W $H -level 3 -seconds 30 -every 1.7 -seed 5 & cap ${p}_09 $W $H -level 14 -seconds 38 -every 2 -seed 9 & wait); (cap ${p}_16 $W $H -level 63 -seconds 40 -every 2 -seed 3 & cap ${p}_21 $W $H -level 86 -seconds 40 -every 2 -seed 4 & cap ${p}_06 $W $H -level 5 -seconds 36 -every 2 -seed 6 & wait); (cap ${p}_dusk $W $H -level 26 -seconds 34 -every 1.7 -seed 5 & cap ${p}_city $W $H -level 41 -seconds 34 -every 1.7 -seed 8 & wait); }
case $1 in iphone) round i 1434 660;; ipad) round p 1376 1032;; play) round g 960 540;; esac
