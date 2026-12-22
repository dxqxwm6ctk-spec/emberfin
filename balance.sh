#!/bin/bash
# balance.sh [runs] [timeout] [seed]: nine headless players, one per sea
rm -rf Build/bal; for i in 0 1 2 3 4 5 6 7 8; do mkdir -p Build/bal/$i; timeout ${2:-300} Build/Playtest/Emberfin.exe -batchmode -nographics -playtest Build/bal/$i -mode balance -level $((i*12)) -to $((i*12+11)) -runs ${1:-2} -seed $((i+${3:-3})) -logFile Build/bal/$i/log.txt >/dev/null 2>&1 & done; wait; cat Build/bal/*/balance*.txt; grep -h "Exception" -A2 Build/bal/*/log.txt | sort | uniq -c | head
