#!/bin/bash
# pack the mod and play one test: ./quick.sh ai|pilot (NOPACK=1 skips packing)
cd "$(dirname "$0")"; [ -n "$NOPACK" ] || { LIMIT=280 ./build.sh TripodMod.Batch; grep -q "MOD OK" log_TripodMod_Batch.txt || exit 1; }
k=$1; [ $k = ai ] && m=Play || m=Pilot; rm -f renders/$k/*.jpg; LIMIT=230 ./build.sh TripodScene.$m > out_$k.txt 2>&1; uv run --no-project --with pillow python -I tools/sheet2.py $k 6; cat out_$k.txt
