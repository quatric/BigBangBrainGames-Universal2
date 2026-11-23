#!/bin/sh
# Copy each game's exported 3D scene (tools/export_scene.py -> extracted/scene/<App>) into its Resources folder.
set -e
cd "$(dirname "$0")/.."
for pair in Sudoku:Sudoku NovaSweeper:Nova Remembrance:Remembrance Echo:Echo Fallacy:Fallacy Reaction:Reaction; do
  app=${pair%%:*}; res=${pair##*:}
  src=extracted/scene/$app; dst=BrainGames/Assets/Resources/$res/Scene
  [ -d "$src" ] || continue
  rm -rf "$dst"; mkdir -p "$dst"
  cp "$src/scene.json" "$dst/scene.json"
  for f in "$src"/meshes/*.json; do cp "$f" "$dst/mesh_$(basename "$f")"; done
  for f in "$src"/textures/*.png; do cp "$f" "$dst/tex_$(basename "$f")"; done
  for f in "$src"/audio/*.ogg "$src"/audio/*.wav; do [ -f "$f" ] && cp "$f" "$dst/snd_$(basename "$f")"; done
done
echo imported scenes
