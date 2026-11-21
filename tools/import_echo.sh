#!/bin/sh
# Copy the extracted Echo assets into the Unity project (git-ignored: original game content).
# Run tools/extract_textures.py and tools/extract_audio.py into extracted/echo first (see NOTES.md).
set -e
cd "$(dirname "$0")/.."
P=BrainGames/Assets/Resources/Echo
rm -rf $P; mkdir -p $P/Textures $P/Audio
for t in Mars Jupiter Neptune Moon Fluffy_Sky OK_Button wiz_norm wiz_smile wiz_frown wiz_fear; do cp extracted/echo/textures/$t.png $P/Textures/; done
cp extracted/echo/audio/*.ogg $P/Audio/
echo imported
