#!/bin/sh
# Copy the extracted Sudoku assets into the Unity project (all git-ignored: original game content).
# Run tools/extract_textures.py and tools/extract_audio.py first (see NOTES.md).
set -e
cd "$(dirname "$0")/.."
P=BrainGames/Assets
mkdir -p $P/Resources/Sudoku/Textures $P/Resources/Sudoku/Audio $P/StreamingAssets/puzzles
cp extracted/sudoku/textures/*.png $P/Resources/Sudoku/Textures/
cp extracted/sudoku/audio/*.ogg $P/Resources/Sudoku/Audio/
cp "game/Big Bang Brain Games/Big Bang Sudoku.app/Contents/puzzles/"*.csv $P/StreamingAssets/puzzles/
# the game reads the legacy Input class: use both input systems
sed -i '' 's/activeInputHandler: 1/activeInputHandler: 2/' BrainGames/ProjectSettings/ProjectSettings.asset
echo imported
