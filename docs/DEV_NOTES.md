# Dev notes

## Project layout

- `game/` is the Godot 4.5.1 (Mono, C#) project. Main scene: `game/scenes/Home.tscn`, code in `game/src/Home.cs`.
- `tools/build-android.ps1` builds the debug APK, and with `-Install -Launch` puts it on the running emulator or phone.
- `design/` holds the art and the HTML prototype (the spec for the menus). `docs/` holds the design docs.

## Android export (phase 0 proof, done)

The Home hub runs on an Android 15 (API 35) x86_64 emulator (`BubbleLandscape`, Pixel 6, landscape): garden art, animated glow and motes, door taps, the paper panel, swipeable tiles, the Android Back button.

Things that bit us:

- The Android export template for 4.5.1 needs **`net9.0`**, not `net8.0` (`BubbleDefense.csproj`).
- Godot needs a `BubbleDefense.sln` next to the csproj, or the export prints "no solution file" and the C# code is not included.
- Headless Godot does not always exit after `--export-debug`. The build script waits for the "completed" line and stops the process.
- The debug APK is large (about 200 MB) because it carries both `arm64-v8a` and `x86_64` .NET runtimes. Release builds should ship `arm64-v8a` only (turn off `x86_64` in `export_presets.cfg`) and strip.
- `ScrollContainer` only drags by touch if the children let the touch pass. Tiles are `Panel` controls with `MouseFilter = Pass` and detect taps themselves. A `Button` swallows the drag.
- Do not rewrite `.cs` files with Windows PowerShell 5 `Get-Content`/`Set-Content` without an explicit UTF-8 encoding: it corrupts non-ASCII characters.

## Keeping the match identical on every device (co-op)

- Anything that changes a match (aiming, movement, facing, shot spread, where a bug may stand) uses `DMath` (`game/src/DMath.cs`), never `Mathf.Sin`, `Cos`, `Atan2`, `Pow`, `Exp`, `Vector2.Angle`, `FromAngle` or `Rotated`: Windows and Android give different answers. Drawing may use them.
- Check: `godot --headless --path game res://scenes/Yard.tscn -- --sim=sync` prints a match code; on a device, Co-op, "Phone check". Results in `MULTIPLAYER.md`.
- On the emulator, `-gpu swiftshader_indirect` fails to link Godot's shaders and draws no text. Use `-gpu host`.
- To place a bug with `adb shell input swipe`, end the swipe about 140 px below the spot (at 2400x1080): the game drops it above the finger (`DragLift`).

## Resume

A solo match is kept in `user://run_<map>.cfg` (`RESUME.md`). Anything new that a bug or hero carries from one round to the next has to be added to `Battle.Resume.cs`. Check: `--sim=resume` on the yard. `--resume=meadow-loop` opens the saved run on that map for a screenshot.

## Testing co-op

Several copies on one PC, each played by a script. Build first, then start one host and the guests, with these after `--`:

- `--coop=host|join|rejoin|resume`, `--players=3` (host starts when that many are in), `--address=127.0.0.1`, `--map=`, `--mode=`.
- `--profile=a1` keeps a copy's co-op files separate and stops it saving pops. `--name=Ann`, `--port=47700`, `--bind=127.0.0.1`.
- `--bot` plays; `--testcoins=6000`, `--testlives=`, `--turbo=4` speed a test up. `--until=9000` quits at that tick, `--leave=` leaves the match, `--stall=1200,30` goes silent for 30 s, `--trace` prints more.
- `--coopshot=C:/path/a.png --shot-at=3600` saves a screenshot; `--ui=give|card|leave|waiting` opens that first.
- Each copy prints `COOP tick=… hash=…` every 600 ticks and `COOP done …, out of step: False`. Hashes at the same tick must match.

On the emulator, pass the same arguments with `adb shell am start -n com.bubbledefense.game/com.godot.game.GodotApp --esa command_line_params "--,--coop=join,--address=10.0.2.2"`. For the emulator to **host**, first `adb shell svc wifi disable` (its virtual Wi-Fi swallows the replies) and `adb emu redir add udp:47624:47624`, then join `127.0.0.1` from the PC.

## Dev screenshot hook

`godot --path game -- --open=maps --shot=out.png` opens a screen, saves a screenshot and quits (`--tap=x,y` taps it first, in canvas units) (see `DevScreenshotHook` in `Home.cs`).

## Not done yet

- Maps, Bar and Bloom screens are placeholders (demo values). Heroes picks the equipped hero and its mods. In the Bar only "Get all heroes" and the Time manipulation pack do anything. All eight maps are playable and none is locked: tier unlocking is not built. The layouts have only been played by the scripted players.
- No settings (sound, reduced motion), no save data, no real Nectar logic.
- Bee wings are not a separate layer yet, so the bee does not move.
- Fredoka is used for all text for now (the HTML prototype used Atkinson Hyperlegible Next for body copy).

## Drawing and older phones

Each drawn shape is a draw call, so a crowded yard is drawn from pictures instead. None of this changes how a match plays.

- **A bubble look is drawn in two places.** `Bubble.Draw` draws it as shapes (the tutorial and bosses use this); the yard uses `Bubble.Stamp` (`Bubble.Sprites.cs`), which puts together white pieces from one atlas (`BubbleAtlas`). A new look or mark needs both, or it will not show in a match. `--demo --bubbles` shows the sheet as stamped.
- The map is baked into one picture (`MapBake`) and made again when `MapView.Changed` fires. Anything added to `MapView` that moves must call it, or be drawn elsewhere.
- Rings, sparkles, dust and coins (`Fx.cs`) are sprites with a limit on how many show at once. Effects added with `Fx.Add` are never dropped, since shots land their damage through them.
- Settings has **Low graphics** (fewer effects, `night_low.gdshader` on a grid) and a 30 fps **Frame rate** (`Quality.cs`). At 30 the solo match takes two steps a frame, so it plays as at 60. Dev: `--low`, `--fps=30`.

## Heroes

- All six are playable. Stats, level growth, ability cooldowns, costs and card text are in `game/data/heroes.json`; what each one does is in `game/src/Battle/Hero.Kits.cs`, and the match side (tile, auras, pop credit, card) in `Battle.Hero.cs`. All numbers are placeholders.
- The equipped hero takes the last tile in the shop strip. Once placed, that tile is the ability button; tap the hero itself for its card. Moonlight and Migration are aimed with a second tap.
- Levels 1 to 20 come from seconds of play and every layer popped; abilities unlock at level 3 (`rules` in `heroes.json`).
- Mods: data per hero in `heroes.json` (`mods`: slot, weight, text and stat changes; `modCost` and `modUnlockPops` in `rules`). A behavior is a stat key read with `Has`/`S` in `Hero.Kits.cs`, `Battle.Hero.cs` or `Battle.cs`. They are picked on Heroes, "Mods for ..." (or a second tap on the equipped hero), saved under `[mods]`, and locked in when a match starts. Set `modUnlockPops` to 0 to open every mod for testing.
- `--sim=mods` checks that each of the 27 mods does what its card says. `--mods=lance,hiveMind` with `--hero=honey` puts mods on for a dev run.
- Owned heroes, the equipped hero and each hero's pop count are in `user://save.cfg`. "Get all heroes" in the Bar is free for the demo and will be a priced purchase.
- Not built yet: the second and third mod in each slot, Bloom pulls, and Captain Stag's Boomer immunity (there is no Boomer yet; he already shrugs off Gloop). Honey and Queen Bee have no passive designed.
- Dev: `--hero=vex` picks the hero for one run without touching the save. With `--demo` also `--level=12`, `--card` and `--cast=6`. `--sim=heroes` measures each hero alone at levels 1, 10 and 20; `--hero=vex` on the other sims gives the scripted players that hero.

## Pop-unlocked bugs

Weevil, Tumblebug, Atlas Moth, Garden Spider and Ladybird open at 20,000 / 75,000 / 200,000 / 500,000 / 1,200,000 lifetime pops (`unlockPops` in `towers.json`; `Save.TotalPops`). See `UNLOCK_TOWERS.md`. Dev: `--sim=unlocks` checks each bug; `--unlock=all` opens them all; `--pops=N` fakes the count; `--demo --bugs=weevil,tumblebug` places named bugs; `--lives=N` keeps a demo from restarting. Sprites: `tools/towers/bugs4.js`.

## Upgrade checks

`--sim=towers` (`Battle.TowerCheck.cs`) buys all 306 upgrades and plays the same scene just before and just after each one: every stat on the card has to show a difference. An upgrade with a stat that has no probe fails, so **a new stat needs a probe**. It also checks the three special bubbles, the targeting modes and the rounds they arrive in. Run it after any change to a bug, a bubble or `towers.json`.

## The Assassin Bug and Brewster

- **Assassin Bug** (`Tower.Assassin.cs`, wounds in `Bubble.Wounds.cs`): the tower stays on the spot it was placed (auras, spacing and selling go by that), while its body runs to the strongest bubble on screen, bosses first, and clings. Sprites: `tools/towers/bugs5.js`.
- **Brewster** (hero, `brewster` in `data/heroes.json`): takes `tips x level` coins after each round for his own player, gives bugs within `beerReach` a beer (extra layers on each shot hit, never on damage over time), and New Seat moves one of your bugs. From level 20 (`keepBeer`) a bug keeps its beer for good. A hero can have `stages` in the art manifest: layers he puts on at later levels (`heroes.js`).
- Both are covered by `--sim=towers`, and Brewster also by `--sim=sync`. In the yard he is a barrel brewery with him in its window (kept plain on purpose), and `Hero.Kits.cs` draws the cigar smoke and the bottles he tosses to the bugs he serves. Banner: `assets/art/banners/brewster.webp`.
- **Silk, Rolo, Dot** (heroes, `data/heroes.json`, kits in `Hero.Kits.cs`). Silk: silk bolts slow (`web`, `webTime`) and soften (`sticky`) a bubble; Spin a Web is a `PuddleKind.Web` patch. Rolo: a rolling ball (`Shot.Sprite`, `assets/heroes/rolo-ball.svg`, drawn by `tools/towers/projectiles.js`) that pierces and knocks back (`knock`); Big Roll reuses the Queen's swarm with `SwarmBee.Big`. Dot: bonus layers on the last quarter of the track (`lastStand`), Lucky Charm (`charm`) takes lives off each leak in `Battle.cs`, Guardian Ward (`Battle.Ward`) makes leaks free for a while. The ward timer is saved with a run (`ward` in `Battle.Resume.cs`; `--sim=resume` runs Dot with her mods). Their 9 mods each have a probe in `--sim=mods` (`CheckSilk`, `CheckRolo`, `CheckDot`).

## The Water Strider

`Battle/Tower.Strider.cs`, art in `tools/towers/bugs6.js`. A bug whose `base` has `swims` may stand on a `pond` zone; every other zone still blocks it. `Tower.Wet` is set each step from where it stands, and on water `waterRange` and `waterRate` apply. Ripples are hits over time, not a single blast: each runs outward and strips a bubble once as it reaches it. Maps with ponds: Meadow Loop, the practice yard, Lily Pad Run, Reed Crossing and Sprinkler Bend. On the others it is an ordinary land bug.

Dev shots: `--drag=waterstrider` shows it being placed over a pond.

## The guide

Tapping a bug or a hero in the shop opens its guide (`Battle.Guide.cs`); dragging the tile still places it. A placed hero's tile is its ability button, so its card has a "Full guide" button.

- The two descriptions on each page are `about` and `shot` in `data/towers.json` and `data/heroes.json`. **Change them when a bug's behaviour changes.** Prices, stats, upgrade and mod text, and level steps are read from the data, and ability numbers come from the same properties `Hero.Kits.cs` casts with.
- A solo game holds still while the guide is open. Nothing can be done in the garden meanwhile, so this gives less than the paid Pause. A co-op match carries on.
- In a tutorial step that asks for a bug to be placed, a tap only says to drag it.
- `--demo --guide=bee` (or a hero id) opens a page for a screenshot.

## Time manipulation pack

- Sold in the Bar, free in the demo; it will be a priced purchase. Owning it is `shop/time_pack` in `user://save.cfg`.
- It adds Pause and 2x at the top right of the match (`game/src/Battle/Battle.Speed.cs`). 2x runs two ordinary steps a frame. While paused, bugs can still be placed, upgraded and sold, but abilities cannot be used. The tutorial has neither button.
- Dev: `--timepack` shows the buttons without touching the save; `--fast` and `--pause` switch them on.

## Hero banners

- One painting per hero, no group painting. Put it in `game/assets/art/banners/<name>.webp` (`honey`, `stag`, `luna`, `vex`, `queen`, `monarch`, `brewster`, `silk`, `rolo`, `dot`; a new hero also needs a line in `Banners` in `Home.cs`, with where the hero is in the painting: the Heroes tiles crop to that spot) and run `godot --headless --path game --import`. The Bloom screen shows the ones that exist, with arrows once there are two. Originals are in `design/art/heroes/`.

## Tutorial

- A first launch (no `user://save.cfg`) goes from Home straight into the yard in tutorial mode. Finishing or skipping it saves `tutorial_done`. Settings has "Replay tutorial".
- Popup text, the bugs to place, their spots and the five rounds are all in `game/data/tutorial.json`. Code in `game/src/Battle/Battle.Tutorial.cs`.
- To see the first launch again on desktop, delete `%APPDATA%\Godot\app_userdata\Bubble Defense\save.cfg`. On Android, clear the app's storage.
- It teaches Drifter, Froth and Mirage. Add a popup and a round when a new bubble type is built.

## Yard (first playable slice)

- `game/scenes/Yard.tscn`, code in `game/src/Battle/`. Open it from Maps, tile "Meadow Loop".
- Data: `game/data/towers.json` (stats, upgrade rules and all 162 upgrade tiers as stat changes), `game/data/maps/*.json` (track points, track width, no-build shapes). New maps are new JSON files, plus a tile in `Home.cs`.
- Tracks: a map gives `track`, or `lanes` (each `opens` and `track`) with `split` set to `bubble`, `round` or `copy`; a copy map may set `rampRounds`. Lane code is in `Battle.Lanes.cs` and `MapData.cs`. Each bubble carries its `Lane`; sort "first" by `Bubble.Ahead`, never by `Dist`.
- `practice-yard.json` is the old Meadow Loop. The tutorial and the bug checks (`--sim=mods|unlocks|heroes|bench|power|build|tutorial`) always play there. Everything else takes `--map=reed-crossing` (dev runs default to Meadow Loop).
- Tower art: `node tools/towers/build.js` writes `game/assets/towers/` (one SVG per layer in `layers/` for each base and each path tier, plus `manifest.json`). Import new files with `godot --headless --path game --import`. The same build writes the hero sprites to `game/assets/heroes/` (drawn in `tools/towers/heroes.js`).
- The card on a placed bug shows how many layers that bug has popped since it was placed (`Tower.PopCount`), including what its burns, poison and puddles pop. The hero card keeps its own hero pop count, which also credits pops the hero helps with.
- Upgrades: the card on a placed bug buys tiers. `Tower.cs` adds up the stat changes, `Tower.Attacks.cs` and `Battle.Combat.cs` act on them.
- Targeting (`Tower.Targeting.cs`): aiming bugs have a button on their card for First, Last, Strong and Close, and Mender once the Mosquito has Hunter. The mode is kept in a saved run and sent to other players as a `target` act.
- Money: `game/data/economy.json` holds the starting coins and lives, the flat coins each player gets for clearing a round (`roundCoins`), and the coins a popped layer pays from each round on. An overrun restarts the run (bugs and coins go too), behind the defeat card.
- Balancing: `godot --headless --path game res://scenes/Yard.tscn -- --sim=all --rounds=80 --seeds=6` runs scripted players through the real rules (`Battle.Sim.cs`) and prints where each one leaks or loses. Add `--eco=C:/path/file.json` to try other numbers. `--sim=bench` compares the bugs at equal money (`--team=bee,bee+cricket`, `--budgets=650,5000`, `--spots=3` for a fixed number of bugs, `--stress=yes` for late-game crowd strength), `--sim=build --builds=firefly:3-6-0+dragonfly:0-3-6` prices an exact loadout and shows the round it is affordable and how far it holds, `--sim=power` compares tier 5 with tier 6 for every path, and `--sim=tutorial` checks the tutorial still passes. Build first with `dotnet build`.
- `*.json` data is listed in the export preset's include filter.
- Bubbles have up to 400 layers (`Bubble.cs`; the wave ramp is `data/waves.json`), and `pops` in `towers.json` is how many a hit strips. Drifter, Froth, Warden, Gloop, Skimmer, Mender and the Mirage trait are built; Boomer is not. The wave mix is a placeholder in `Battle.WaveBubble`, and the rounds the three special bubbles join are `specials` in `data/waves.json`.
- Special bubbles (`Battle.Specials.cs`, all numbers placeholders): a **Gloop** that passes within 95 of a bug sticks to it until popped or leaked, and the bug attacks at 70% (more Gloops add nothing; a Firefly strips 70% instead, a Cricket is not affected). A **Skimmer** hops 90 forward every 2.2 s, unless held still. A **Mender** (half the round's layers) gives 1 layer plus 3% back to every bubble within 75 once a second, never past what that bubble started with, and no more than that much again in total. A message explains each one the first time it walks in. The tutorial does not teach them yet.
- Slows do not add: the strongest patch counts. Stacking patches (Foam Party) multiply, down to 30% speed; one patch on its own may go lower.
- Rounds: a round ends when its bubbles are popped or leaked, and only then can the next be sent. Clearing the last one (`rounds` in `economy.json`, 80 for Medium) wins.
- The defeat and victory cards are in `Battle.End.cs`; `--demo --end=win` or `--end=lose` shows one.
- Day and night is in `Battle.Night.cs`, with the darkness drawn by `assets/shaders/night.gdshader`. Who sees or lights is data: `nightSight` and `light` in `towers.json`. Vex sees at night and poisoned bubbles glow; Luna's glow and Moonlight light bubbles.
- Sim at night: careful players save for `--prep` (default one Lantern Bug) from round `--prepfrom` (15). `--night=off` plays in daylight; `bench`, `power` and `build` always do. With the default, the five careful players clear all 80 rounds; with a Firefly instead they all lost on the first night.
- Placeholder parts: no mode picker or mode cost multiplier, no save data.
- Dev hook: `godot --path game res://scenes/Yard.tscn -- --demo --shot=out.png --wait=9` (also `--parts=bee` for every tier of one bug, `--tiers=6,3,0` and `--card` with `--demo`, `--coins=N`, `--drag` for the placement ghost, `--bubbles` for every bubble look, `--wave=N` to choose the demo wave).
- `display/window/handheld/orientation` must be `4` (sensor landscape). `6` means any orientation.
