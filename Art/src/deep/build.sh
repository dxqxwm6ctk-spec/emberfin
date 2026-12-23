#!/bin/bash
# build.sh FILE.py:name,name ... : models assets in Blender, two at a time (6 GB of graphics memory)
L=../../preview/deep; mkdir -p $L
for a in "$@"; do f=${a%%:*}; n=${a#*:}; /e/blender.exe -b --factory-startup -P $f -- ${n//,/ } > $L/log_${n%%,*}.txt 2>&1 &
while [ $(jobs -rp | wc -l) -ge 2 ]; do wait -n; done; done; wait
for a in "$@"; do n=${a#*:}; grep -hE "EXPORT|Error|Out of memory|, line [0-9]+" $L/log_${n%%,*}.txt; done
