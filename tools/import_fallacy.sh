#!/bin/sh
# Copy the Fallacy assets and quiz data into the Unity project (git-ignored: original game content).
# Run tools/extract_textures.py and tools/extract_audio.py into extracted/fal first (see NOTES.md).
set -e
cd "$(dirname "$0")/.."
P=BrainGames/Assets/Resources/Fallacy
rm -rf $P; mkdir -p $P/Textures $P/Audio BrainGames/Assets/StreamingAssets/fallacy
for t in OK_Button Fluffy_Sky whale_screwyquestion Q1 wiz_norm wiz_smile wiz_frown; do cp extracted/fal/textures/$t.png $P/Textures/; done
cp extracted/fal/audio/*.ogg $P/Audio/
cp "game/Big Bang Brain Games/Big Bang Fallacy.app/Contents/fallacy/"* BrainGames/Assets/StreamingAssets/fallacy/
echo imported
