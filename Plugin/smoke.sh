#!/bin/bash
# plays (RUN=2 for a second one beside it: other port, other places)
#  Test/TripodCheck.cs on a hidden server in a scratch COPY of U3DS (first argument or U3DS_COPY); the real server folder is only read
cd "$(dirname "$0")"; R=$PWD; N1=${RUN:-1}; V=TripodCheck$N1; S="${1:-$U3DS_COPY}"; case "$S" in ""|*steamapps*) echo "give the path of a scratch copy of U3DS"; exit 1;; esac; [ -f "$S/Unturned.exe" ] || { echo "no Unturned.exe in $S"; exit 1; }
T="$S/Servers/$V"; L="$R/server_log$N1.txt"; L2="$S/Logs/Server_$V.log"
[ -n "$NOBUILD" ] || ./build.sh test || exit 1; rm -rf "$T"; mkdir -p "$T/Bundles" "$T/Server" "$T/Rocket/Plugins"; printf 'Map PEI\nBind 127.0.0.1\nPort 27%s95\nMaxplayers 24\nMode Normal\nPerspective Both\nPvE\n' $N1 > "$T/Server/Commands.dat"; cp -r ../Mod/WarTripodPlugin "$T/Bundles/"; [ -n "$MODS" ] && { cp -r "$MODS"/. "$T/Bundles/"; cp "$R/asked.txt" "$T/"; };  cp Bin/WarTripod.dll Bin/TripodCheck.dll "$T/Rocket/Plugins/"; echo '{"Server":{"VAC_Secure":false,"BattlEye_Secure":false}}' > "$T/Config.txt"
rm -f "$L" "$L2"; cd "$S"; ./Unturned.exe -batchmode -nographics -logFile "$(cygpath -w "$L")" +LanServer/$V > "$R/server_out$N1.txt" 2>&1 < /dev/null & PID=$!
# stops only the server started above: at the result, when the plugin cannot even start, or at the limit
for ((i=0; i<${LIMIT:-240}; i++)); do sleep 1; kill -0 $PID 2>/dev/null || break; if grep -aqs "\[Check\] RESULT" "$L" "$L2"; then sleep 6; break; fi; n=$(grep -ac TypeInitializationException "$L" 2>/dev/null); [ "${n:-0}" -gt 20 ] && break; done
kill $PID 2>/dev/null; wait $PID 2>/dev/null; echo "server ran $i s"
cat "$L" "$L2" 2>/dev/null | grep -a "\[Check\]" | sed 's/.*\[Check\] //' | awk '!s[$0]++' | cut -c1-420; ls "$T/Rocket/Plugins/WarTripod" 2>/dev/null
cat "$L" "$L2" 2>/dev/null | grep -aiE "exception|error|tripod" | grep -v "\[Check\]\|search location\|asset bundle\|install folder" | sed 's/^\[[^]]*\] //' | sort | uniq -c | sort -rn | cut -c1-260 | head -${N:-20}
