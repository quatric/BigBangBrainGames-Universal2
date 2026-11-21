#!/bin/sh
# Copy the extracted Reaction assets and level files into the Unity project (git-ignored: original game content).
# Run tools/extract_textures.py and tools/extract_audio.py into extracted/react first (see NOTES.md).
set -e
cd "$(dirname "$0")/.."
P=BrainGames/Assets/Resources/Reaction
rm -rf $P BrainGames/Assets/StreamingAssets/reaction; mkdir -p $P/Textures $P/Audio BrainGames/Assets/StreamingAssets/reaction
for t in OK_Button SunTexture_1 Board_2 Wormhole drop_billboard Shockwave sol_norm sol_happy sol_badmove sol_blink; do cp extracted/react/textures/$t.png $P/Textures/; done
cp extracted/react/audio/*.ogg $P/Audio/
cp -R "game/Big Bang Brain Games/Big Bang Reaction.app/Contents/reaction/courses" BrainGames/Assets/StreamingAssets/reaction/
echo imported
