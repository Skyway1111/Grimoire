# Grimoire

Combine spells and defend four maps in the Drowned Vale. [Game design](GDD.md)

Open `game/project.godot` in Godot 4.7.2 .NET and press **F5**. The game opens maximized.

Use **1–0** to choose a school and click a glowing pad to raise a pedestal. Choose another school and click the pedestal to infuse it. A matching school unlocks Mastery. Click a pedestal to inspect its slots or right-click to sell it.

Every underlined word is a glossary entry: hover it for its card (the card's own words open further cards), click it for its page in the Grimoire.

A tower reads at a glance: the crest and its rim are the carrier, the lesser crest at its shoulder and the plinth's rim are the infusion, and the two seals beside the plinth are its supports (a faint ring with a plus is an open socket). Hover a tower for the same in HUD icons.

Press **Space** to begin, **R** to rewind, **P** to pause, **F** to cycle speed, and **G** to open the Grimoire.

Drag with the right or middle mouse button to orbit the battlefield. Hold **Shift** while dragging to pan. Scroll to zoom toward the pointer. Press **Home** to frame the whole island.

| Dir | What |
|---|---|
| `sim/` | The game rules. Plain C#, no engine. Tuning, all game text and the glossary in `Content.cs`, reactions in `World.cs`, levels in `Levels/*.json`. |
| `sim.cli/` | Headless runner and design tools. |
| `game/` | Godot front end. `SplatScene.cs` draws the battlefield and actors. `WorldView.cs` draws spells and tile states as splat particles. |
| `art/` | Ink Studio sculptures and the asset baker. |
| `solutions/` | Reference solutions, one per level. |

```sh
dotnet run --project sim.cli -c Release -- show 1-4                      # map + coordinates
dotnet run --project sim.cli -c Release -- run 1-4 solutions/1-4.json    # lab report per wave
dotnet run --project sim.cli -c Release -- sweep 1-4 20000               # random boards -> histograms, socket lift
godot --path game                                                        # play (or open game/project.godot, F5)
godot --path game -- --replay 1-3 solutions/1-3.json                     # watch a solution
godot --path game -- --showcase 1-4 solutions/1-4.json 9 20 8,5          # view the Causeway mid-battle
godot --path game -- --autoplay 1-1 "2:4,5;3:8,5;go"                     # drive real input: hotkey + pad click, go = Space
godot --path game -- --autoplay 1-1 "key:G;tap:882,194;at:300,330"       # also key:<Key>, hover/click:<pad>, at/tap:<screen px>
```

**Determinism is the contract.** Integer math, fixed iteration order, no RNG: a (level, wave, board, lives) always plays out identically. Waves reset world state, so Retry needs no snapshots and a solution file is just its boards. The game replays every solved level headless and shows `DESYNC` if the two ever disagree.

**Map glyphs.** `.` path, `o` pad, `~` spring, `S` spawn, `G` goal. Decoration (Rock to the sim): `#` ground, `T` forest, `w` water, `R` ruin, `I` pillar, `H` statue.

## Splat art

Terrain, sculptures, and actors use depth-writing Gaussian splats. The water and recessed portal irises use 3D meshes. The main view renders up to 2160 rows through AgX.

`art/bake.cjs` stores each splat's ramp, sky light, openness, octahedral normal, and curvature in the INK4 catalog. The loader also reads INK3. `gaussian.gdshader` uses curvature to vary the normal across a splat. The moon, lanterns, and up to 16 spell lights illuminate each material according to its `FINISH`. A tile texture applies water, rime, scorch, and mire directly to the flagstones.

The mirror camera sits below the water and draws the above-water scene for `water.gdshader`. The moon camera tracks moving shadows. The CPU casts static moon shadows once per map. `ink_post.gdshader` reads normals from the low bits of the color buffer for contours and adds mist, light scattering, shafts, heat shimmer, and depth of field.

The battlefield culls terrain in 4×4-tile chunks. The wide view merges nearby splats with matching materials and similar normals. Paving and emissive details keep their original samples. Zooming in restores the full sculptures.

`SplatLight` batches moving particles each frame. The `ink` batch draws unlit and scene-lit splats, `light` adds glow, and `shade` multiplies shadows. Effect ramps live in `SplatLight.Ramps`.

Sculptures live in `art/`: `terrain`, `flora`, `landmarks`, `towers`, and `actors`, with shared ramps and the baker in `bake.cjs`. The game reads `game/splats/catalog.splat` at startup, so a re-bake needs no C# build. Exports must include `*.splat` as a non-resource file.

```sh
git clone https://github.com/siliconjungle/shapeshift-labs-ink-studio.git .ink-studio
git -C .ink-studio checkout 433ab1d37723291fea531e1feccda6d7b56b736a
node art/bake.cjs                                      # INK_OUT=<file> writes elsewhere
godot --path game -- --gallery hollow,king 0.3 0.35    # keys in a row under game light; yaw, pitch[, span]
godot --path game -- --catalog <file> ...              # play with another catalog
godot --path game -- ... --shot out.png 5              # any mode: save the window after 5 s, print frame and GPU time
godot --path game -- ... --rows 1440 --fov 0           # any mode: render rows (default 2160); lens in degrees (default 24, 0 = orthographic)
godot --path game -- ... --debug 1                     # any mode: 1 surface normals, 2 the air alone
```

Gallery keys are bake names, school names (a tinted crest), or `tower_<school>`.
