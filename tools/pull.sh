#!/bin/sh
# Copy the running test game's screenshots and dumps into shots/ and re/dumps/.
cd "$(dirname "$0")/.."; D="/c/Program Files (x86)/Steam/steamapps/common/Slots and Daggers/BepInEx/plugins/SlotsAndAccess"
mkdir -p shots re/dumps; mv "$D"/shot_*.png shots/ 2>/dev/null; mv "$D"/dump_*.txt re/dumps/ 2>/dev/null; true
