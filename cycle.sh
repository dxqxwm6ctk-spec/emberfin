#!/bin/bash
# cycle.sh [setup]: rebuild content when asked, then build the playtest player
M=Playtest; [ "$1" = setup ] && M=SetupAndPlaytest; ./unity.sh $M build 12
