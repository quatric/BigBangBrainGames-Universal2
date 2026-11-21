#!/bin/sh
# Copy the extracted Remembrance assets into the Unity project (git-ignored: original game content).
# Run tools/extract_textures.py and tools/extract_audio.py into extracted/rem first (see NOTES.md).
set -e
cd "$(dirname "$0")/.."
P=BrainGames/Assets/Resources/Remembrance
rm -rf $P; mkdir -p $P/Textures $P/Audio
for t in Card_Backing Moon OK_Button Stars_Blue Remembrance_Backing luna_norm luna_smile luna_shock1 luna_frown; do cp extracted/rem/textures/$t.png $P/Textures/; done
cp extracted/rem/textures/mc_*.png $P/Textures/     # the 22 card faces
cp extracted/rem/audio/*.ogg $P/Audio/
echo imported
