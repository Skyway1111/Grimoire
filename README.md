# Grimoire

Alchemy-engineering tower defense. Design: [GDD.md](GDD.md).

| Dir | What |
|---|---|
| `sim/` | The game rules. Plain C#, no engine. Tuning and all game text in `Content.cs`, reactions in `World.cs`, levels in `Levels/*.json`. |
| `sim.cli/` | Headless runner and design tools. |
| `game/` | Godot 4.7 (.NET) front end. Draws the sim; owns no rules. Every sprite, icon, and sound is generated in code at startup (`Art.cs`, `Scenery.cs`, `Sprites.cs`, `Sfx.cs`); the only assets are the OFL fonts in `fonts/`. |
| `solutions/` | Reference solutions, one per level. |

```sh
dotnet run --project sim.cli -c Release -- show 1-4                      # map + coordinates
dotnet run --project sim.cli -c Release -- run 1-4 solutions/1-4.json    # lab report per wave
dotnet run --project sim.cli -c Release -- sweep 1-4 20000               # random boards -> histograms, socket lift
godot --path game                                                        # play (or open game/project.godot, F5)
godot --path game -- --replay 1-3 solutions/1-3.json                     # watch a solution
godot --path game -- --showcase 1-4 solutions/1-4.json 9 20              # drop into wave 9, 20 s in
godot --path game -- --autoplay 1-1 "2:4,5;3:8,5;go:0,0"                 # drive real input: hotkey + click per step, go = Space
```

**Determinism is the contract.** Integer math, fixed iteration order, no RNG: a (level, wave, board, lives) always plays out identically. Waves reset world state, so Retry needs no snapshots and a solution file is just its boards. The game replays every solved level headless and shows `DESYNC` if the two ever disagree.

**Playing.** `1`–`0` pick a school; click a glowing pad to raise a pedestal, click a pedestal with another school to infuse it (the same school again unlocks its Mastery). Click a pedestal to inspect it and edit its slots, including the two supports. Right-click or `Delete` sells for a full refund. `Space` begins a wave, `R` rewinds it, `P` pauses, `F` cycles 1×/2×/4×, `G` opens the Grimoire.

**Map glyphs.** `.` path, `o` pad, `~` spring, `S` spawn, `G` goal. Decoration (Rock to the sim): `#` ground, `T` forest, `w` water, `R` ruin, `I` pillar, `H` statue.
