#!/bin/bash
# usage: unity.sh Method [log]  -> prints compile errors, exceptions and result lines
L=Logs/${2:-run}.log; case $1 in Ios) BT="-buildTarget iOS";; Apk*|Aab) BT="-buildTarget Android";; Playtest|Desktop|Capture) BT="-buildTarget Win64";; esac; python calm.py --rest ${REST:-60} "C:/Program Files/Unity/Hub/Editor/6000.5.0f1-x86_64/Editor/Unity.exe" -job-worker-count 2 -batchmode -quit $BT -projectPath "$(cygpath -w "$PWD")" -executeMethod Lumivore.EditorTools.Builds.$1 -logFile "$L"; echo "exit $?"
grep -E "error CS|Shader error|Exception|\[Lumivore\]|rror:" "$L" | sort -u | head -${3:-40}
