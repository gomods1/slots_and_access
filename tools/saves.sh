#!/bin/sh
# Keep the user's save apart from test games. The game must be closed. Library: ../../slots_and_access-saves
#   saves.sh test [NAME]  sets the user's files aside (user_live) and starts tests with library save NAME, or with no save at all
#   saves.sh back         stores the test files under a dated name and puts the user's files back, then verifies them
LIVE="$(cygpath "$USERPROFILE")/AppData/LocalLow/Friedemann/SlotsAndDaggers"; LIB="$(cd "$(dirname "$0")/../.." && pwd)/slots_and_access-saves"; U="$LIB/user_live"
n=0; while tasklist //FI "IMAGENAME eq Slots and Daggers.exe" | grep -qi "Slots and Daggers.exe"; do n=$((n+1)); [ $n -gt 10 ] && { echo "close the game first"; exit 1; }; sleep 0.3; done
case "$1" in
test) [ -e "$U" ] || { mkdir -p "$U" && cp -pr "$LIVE"/. "$U/" && diff -rq "$LIVE" "$U" || { echo "copy differs, nothing removed"; exit 1; }; }
  rm -rf "$LIVE/Save" "$LIVE/Progress" "$LIVE/settings.settings" "$LIVE/Analysis"
  [ -n "$2" ] && cp -pr "$LIB/$2"/. "$LIVE/"
  echo "test mode with ${2:-no save}; the user's files are in $U" ;;
back) [ -e "$U" ] || { echo "not in test mode"; exit 1; }
  T="$LIB/test_$(date +%Y-%m-%d_%H%M%S)"; mkdir -p "$T"; cp -pr "$LIVE"/. "$T/"
  rm -rf "$LIVE/Save" "$LIVE/Progress" "$LIVE/settings.settings" "$LIVE/Analysis"; cp -pr "$U"/. "$LIVE/"
  diff -rq "$U" "$LIVE" || { echo "not restored correctly; the files are still in $U"; exit 1; }
  mv "$U" "$LIB/user_$(date +%Y-%m-%d_%H%M%S)"; echo "the user's files are back and verified; test files in $T" ;;
*) echo "usage: saves.sh test [NAME] | back"; exit 1 ;;
esac
