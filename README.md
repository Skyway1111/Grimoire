# Grimoire

Alchemy-engineering tower defense. Design: [GDD.md](GDD.md).

| Dir | What |
|---|---|
| `sim/` | The game rules. Plain C#, no engine. Tuning in `Content.cs`, reactions in `World.cs`, levels in `Levels/*.json`. |
| `sim.cli/` | Headless runner and design tools. |
| `game/` | Godot 4.7 (.NET) front end. Draws the sim; owns no rules. |
| `solutions/` | Reference solutions, one per level. |

```sh
dotnet run --project sim.cli -c Release -- show 1-3                      # map + coordinates
dotnet run --project sim.cli -c Release -- run 1-3 solutions/1-3.json    # lab report per wave
dotnet run --project sim.cli -c Release -- sweep 1-3 20000               # random boards -> histograms, dominant sockets
godot --path game                                                        # play (or open game/project.godot, F5)
godot --path game -- --replay 1-3 solutions/1-3.json                     # watch a solution
```

**Determinism is the contract.** Integer math, fixed iteration order, no RNG: a (level, wave, board) always plays out identically. Waves reset world state, so Retry needs no snapshots and a solution file is just its boards. The game replays every solved level headless and shows `DESYNC` if the two ever disagree.
