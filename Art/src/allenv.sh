B=/e/blender.exe; run(){ "$B" -b --factory-startup -P env.py -- "$@" > ../preview/log_$1.txt 2>&1; }
run reef_a reef_b reef_c reef_arch coral_branch coral_fan coral_table sponge anemone grass & run abyss_a abyss_b ribs vent lava_a lava_arch glowpoly ruin krock_a krock_b kelp_a kelp_b & run bed_reef bed_kelp bed_abyss bed_vent & wait
grep -hE "DONE|Error:" ../preview/log_{reef_a,abyss_a,bed_reef}.txt
