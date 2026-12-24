# High Strung

[![Tests](https://github.com/Marc-Dvci/high-strung/actions/workflows/tests.yml/badge.svg)](https://github.com/Marc-Dvci/high-strung/actions/workflows/tests.yml)
![248 tests](https://img.shields.io/badge/tests-248-d9371c)
![Core coverage](https://img.shields.io/badge/physics%20coverage-100%25%20of%20lines-dca045)
![Unity](https://img.shields.io/badge/Unity-6000.3%20LTS-16294f)
![PICO XR SDK](https://img.shields.io/badge/PICO%20XR%20SDK-6.3.2-16294f)
[![Licence](https://img.shields.io/badge/licence-Apache%202.0-8a94a8)](LICENSE)

![A dark living room in the PICO emulator. Three glowing lamps hang from its ceiling on brass springs and red cords, each above or below a brass ring, and their light falls on the floor](docs/hero.png)

**High Strung is a mixed-reality puzzle that hangs from your own ceiling: raise the lamp, and the only thing you can do is cut.**

I wanted a game where the right move looks like the one that will break everything.

[Run it](#run-it) · [See it work](#see-it-work) · [How it works](#how-it-works) · [How PICO is used](#how-pico-is-used) · [For judges](#for-judges) · [Evidence](#evidence) · [Built with an agent](docs/agent.md)

| | |
|---|---|
| Install | [`high-strung-1.0.0.apk`](https://github.com/Marc-Dvci/high-strung/releases/tag/v1.0.0), for PICO OS 6 and the PICO emulator |
| Contest | PICO Space Program, Unity track. Also Best Use of Agentic Workflow |
| Built with | Unity 6000.3 LTS, PICO XR SDK 6.3.2, Claude Code with the PICO CLI |
| In the PICO emulator | All 24 levels played to the end by a script that clicks the cords, at about 60 frames a second |

## Run it

```
pico-cli emulator start
pico-cli emulator config set background livingroom_day
adb install -r -g high-strung-1.0.0.apk
adb shell am start -n io.github.marcdvci.highstrung/com.unity3d.player.UnityPlayerActivity
```

1. The room goes dark and a lamp comes down from the ceiling.
2. **Press a cord** to hear it. A tight one rings, a loose one knocks.
3. **Keep pressing** to cut it. In the first level, cut the short cord between the two springs.
4. The lamp goes up into its ring, and the room lights up.

A controller, a mouse click in the emulator, or a pinch all do the same thing.

## See it work

**Cut the cord that holds everything together, and the lamp goes up.**

![In the dark living room, scissors close on the short red cord between two springs; the lamp jumps into the brass ring and the whole room lights up](docs/first-cut.webp)

**Three lamps, three cuts, and springs that feed more than one of them.**

![Three lamps hang from a web of springs and cords; one cord after another is cut and each lamp rises into its ring](docs/three-lamps.webp)

**Every lamp you raise stays in your room.** Called down, they are the level menu.

![Twenty-four small numbered lamps come down from under the ceiling and hang in rows in front of the player, some lit and some dark](docs/lamps.webp)

## How it works

You start with a dark room and one lamp, hanging too low. Beside it is the brass ring it belongs in. You can press a
cord or a spring to hear it, you can cut it, and that is all. Everybody expects a cut to drop the lamp, and most of them do.

The first level is a machine that Joel Cohen and Paul Horowitz described in [Nature in 1991](https://www.nature.com/articles/352699a0). Two
springs hang one after the other, so each of them carries the whole lamp. Cut the cord between them, and two cords that hung loose go tight: now
the springs hang side by side, each carries half, both shrink, and the lamp rises 30 cm.

From there the levels add cords that look important and aren't, springs that have to go, then a second cut, then a second and a third lamp on the same ropes. Since a
tight cord rings and a loose one knocks, you can find out what carries the weight before you touch the scissors.

![How a click becomes light on the wall: PICO's scan gives the surfaces, the rig hangs from the measured ceiling, the physics moves it, and the lamps clear the dark from the real room](docs/architecture.png)

Every link only pulls, so a rig has exactly one place where it can come to rest. That makes a puzzle something that can be checked for good: for
each of the 24 levels and the 364 nightly lamps, a checker tries every possible cut and finds one answer.
[Why the lamp goes up, and how every puzzle is checked](docs/physics.md).

## How PICO is used

| Feature | What it does here | Code |
|---|---|---|
| Spatial mesh | The surfaces of the room catch the lamplight, and an upright line through them finds the ceiling above every hook and wire, and the floor, bed or table under every lamp | [`RoomScan.cs`](Assets/HighStrung/App/RoomScan.cs) |
| Head pose | The rig hangs in the clearest spot in front of you, never behind a wall. Turn away or walk off, and a sign offers to hang it where you look | [`Game.cs`](Assets/HighStrung/App/Game.cs) |
| Plane detection, with labels | Stands in for the mesh where a headset has only planes, ceiling included | [`RoomScan.cs`](Assets/HighStrung/App/RoomScan.cs) |
| Video see-through | The real room is the stage. The game darkens it, and wherever a lamp shines the dark goes away | [`RoomLight.shader`](Assets/HighStrung/Shaders/RoomLight.shader) |
| Controllers and hand tracking | One pointer for a trigger, a hand ray, or look and pinch | [`Pointer.cs`](Assets/HighStrung/App/Pointer.cs) |
| Haptics | The tighter the cord, the stronger and longer it buzzes | [`Game.cs`](Assets/HighStrung/App/Game.cs) |
| Spatial sound | Each note comes from the cord that made it | [`Sound.cs`](Assets/HighStrung/App/Sound.cs) |
| Layered launcher icon | The lamp stands in front of the night, made with PICO's Icon Configurator from the command line | [`Icon.cs`](Assets/HighStrung/Editor/Icon.cs) |
| PICO CLI | Runs, clicks, pinches, photographs and tests the game on the emulator | [`walk.mjs`](tools/emulator/walk.mjs), [how](docs/agent.md) |

## For judges

| Criterion | Where to look |
|---|---|
| Innovation and creativity | A puzzle where removing something is the only move, built on a real paradox. Your ceiling holds it up and your walls catch its light |
| Spatial experience design | No flat menu: the first level is the title screen, every sign hangs from your ceiling, and the lamps you have raised are the level menu. [`Game.cs`](Assets/HighStrung/App/Game.cs), [`Loft.cs`](Assets/HighStrung/App/Loft.cs) |
| Technical implementation | [One resting place, one answer](docs/physics.md), 248 tests in [CI](https://github.com/Marc-Dvci/high-strung/actions), and [a script that plays the whole game](tools/emulator/walk.mjs) on the emulator |
| Polish and presentation | Every mesh, sound and light is made in code, so everything follows the physics: [`Shapes.cs`](Assets/HighStrung/App/Shapes.cs), [`Sound.cs`](Assets/HighStrung/App/Sound.cs), [`Link.shader`](Assets/HighStrung/Shaders/Link.shader) |
| Agentic workflow | [How an AI agent built this with the PICO CLI](docs/agent.md) |

## Evidence

| What I claim | Code | Test |
|---|---|---|
| Every level has exactly one answer, and it needs every cut | [`Checker.cs`](Assets/HighStrung/Core/Checker.cs) | [`LevelTests`](tests/HighStrung.Core.Tests/LevelTests.cs) |
| So does the lamp of every night, 364 of them, and none repeats | [`Checker.cs`](Assets/HighStrung/Core/Checker.cs) | [`NightTests`](tests/HighStrung.Core.Tests/NightTests.cs) |
| What you see moving stops where the checker said it would | [`Motion.cs`](Assets/HighStrung/Core/Motion.cs) | [`PlayedLevelTests`](tests/HighStrung.Core.Tests/PlayedLevelTests.cs) |
| The bounce is the same at any frame rate | [`Motion.cs`](Assets/HighStrung/Core/Motion.cs) | [`MotionTests`](tests/HighStrung.Core.Tests/MotionTests.cs) |
| Springs and cords rest where a hand calculation puts them | [`Statics.cs`](Assets/HighStrung/Core/Statics.cs) | [`StaticsTests`](tests/HighStrung.Core.Tests/StaticsTests.cs) |
| No cord hides another one, in any puzzle | [`Lanes.cs`](Assets/HighStrung/Core/Lanes.cs) | [`LanesTests`](tests/HighStrung.Core.Tests/LanesTests.cs) |
| A loose cord and a tight one can be told apart by ear in every puzzle | [`Tuning.cs`](Assets/HighStrung/Core/Tuning.cs) | [`NightTests`](tests/HighStrung.Core.Tests/NightTests.cs) |
| The installed game can be played from the first lamp to the last | [`Game.cs`](Assets/HighStrung/App/Game.cs) | [`walk.mjs`](tools/emulator/walk.mjs) |

| Suite | Tests | Covers | Run it |
|---|---:|---|---|
| Physics and puzzles | 248 | 100 % of lines, 97.8 % of branches | `dotnet test -c Release tests/HighStrung.Core.Tests` |
| The installed game, on the emulator | 60 steps | A wrong cut and its repair, the hint, turning away from the lamp, all 24 levels, the lamps, the nightly lamp | `node tools/emulator/walk.mjs --apk high-strung-1.0.0.apk` |

## Build it

The physics and the tests need only the [.NET 8 SDK](https://dotnet.microsoft.com/download). The game needs Unity 6000.3 LTS with Android support; the PICO
SDK is fetched by the package manager.

```
git clone https://github.com/Marc-Dvci/high-strung && cd high-strung
dotnet test -c Release tests/HighStrung.Core.Tests

Unity -batchmode -quit -projectPath . -buildTarget Android \
  -executeMethod HighStrung.Editor.Build.Apk -out build/high-strung.apk
```

| Folder | Holds |
|---|---|
| `Assets/HighStrung/Core/` | The physics, the checker and the puzzles, plain C# without Unity |
| `Assets/HighStrung/App/` | The game: room, pointer, lamps, cords, signs, sounds |
| `Assets/HighStrung/Shaders/` | Lamplight on the real room, cords and coils bent on the graphics card |
| `tests/` | Tests for everything in `Core` |
| `tools/Forge/` | Finds puzzles, puts them in order and checks them |
| `tools/emulator/` | Plays the installed game |

## Licence

[Apache 2.0](LICENSE). The letters on the signs are [Barlow Semi Condensed](https://github.com/jpt/barlow), under the
[SIL Open Font License](Assets/HighStrung/Fonts/OFL.txt).
