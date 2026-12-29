#!/bin/bash
# headless Unity: ./build.sh Class.Method [extra args]
cd "$(dirname "$0")"; m=$1; shift; L=log_${m//./_}.txt
timeout ${LIMIT:-300} "/c/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe" -batchmode -projectPath "$(cygpath -w $PWD/UnityProject)" -executeMethod $m -logFile "$(cygpath -w $PWD/$L)" "$@"; echo "exit $?"
grep -E "error CS|\[Tripod\]|\[Demo\]" $L | awk '!s[$0]++' | cut -c1-600 | head -${LINES_MAX:-90}
