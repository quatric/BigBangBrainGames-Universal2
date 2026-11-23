# Big Bang Brain Games: port notes

Sources (all identical content, Freeverse, Feb 2007):
- ~/Downloads/Big_Bang_Brain_Games.zip -> BigBangBrainGames.dmg (used)
- ~/Downloads/Minerva_Myrient/Redump/Apple - Macintosh/Big Bang Brain Games (USA).zip (retail CD, same six apps)

Extracted to `game/Big Bang Brain Games/` (gitignore it): Echo, Fallacy, NovaSweeper,
Reaction, Remembrance, Sudoku.

## What they are
- Unity 1.x standalone players (i386 + ppc), bundled Mono 1.2 (JIT), UnityEngine.dll.
  The JIT rules out lifting the player like the Board Games port.
- Per app, `Contents/Data`: `Assembly - CSharp.dll` (358,912 bytes, holds the
  scripts of ALL six games: EchoManager, FallacyManager, NovaSweeperBoard,
  ReactionManager, ...), first-pass + UnityScript dlls (tiny), `level0`
  (scene), `mainData`, `sharedassets.assets` (38-53 MB: textures, meshes, audio).
- Five apps share an identical Assembly - CSharp.dll (md5 7a693cf3...); Echo's differs
  (d12b5195...).

## Route chosen: rebuild from the assemblies
1. Decompile Assembly - CSharp.dll to C# (ilspycmd) or read IL with `monodis`
   (mono and monodis are installed at /opt/homebrew/bin).
2. Parse level0 / sharedassets.assets (Unity 1.x serialized files) for scenes,
   meshes, textures, sounds.
3. Reimplement each game's logic and scenes in a modern engine, Universal 2.

Decided: engine is Unity; ilspycmd installed (see Progress).

## Progress
- ilspycmd 11.2 installed in tools/ilspy (needs DOTNET_ROOT=<brew dotnet libexec>
  and DOTNET_ROLL_FORWARD=Major, since it targets .NET 10 and only 11 is installed).
- Decompiled to decompiled/shared (Sudoku, Fallacy, NovaSweeper, Reaction, Remembrance:
  identical) and decompiled/echo (7 lines different): ~34.7k lines of C#, 177 types.
  Per-game classes: EchoManager/EchoGame, FallacyManager/FallacyData, NovaSweeperBoard/Maker/
  Manager, ReactionManager/LevelManager/Ball/Mirror/Wormhole, RemembranceManager/Card,
  SudokuBoard/Manager. Shared: BrainManager, HighscoreManager, ScoreManager, StateManager,
  ... plus many Unity 1.x effect/GUI helpers (GUITexture/GUIText based).
- Coroutines are expanded into compiler state machines (<Start>__94 etc.), so the
  decompiled C# needs hand cleanup.
- Unity is NOT installed on this machine (no editor, no Hub). Needs the editor (a
  multi-GB download plus a licence sign-in) before anything can be built or opened.

## Next
1. Install Unity (user decision).
2. Parse level0/sharedassets.assets (Unity 1.x format) for scenes, meshes, textures, audio.
3. Port the decompiled scripts to the current Unity API (GUITexture/GUIText/legacy
   animation and particles are gone).

## Asset format (first look)
- level0, mainData, sharedassets.assets are Unity serialized files, big-endian, format
  version 5 (word at offset 8) followed by an object table (id, offset, class id).
  UnityPy support for version 5 is unverified; a small custom reader may be needed.
- level0 embeds a table of demo/licence serial keys plus "Remaining in Demo" and
  "Thank You!" strings: the port should drop the demo/licence screens.

## Unity set up (done)
- Unity Hub 4.0.1 (brew cask, /Volumes/SSD/larsen/Applications) cannot install editors;
  the standalone Unity CLI 1.0.1 is at /Volumes/SSD/larsen/UnityCLI/bin/unity
  (installer: unity.com/install.sh with UNITY_CLI_HOME and SHELL=/bin/sh to skip rc edits).
- Editor 6000.3.29f1 (arm64) in /Volumes/SSD/larsen/UnityEditors (install path set there).
- Terms accepted and Personal licence activated by the user.
- Project: BrainGames/ (3D URP template, created with --no-cloud).
- Disk: the SSD is nearly full (about 6 GB free). BrainGames/Library is regenerable
  (`unity projects clean`).

