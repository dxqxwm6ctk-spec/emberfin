#!/bin/bash
# usage: unity.sh Method [log]  -> prints compile errors, exceptions and result lines
L=Logs/${2:-run}.log; "/c/Program Files/Unity/Hub/Editor/6000.5.0f1-x86_64/Editor/Unity.exe" -batchmode -quit -projectPath "$(cygpath -w "$PWD")" -executeMethod Lumivore.EditorTools.Builds.$1 -logFile "$L"; echo "exit $?"
grep -E "error CS|Shader error|Exception|\[Lumivore\]|rror:" "$L" | sort -u | head -${3:-40}
