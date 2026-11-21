#!/bin/sh
# Copy the extracted NovaSweeper assets into the Unity project (git-ignored: original game content).
# Run tools/extract_textures.py and tools/extract_audio.py into extracted/nova first (see NOTES.md).
set -e
cd "$(dirname "$0")/.."
P=BrainGames/Assets/Resources/Nova
rm -rf $P; mkdir -p $P/Textures $P/Audio
for t in Box_Font Moon Round_Button OK_Button Flag Question Nova_Sweeper_Backing Stars_Blue Big_Bang_Logo \
         luna_norm luna_smile luna_shock1 luna_shock2 luna_frown luna_blink luna_talk1 luna_toss8 luna_angrytalk1 luna_lean3sleep; do
  cp extracted/nova/textures/$t.png $P/Textures/
done
cp extracted/nova/textures/*_-_*.png $P/Textures/     # the twelve nebula and galaxy backdrops
cp extracted/nova/audio/*.ogg $P/Audio/
echo imported