## Sudoku port progress
- Data files are *typeless* serialized objects (no type tree, no field names): object
  names are big-endian length-prefixed, 4-byte padded strings; textures, meshes,
  materials and MonoBehaviour field values need per-class layouts reverse engineered
  (Unity 1.x). sharedassets.assets starts with a header (metadata size, file size,
  version 5, 0) and a class table, then objects.
- Object names found in Sudoku's sharedassets.assets: ~1,200 candidates (textures like
  "Checkbox Checked", "Numbers", "Big Bang Logo"; materials; scripts such as
  SudokuManager/SudokuUIManager; sounds such as sol_angrytalk1..3, crowd_aww1).
- tools/extract_audio.py: extracts the 96 Ogg Vorbis streams (44.1 kHz) by scanning for
  stream markers. Output in extracted/sudoku/audio (git-ignored, 28 MB). Unity 6 imports .ogg.
- Still to do: textures, meshes, materials, the scene (level0) and script field values.

## Sudoku: playable (Unity 6, macOS arm64)
Rebuild from scratch:
1. python3 tools/extract_textures.py "<Sudoku.app>/Contents/Data/sharedassets.assets" extracted/sudoku/textures
2. python3 tools/extract_audio.py    "<Sudoku.app>/Contents/Data/sharedassets.assets" extracted/sudoku/audio
3. sh tools/import_sudoku.sh      (copies assets + puzzles into BrainGames/, sets both input systems)
4. Unity -batchmode -nographics -projectPath BrainGames -executeMethod BigBangBrain.SudokuBuilder.Build
   (editor: /Volumes/SSD/larsen/UnityEditors/6000.3.29f1/Unity.app/Contents/MacOS/Unity; BUILD_OUT sets the output
   folder, default ../build) -> build/Big Bang Sudoku.app
Tests: tools/test/SudokuTest (dotnet run, PUZZLE_ROOT=BrainGames/Assets/StreamingAssets): 38 logic checks of SudokuBoard.
Test hook: SUDOKU_SHOT=<prefix> [SUDOKU_AUTOPLAY=1] runs the player, takes screenshots and solves the puzzle by itself.

What is in: the original board logic (ported unchanged apart from paths): 4 difficulty levels with the original 50k puzzles,
pencil marks, undo/redo history, hints (+5:00), wrong moves (+10:00), the original score formula, save/continue, best score.
Original art (board, numerals, Sol and his expressions, buttons), original music and Sol's voice lines.
What is not: the 3D space scene (asteroid, sun, lightning, fireworks), the options/highscore dialogs, Brain Usage meter,
and the splash and title screens. The scene and mesh data of level0 are still unparsed. The player is Universal 2 (x86_64 + arm64); both slices ran the self-play test to a solved puzzle (x86_64 under Rosetta).
Score difficulty modifier (base per level + extras for options off) is my reconstruction, not the original dialog's values.

## NovaSweeper: playable (Unity 6, Universal 2)
Rebuild: extract textures and audio from `Big Bang NovaSweeper.app/Contents/Data/sharedassets.assets` into extracted/nova/{textures,audio}
(same two scripts as Sudoku), `sh tools/import_nova.sh`, then
`BUILD_OUT=$PWD/build Unity -batchmode -nographics -projectPath BrainGames -executeMethod BigBangBrain.GameBuilder.BuildNovaSweeper`.
The builder moves the other games' Resources aside (`BrainGames/Shelf~`) so each player only ships its own assets.
Tests: `tools/test/NovaTest` (24 logic checks). Self-play: `NOVA_SHOT=<prefix> NOVA_AUTOPLAY=win|lose` (arm64 win+lose, x86_64 win verified).
In: the original rules (first click and its neighbours are safe, flood fill, flag/question/cycle, win by clearing or by flagging every nova, original score formulas,
9x9/10, 14x14/30, 20x20/85), original tile atlas (Box_Font), nebula backdrops, Luna and her voice lines, music.
Differences: the original's question-mark counter was inconsistent between click paths, here a plain count is used. Out: the 3D moon/mountain scene, options dialog, brain-usage meter, splash screens.

