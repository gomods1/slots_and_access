#!/bin/sh
# Start a new run in the test game (already running) and go to its first turn. usage: fight.sh [more dev commands...]
cd "$(dirname "$0")/.."; python tools/dev.py --timeout ${T:-45} "gs ready 15" "speed 3" "new" "screen levels 10" "wait 600" "key enter" "screen equipment 8" "wait 300" "equip Coin,RustyDagger,WoodenShield" "key end" "key enter" "gs Spinning 12" "speed 1" "wait 100" "$@"
