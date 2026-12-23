#!/bin/sh
# Build the dev version, deploy, restart the game; returns as soon as the first screen has been announced (the menu, or the comic of a new cycle).
cd "$(dirname "$0")/.."
D="/c/Program Files (x86)/Steam/steamapps/common/Slots and Daggers/BepInEx/plugins/SlotsAndAccess"; L="$D/SlotsAndAccess-speech.log"
powershell -NoProfile -ExecutionPolicy Bypass -File tools/kill.ps1 || exit 3
E=$(dotnet build SlotsAndAccess/SlotsAndAccess.csproj -c Debug -nologo -v quiet 2>&1 | grep -E "error" | sed 's/\[P:.*//' | sort -u); [ -n "$E" ] && { echo "$E"; exit 1; }
rm -f "$L" "$D/dev-cmd.txt" "$D/dev-done.txt"; powershell -NoProfile -ExecutionPolicy Bypass -File tools/launch.ps1
i=0; while [ $i -lt 150 ]; do n=$(grep -c " event: " "$L" 2>/dev/null); [ "${n:-0}" -ge 1 ] && { tail -1 "$L" | cut -c1-200; exit 0; }; sleep 0.2; i=$((i+1)); done; echo "no screen after 20 s"; tail -3 "$L"; exit 1