## Remembrance: playable (Unity 6, Universal 2)
Same pipeline: extract into extracted/rem, `sh tools/import_remembrance.sh`, build with `-executeMethod BigBangBrain.GameBuilder.BuildRemembrance`.
Tests: `tools/test/RemTest` (15 checks). Self-play: `REM_SHOT=<prefix> REM_AUTOPLAY=1` (mismatch then solve; won on arm64 and x86_64).
In: the original rules (4x4 = 8 pairs, 6x6 = 18 pairs picked from the 22 card faces, mismatch counter, 0.85 s before a wrong pair turns back, original score formulas), original card art, Luna, sounds.
Reconstructed: the opening peek length (3 s / 5 s), the nebula backdrop. Out: the 3D scene, particle effects, dialogs.

## Echo: playable (Unity 6, Universal 2)
Same pipeline: extract into extracted/echo, `sh tools/import_echo.sh`, build with `-executeMethod BigBangBrain.GameBuilder.BuildEcho`.
Tests: `tools/test/EchoTest` (26 checks). Self-play: `ECHO_SHOT=<prefix> ECHO_AUTOPLAY=1 ECHO_FAST=0.15` (plays 6 mini-games and the finale, fails one on purpose; finished on arm64 and x86_64).
In: EchoGame's round structure (normal / mix-em / reversal rounds, starting notes, notes to add, second note differs), the skill system (streak bonuses, floor 1), note score 100 x round weight x skill,
six mini-games then a finale, four planets (the maps are wrapped onto spheres in code) with the original beeps, Wisdom and her voice lines.
Reconstructed: the per-level formulas (GameDescription presets in EchoLogic.cs): they are serialized in level0, which is not decoded. Out: day/night scene, fireworks, dialogs.

## Fallacy: playable (Unity 6, Universal 2)
Same pipeline plus the quiz data: extract into extracted/fal, `sh tools/import_fallacy.sh` (also copies the original `fallacy/*.xml` into StreamingAssets),
build with `-executeMethod BigBangBrain.GameBuilder.BuildFallacy`. Every builder now moves the other games' Resources and StreamingAssets aside (all five builds, Sudoku included).
Tests: `tools/test/FallacyTest` (8 checks, set FALLACY_ROOT to the XML folder). Self-play: `FAL_SHOT=<prefix> FAL_AUTOPLAY=1` (finished on arm64 and x86_64).
In: the original data and rules: 20 quizzes of 8 questions, 9 fallacies with their descriptions (the guide), 27 silly questions, one silly question at a random position (worth nothing),
4 choices with the right one in a random slot, +10,000 per right answer, verdict above 70 percent / above 30 percent, Wisdom and her voice lines, the whale on the silly question.
Out: the 3D scene, the fireworks and night fade, dialogs, the brain-usage meter.

