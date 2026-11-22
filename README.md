# Grimoire

Combine spells and defend the Drowned Vale, Act I of the campaign: five Storm levels, each unlocking one spell. [Game design](GDD.md) · [Campaign](game_structure.md)

Open `game/project.godot` in Godot 4.7.2 .NET and press **F5**. The game opens maximized.

Use **1–0** (or click a school) to fan out its five spells with one in hand; press again to step through them. Click a glowing pad to raise a pedestal. Take another spell and click the pedestal to infuse it: the same spell is Mastery, another of its school is Resonance, any other school a hybrid. Click a pedestal to inspect its slots (its carrier and infusion open a spellbook of all fifty) or right-click to sell it. **[ ]** turn a selected Eclipse Monolith's bearing.

Every underlined word is a glossary entry: hover it for its card (the card's own words open further cards), click it for its page in the Grimoire.

A tower reads at a glance: the crest and its rim are the carrier, the lesser crest at its shoulder and the plinth's rim are the infusion, and the two seals beside the plinth are its supports (a faint ring with a plus is an open socket). Hover a tower for the same in HUD icons.

Press **Space** to begin, **R** to rewind, **P** to pause, **F** to cycle speed, and **G** to open the Grimoire.

Drag with the right or middle mouse button to orbit the battlefield. Hold **Shift** while dragging to pan. Scroll to zoom toward the pointer. Press **Home** to frame the whole island.

| Dir | What |
|---|---|
| `sim/` | The game rules. Plain C#, no engine. The fifty spells (towers.md), tuning, all game text and the glossary in `Content.cs`; deliveries, payloads and reactions in `World.cs`; levels in `Levels/*.json` (a campaign level offers everything its `unlocks` and the levels before it introduce). |
| `sim.cli/` | Headless runner and design tools. |
| `game/` | Godot front end. `SplatScene.cs` draws the battlefield and actors. `WorldView.cs` draws spells and tile states as splat particles. |
| `art/` | Ink Studio sculptures and the asset baker. |
| `solutions/` | Reference solutions, one per level. |

```sh
dotnet run --project sim.cli -c Release -- show 1-5                      # map + coordinates
dotnet run --project sim.cli -c Release -- run 1-5 solutions/1-5.json    # lab report per wave
dotnet run --project sim.cli -c Release -- sweep 1-5 20000               # random boards -> histograms, fail curve, socket, spell and pad lift
dotnet run --project sim.cli -c Release -- lab 1-5 3 "14,6=DragonsBreath;16,6=BackdraftCrucible;wall 10,6"    # one wave, any board, any spell
godot --path game                                                        # play (or open game/project.godot, F5)
godot --path game -- --replay 1-3 solutions/1-3.json                     # watch a solution
godot --path game -- --showcase 1-5 solutions/1-5.json 10 30 16,6        # view the Hollow King mid-battle
godot --path game -- --autoplay 1-1 "3:7,2;3:12,4;go"                    # drive real input: hotkey + pad click, go = Space
godot --path game -- --autoplay 1-1 "key:G;tap:882,194;at:300,330"       # also key:<Key>, hover/click:<pad>, at/tap:<screen px>
```

**Determinism is the contract.** Integer math, fixed iteration order, no RNG: a (level, wave, board, lives) always plays out identically. Waves reset world state, so Retry needs no snapshots and a solution file is just its boards. The game replays every solved level headless and shows `DESYNC` if the two ever disagree.

**Map glyphs.** `.` path, `o` pad, `~` spring, `S` spawn, `G` goal. Decoration (Rock to the sim): `#` ground, `T` forest, `w` water, `R` ruin, `I` pillar, `H` statue.

## Splat art

Terrain, sculptures, and actors are Gaussian splats: samples of a sculpted surface, drawn as discs in one opaque pass. A splat sinks away from the eye toward its rim, so each pixel shows the splat whose center lies nearest it. The water and recessed portal irises are 3D meshes.

The look is gilded moonmist: painterly pixel and ink. The 3D view is drawn in about 540 rows, each pixel a whole number of screen pixels, through AgX. A surface takes a continuous wet-edge watercolor wash along its ramp, hue-shifted toward indigo shadows, emerald flora, and warm moonlit highlights, while lantern and spell lights stain surrounding wet stone. `ink_post.gdshader` applies depth-safe Kuwahara brushwork, reads normals from the low bits of the color buffer for variable-weight calligraphic ink and wet bevels, and adds mist, moon shafts, light scattering, and heat shimmer. `aura.gdshader` rings each tower's crest in its school's hue and each foe in ember red. `display.gdshader` keeps art pixels razor-sharp at native display resolution while adding smooth warm optical bloom and subtle paper tooth.

`art/bake.cjs` stores each splat's ramp, sky light, openness, octahedral normal, curvature, and light slope in the INK5 catalog. The moon, lanterns, and up to 16 spell lights illuminate each material according to its `FINISH`. A tile texture applies water, rime, scorch, and mire directly to the flagstones.

The mirror camera sits below the water and draws the above-water scene for `water.gdshader`. The moon camera tracks moving shadows. The CPU casts static moon shadows once per map.

Detail follows pixel size. The terrain (in 4×4-tile chunks) and every model keep three merged levels beside the full sculpture, and the zoom picks one for the whole view.

`SplatLight` batches moving particles each frame. The `ink` batch draws unlit and scene-lit splats, `light` adds glow, and `shade` multiplies shadows. Effect ramps live in `SplatLight.Ramps`.

Sculptures live in `art/`: `terrain`, `flora`, `landmarks`, `towers` (plinth, pads, spell props) and `actors`, with shared ramps and the baker in `bake.cjs`. `crests/<school>.cjs` holds each of a school's five crests (keyed by spell, e.g. `kilnlance`) and the props its spells leave in the world, drawn with the kit in `crest.cjs`. A tube thinner than its sampling is baked as a stroke of long splats. The game reads `game/splats/catalog.splat` at startup, so a re-bake needs no C# build. Each crest is also the HUD icon of its spell: `--icons` renders them into `game/icons/` (re-run after changing a crest). Exports must include `*.splat` and `icons/*.png` as non-resource files.

```sh
git clone https://github.com/siliconjungle/shapeshift-labs-ink-studio.git .ink-studio
git -C .ink-studio checkout 433ab1d37723291fea531e1feccda6d7b56b736a
node art/bake.cjs                                      # INK_OUT=<file> writes elsewhere; INK_ONLY=gate,road bakes names with those prefixes
godot --path game -- --gallery hollow,king 0.3 0.35    # keys in a row under game light; yaw, pitch[, span]
godot --path game -- --icons game/icons                # every crest square on, matted from black and white renders
godot --path game -- --catalog <file> ...              # play with another catalog
godot --path game -- ... --shot out.png 5              # any mode: save the window after 5 s, print frame and GPU time
godot --path game -- ... --rows 300 --fov 0            # any mode: rows of pixels (default 540); lens in degrees (default 22, 0 = orthographic)
godot --path game -- ... --debug 1                     # any mode: 1 surface normals, 2 the air alone
```

Gallery keys are bake names, spell keys (a tinted crest), or `tower_<spell>` (the crest on its plinth).
