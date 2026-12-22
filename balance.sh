#!/bin/bash
# balance.sh [runs]: four headless players share the 24 dives
rm -rf Build/bal; for i in 0 1 2 3; do mkdir -p Build/bal/$i; timeout ${2:-75} Build/Playtest/Emberfin.exe -batchmode -nographics -playtest Build/bal/$i -mode balance -level $((i*6)) -to $((i*6+5)) -runs ${1:-2} -seed $((i+${3:-3})) -logFile Build/bal/$i/log.txt >/dev/null 2>&1 & done; wait; cat Build/bal/*/balance*.txt; grep -h "Exception" -A2 Build/bal/*/log.txt | sort | uniq -c | head
