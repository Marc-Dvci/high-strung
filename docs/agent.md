# How an AI agent built this with the PICO CLI

High Strung was written with Claude Code (Claude Opus 5.6, and Claude Haiku 5.5 for some of the research), with the PICO CLI as its eyes and hands on the
PICO emulator. I chose the idea,
set the rules, judged the look and decided what to keep.

## The loop

1. **Read.** The agent looked up each SDK call in the Unity reference that the PICO CLI installs next to the emulator.
2. **Build.** It wrote the C# and built the APK from the command line. No scene was made by hand: the editor script
   [`Build.cs`](../Assets/HighStrung/Editor/Build.cs) sets up the project and the scene each time.
3. **Play.** The game wrote to the log where each cord stood in the emulator's window, and `pico-cli emulator input tap` pressed it, as a controller or
   as a pinch.
4. **Look.** `pico-cli capture screenshot` returned the room with the game in it. The agent looked at the picture, said what was wrong with
   it, and went back to step 2.
5. **Keep it.** The loop became [`walk.mjs`](../tools/emulator/walk.mjs), which plays the installed game from the first lamp to the last, and the
   physics is held by 248 tests that run in seconds without a headset.

## What the loop found

![Two of the agent's own screenshots and the same views after the fix. The wires that stopped in mid-air now reach the ceiling, and the cords that hung behind a spring now hang beside it](found.png)

| Seen in the emulator | Cause | Now |
|---|---|---|
| Wires stopped in mid-air, 60 cm under the ceiling | The ceiling's label arrives seconds after the surfaces, and a room can have several ceilings | [`RoomScan.CeilingAbove`](../Assets/HighStrung/App/RoomScan.cs) follows an upright line through the scanned mesh, for every wire |
| In many levels a cord hid behind a spring, and a click cut the wrong one | Everything hung on one upright line | [`Lanes.cs`](../Assets/HighStrung/Core/Lanes.cs) sets links side by side on small brass bars, and a test proves that none hides another |
| In the bedroom the lamp sank into the platform of the bed | The game only knew the floor | [`RoomScan.GroundUnder`](../Assets/HighStrung/App/RoomScan.cs) finds what is under each lamp, and the rig hangs above it |
| Pinching did nothing | In look-and-pinch mode the emulator gives a point on the line of sight and no ray | [`Pointer.cs`](../Assets/HighStrung/App/Pointer.cs) draws the ray from the left eye, whose view the emulator shows |
| A round shadow like a frying pan on the ceiling | Seen from the lamp below, a spring is a disc | Only the cords cast shadows |
| The night looked like fog | The blue of the dark was added in the wrong colour space | [`RoomLight.shader`](../Assets/HighStrung/Shaders/RoomLight.shader) takes it in linear light |
| "It went down", after a cut that moved nothing | Only up and down were known | "Nothing moved. That one was loose." |