## Reaction: playable (Unity 6, Universal 2)
Same pipeline plus the course files: extract into extracted/react, `sh tools/import_reaction.sh` (copies the original `reaction/courses` into StreamingAssets),
build with `-executeMethod BigBangBrain.GameBuilder.BuildReaction`. Tests: `tools/test/ReactionTest` (10 checks, set REACTION_ROOT to the courses folder).
Self-play: `REACTION_SHOT=<prefix> REACTION_AUTOPLAY=1 REACTION_FAST=0.3` solves the tutorial course with a breadth-first solver (45 shots against a par of 76; arm64 and x86_64).
In: all 16 courses / 144 levels (8x8 text files, two characters per cell), the original piece scripts (balls 1-4 grow per hit and burst into four drops, arrows, mirror, diagonal mirrors,
antiparticles, exploders, wormholes), shots / par / eagle-birdie scoring and the original course score formula, retry costs one shot, Sol and his tutorial voice lines.
Reconstructed (the scene that defines them is not decoded): cell tokens (b antiparticle, d/u/l/r arrows, m mirror, mR '/' and mL '\' diagonals, e exploder, wN wormhole), the ball chain (size 4 bursts on the next hit),
drops flying one cell per tick and vanishing at the board edge. With these rules the shortest solution is always at or under the level's par.
Course 12, level 6 has three w0 wormhole cells in the original data (the first other one found is used). Out: 3D scene, particles, dialogs, brain-usage meter.

## Status
All six Big Bang Brain Games run as Unity 6 players (Universal 2: arm64 + x86_64): Sudoku, NovaSweeper, Remembrance, Echo, Fallacy, Reaction in `build/`.
Each one was played by a scripted self-play run on both architectures; none was hand-played. The 3D scenes (level0) and mesh data are still unparsed in every game.

## 3D scenes (all six games)
The serialized files are fully typed after all: the last `metadata size` bytes hold type trees (node = type, name, size, index, isArray, version, flags, child count, as big-endian i32) and the
object table (20-byte records: id, offset, size, type id, class id, script index). `tools/unity1.py` reads both files with those trees and parses every object exactly (checked against each object's size).
`tools/export_scene.py <Data> <out>` turns level0 + sharedassets into scene.json (hierarchy, camera, lights, renderers), mesh JSON and texture PNGs; `tools/import_scenes.sh` copies them into each game's Resources;
`SceneImport.cs` rebuilds the scene at run time (unlit/simple-lit URP materials from `Resources/Common`, made by the builder). Build order: extract, import_<game>.sh, export_scene.py, import_scenes.sh, build.
In: scenery meshes with their textures, camera and lights: Nova's moon, nebula and mountains, Echo's planets on columns above the water, Fallacy's stone slabs, Reaction's asteroids, Sudoku's asteroids, Remembrance's moon and mountains.
Particles and motion (added later): the exporter also writes each ellipsoid emitter, particle animator and particle renderer, plus the scenery scripts ConstantRotation, RandomRotationAtStart and Jitter. `SceneImport` turns emitters into ParticleSystems (rate, lifetime, size, ellipsoid shape, velocity, force, damping, colour gradient; materials `Common/ParticleAlpha|ParticleAdd`) and `SceneMotion` does the spinning and jitter.
The animation clips in level0 only move the 3D characters (peek-ins), so they stay out; scenery has no clips.
Not in: GUI planes and the 3D characters (the 2D UI draws those), lightning bolts, particle emitters that start switched off (script-triggered), the custom shaders (mapped to lit / alpha / additive by name), reflective water, per-game scripts that move scenery.
The camera angle is the original's, so the 2D board overlays the scene rather than sitting in it.

## Hidden visitors (the "3D characters")
There are no skinned or rigged character models in any of the six games: the characters (Sol, Athena and the others) are 2D sprite animations, already ported. The 3D things that behave like characters are two easter eggs from the shared scripts:
the pet duck (script `Petri`: a GUITexture that peeks in along one of three position clips, first after 100-1000 s, then every 600-1000 s, or when "petri" is typed) and the shark fin (script `Shark`, Echo and Fallacy only: a fin mesh that crosses the water at about 20 units a second,
after 100-1000 s then every 200-500 s, or when "sharkysnark" is typed, at most 10 at once). `export_scene.py` writes both into `extras` of scene.json, `SceneExtras.cs` plays them. Test hook: `BBB_EXTRAS=petri|shark` shows one at start.
Duck: a random one of its six quacks plays after the clip's delay (2 s). Shark fin: the whale call on each spawn. Character reactions: the originals' `Custom/Cookie|Taco|Flower|Duck1..5` SpriteAnimations (frame clips, voice line and speech text per step; `SpriteAnimation`/`SpriteClip` live in `Assembly - CSharp - first pass.dll`) are exported into `extras.reactions/rclips` and played by `SceneExtras.Act` on the game's character picture and speech text (`SceneExtras.Attach` in each game; NovaSweeper has no character, so nothing plays there). The duck triggers one of its `customAnimations` with its quack, the cookie/flower/taco trigger theirs when they appear. Test hook: `BBB_EXTRAS=act:<Name>`. Shark: typing "sharkysnark" plays the whale call and sends a fin; with ten fins already out it plays a cheer instead (the original plays the whale only for the cheat, not for the timed fins).

## Food props (corner easter eggs)
Each game has four hidden hover spots (HoverOverButton, radius 0.08 of the screen height, 0.5 s): upper left = cookie, lower right = donut, lower left = taco, upper right = flower. `export_scene.py` writes them into `extras.eggs` (corner, prefab hierarchy, spawn / goal / parent nodes by id);
`SceneExtras.cs` plays them. Cookie: usable 10 s after start, flies from its spawn to its goal in 2 s and spins, hovering again drops it (5 s pause in between). Taco and flower: grow (0.5 s) on the spawn point, parented to the scenery, hover again shrinks them away.
Donut: flies off at 100 units a second, once at a time. Test hook: `BBB_EXTRAS=egg:cookie|flower|donut`. Sounds (exported by `export_scene.py` into `Scene/snd_<name>.ogg`, played by `SceneExtras.Say`): cookie = woosh in / woosh out, flower and taco = dialog pop / down, donut = its jingle. Click the cookie and it spins faster (+25 degrees/s ramped over 4 s, then back; clicks stack; the click sound plays at most 3 at once; `ConstantRotationIncreaseOnClick`; the hit test is the cookie's screen-space bounds). Test hook: `BBB_CLICK=1` with `BBB_EXTRAS=egg:cookie` clicks three times. Collision hand-off: the cookie has a trigger sphere; the first scene collider it touches (box, sphere or mesh colliders are exported per node; Reaction: Asteroid 1) is flung to the "collided goal" over about a second with a boink, and flies back four seconds after the cookie is dropped (`CookieHandler`). Test hooks: `BBB_DROP=1` drops it after 6 s. Nothing from the egg scripts is left unported.

## Score book and Brain Usage (all six games)
`BrainStats.cs` (Common) ports the original's `HighscoreManager` and `BrainManager`: every finished game adds its score and date to a list of the last 20 and a bonus to the shared "Brain Usage" percentage (PlayerPrefs `BrainUsage`, starts at 1). Bonus formulas are the originals: Sudoku clamp(score x 1e-5, 0.1, 0.15); Echo clamp((score/50000)^0.8, 0.1, 0.15); NovaSweeper win clamp((score/100000)^0.8, 0.1, 0.15) and a flat 0.01 for a loss (a loss is scored by how much was cleared); Reaction clamp((score/150000)^0.8, 0.1, 2); Remembrance clamp((score/50000)^0.8, 0.1, 1.5); Fallacy 5 for the first perfect run of a quiz, otherwise 1e-5.
`BrainOverlay` shows "Brain Usage: N%" (with the last bonus for ten seconds) at the bottom left and a Scores button that lists the best score and the last 20. Not ported: the original's dialog art, the .Mac publish page, splash and title screens.

## Fireworks and the night fade (win celebration)

`export_scene.py` exports the `FireworksShooter` (guns node, burst/fire delays, whistle) and every rocket and burst prefab it can reach (`extras.fw.lib`) with the scripts that matter: InitialVelocity, InstantiateSetOfRandomAfterDelay, DestroyAfterDelay, RandomRotationAtStart, StopEmittingParticleAfterDelay, UnparentAtStart, EmitRingOfExpandingParticles and the prefab's AudioSource. The firework sounds are raw 16-bit PCM in the original, so they are written out as WAV (`snd_*.wav`; `import_scenes.sh` copies both kinds).
`Fireworks.cs`: `Fireworks.Celebrate()` (win: guns open 1-1.5 s later), `Fireworks.Set(true/false)`, `FwPart` (the per-node scripts above). Rockets have no gravity and fly straight up at 150 u/s +-40%; bursts spawn where the rocket is. Sounds play flat (the original rolloff is tiny), at 0.6 of their volume so a ten-burst finale does not clip.
Echo and Fallacy also fade the two sky lights to the night colours over 5 s on the last question and back to day in 1 s on the next game (`NightFade`); the others only get fireworks. Fireworks stop when a new game starts.
Test hooks: `BBB_EXTRAS=fireworks` (guns on after 1 s, night after 3 s), `FW_SHOT=<prefix>` (12 screenshots from 3 s). `FWSPAWN`/`FWSOUND` log lines with `BBB_EXTRAS` set.
Not checked: Sudoku, Remembrance, Fallacy win paths by hand (built only; NovaSweeper, Reaction win paths and Echo's hook were run), x86_64.

## Lightning bolts (Reaction, Sudoku)

`extras.bolts` (emitter node, target node, zigs, speed, scale) from the original `LightningBolt`. `LightningBolt.cs` keeps `zigs` glow particles on a jittered line from the emitter to the target (Mathf.PerlinNoise stands in for the original Perlin class). `LightningBolt.Pulse("Asteroid Lightning Emitter", 0.6f)` runs at the start of a Reaction course and a Sudoku game, as in the original. Not ported: the two glow lights at the bolt's ends, the asteroid that the bolt cracks open, and Sudoku's hint bolt (the board here is UI, so there is no 3D cell position to aim at).
Test hook: `BBB_EXTRAS=bolt` with `BOLT_SHOT=<prefix>`. Seen in Reaction and Sudoku; arm64 only.
