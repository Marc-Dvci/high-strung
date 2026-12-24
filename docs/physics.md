# Why the lamp goes up, and how every puzzle is checked

## The trick

In 1991 Joel Cohen and Paul Horowitz described a small machine in
[Nature](https://www.nature.com/articles/352699a0): a weight on two springs that rises when a string is cut. It is the mechanical twin of a
paradox about traffic, in which closing a road can make every journey shorter.

The first level is that machine. Two springs hang one after the other, joined by a short cord, so each of them carries the whole lamp and
stretches by its full amount. Two longer cords hang loose beside them. When the short cord is cut, the loose ones go tight, and now the
springs hang side by side. Each carries half the lamp, each shrinks, and the lamp ends 30 cm higher.

![Before the cut, two springs hang one after the other and each pulls with 10 newtons. After the cut they hang side by side, each pulls with 5 newtons, and the lamp is 30 cm higher](paradox.png)

| First level | Upper spring | Lower spring | Lamp under the hooks |
|---|---|---|---|
| Before the cut | 10.2 N | 9.8 N | 1.73 m |
| After the cut | 5.2 N | 4.8 N | 1.43 m |

The lamp weighs 9.8 N. The small difference between the springs is the weight of the brass knots that join the links.

## One resting place

Every link in the game only pulls: a cord goes tight at its length, a spring pulls in proportion to its stretch, and neither can push. So
the energy of a rig, which is the stretch of its links plus the height of its lamps, is a convex function of where everything is. It has one
lowest value. A rig therefore comes to rest at the same height whatever the order of the cuts and however it swung on the way there.

[`Statics.cs`](../Assets/HighStrung/Core/Statics.cs) finds that place with a damped Newton method, until no force larger than a ten-millionth
of a newton is left. [`Motion.cs`](../Assets/HighStrung/Core/Motion.cs) moves the rig on screen with the same forces, 2,400 steps a second,
plus a little friction. A test plays every level to the end and checks that the lamps stop where the solver said.

## Every puzzle has one answer

[`Checker.cs`](../Assets/HighStrung/Core/Checker.cs) tries every set of cuts a player can afford, and throws away the ones that drop a lamp on
the way. The largest level has 834 different states. All 24 levels and all 364 nightly lamps have exactly one answer, and none can be solved
with fewer cuts.

The puzzles themselves come from [`tools/Forge`](../tools/Forge). It builds rigs from chains of springs and cords, adds hooks and cords that
look important, keeps those with a single answer, and scores them by how many cords look right and aren't.

```
dotnet run -c Release --project tools/Forge -- check Assets/HighStrung/Resources/levels.txt
```

## What you hear is what the cord carries

[`Tuning.cs`](../Assets/HighStrung/Core/Tuning.cs) turns the pull on a link into a note. The harder a link pulls, the higher it rings, whatever
its length, so two cords can always be compared by ear. Under 0.6 N a link only knocks. Notes are rounded to a five-note scale, which is why any
two of them sound right together, and why a solved puzzle can play its own chord.
