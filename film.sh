#!/bin/bash
# film.sh SET: films trailer clips from the capture player, two at a time. g = 16:9 for Google Play, i = iPhone, p = iPad. Output: Build/trailer/SET_LEVEL
case $1 in g) W=1920; H=1080;; i) W=1920; H=886;; p) W=1600; H=1200;; esac; S=$1; shift
L=${*:-"3:7 14:9 27:4 41:8 52:3 63:3 75:6 86:4 99:5 111:2 146:8 183:21"}
for a in $L; do n=${a%:*}; O="Build/trailer/${S}_$n"; rm -rf "$O"; mkdir -p "$O"
timeout 150 Build/Capture/Emberfin.exe -screen-fullscreen 0 -popupwindow -screen-width $W -screen-height $H -playtest "$O" -mode clip -level $n -seed ${a#*:} -seconds $([ $n -lt 0 ] && echo 6 || echo 46) -logFile "$O/log.txt" >/dev/null 2>&1 &
while [ $(jobs -rp | wc -l) -ge 2 ]; do wait -n; done; done; wait; echo filmed
