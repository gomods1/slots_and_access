#!/bin/sh
# Wait until the speech log has a line matching the pattern. usage: wait_log.sh PATTERN [seconds]
L="/c/Program Files (x86)/Steam/steamapps/common/Slots and Daggers/BepInEx/plugins/SlotsAndAccess/SlotsAndAccess-speech.log"
i=0; while [ $i -lt $((${2:-50} * 2)) ]; do grep -q -E "$1" "$L" 2>/dev/null && { tail -${3:-6} "$L"; exit 0; }; sleep 0.5; i=$((i+1)); done; echo "TIMEOUT waiting for: $1"; tail -5 "$L"; exit 1
