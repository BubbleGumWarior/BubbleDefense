# Bubble Defense: Game Design Document (v0.1)

Status: planning. Nothing is built yet. Numbers are placeholders to be tuned in playtesting.

## 1. Pitch

A cartoony, landscape, Android-only tower defense game. The player commands an army of **backyard bugs** defending a giant garden against waves of living bubbles. There is no story. Replay value comes from many maps, four modes per map, and a collection of heroes obtained from a gacha.

### Theme: Backyard Bugs

- The towers are bugs. Each bug species has a natural "weapon" (stinger, glue, light, wind) that maps onto its tower role.
- The setting is a giant garden seen from bug height: lawn paths, hedge mazes, ponds, compost heaps.
- Flavor (placeholder): a malfunctioning giant sprinkler and bubble machine fills the garden with living bubbles.
- **Upgrades are evolution.** Every upgrade changes how the bug looks, and tier 6 is its final form (larva, pupa, adult).
- Heroes are bigger bug characters (Queen Bee, Stag Beetle General, Monarch Butterfly).

## 2. Pillars

1. **Pick-up-and-play sessions.** A run can be abandoned and resumed.
2. **Every tower is free to everyone.** The gacha only ever touches heroes.
3. **Build choice over power creep.** Point-buy upgrades and varied bubble behavior drive decisions.
4. **Readable and cartoony.** Big shapes, clear silhouettes, chunky UI for thumbs.

## 3. Structure

### Two difficulty axes

| Axis | Controls |
|---|---|
| **Map tier** (property of the track) | Layout, buildable space, bubble mix, boss schedule |
| **Mode** (chosen per run, inside every map) | Tower and upgrade costs, starting lives and cash, number of rounds |

A **round** is one wave of bubbles. A **game** (also called a run) is the full set of rounds for the chosen mode.

Map tiers (placeholder names): **Lawn** (beginner), **Hedge**, **Pond**, **Compost Heap** (expert).

Each tier has its own rule for the tracks:

| Tier | Tracks | How a round is shared |
|---|---|---|
| Lawn | One long winding track that crosses itself 3 to 5 times, so a bug at a crossing gets two looks at each bubble | All on the track |
| Hedge | One long track that crosses itself once or twice | All on the track |
| Pond | 2 or 3 tracks | Split evenly, either bubble by bubble (Lily Pad Run) or one track per round in turns (Reed Crossing) |
| Compost Heap | Up to 6 tracks that open one by one (rounds 1, 21, 31, 41, 51, 56) | Every open track gets a full copy of the round. A new track builds up to it over 10 rounds |

A closed track is drawn faded with a sign giving its round, and nothing can be built on it. A boss walks one track only: the first, or the round's track where they take turns.

Modes (placeholder values):

| Mode | Cost multiplier | Starting lives | Starting cash | Rounds per game |
|---|---|---|---|---|
| Easy | x0.85 | 150 | 800 | 60 |
| Medium | x1.00 | 100 | 800 | 80 |
| Hard | x1.10 | 60 | 800 | 100 |
| Impossible | x1.25 | 1 | 800 | 150 |

Rounds per game are 60, 80, 100 and 150 for Easy, Medium, Hard and Impossible.

**Built:** the numbers are in `game/data/modes.json`. Tapping Meadow Loop on the Maps screen opens a sheet with the four modes; the pick is remembered and offered first next time. `GameData.SelectMode` copies the mode's lives, cash and rounds into the economy and sets the cost multiplier, which `GameData.Priced` applies to bug prices, every upgrade and the hero's deploy cost (sell-back follows what was paid). The tutorial and dev runs play Medium; `--mode=hard` picks one for a dev run or the balance sim.

The cost multiplier applies to tower placement, to every upgrade and to the hero's deploy cost. It is a single number looked up from the mode's data, never hard-coded.

### Progression

No story. Each map and mode combination has a **medal** (cleared, cleared with no leaks, etc.). Medals form a completion grid and pay Nectar on first clear. Clearing a tier unlocks the next tier's maps.

## 4. Core loop

Pick map and mode → pick one hero and equip its mods → play rounds → earn coins, Nectar and hero pops → spend Nectar on hero banners → unlock new mods with hero pops → attempt harder maps and modes.

## 5. Towers

- Every tower is available to every player. There is one version of each tower, with no rarity variants and no gacha.
- **All 9 launch bugs, the Lantern Bug, the Assassin Bug and the Water Strider are unlocked from the first run.** Five more (Weevil, Tumblebug, Atlas Moth, Garden Spider, Ladybird) open at 20,000, 75,000, 200,000, 500,000 and 1,200,000 lifetime pops; see `UNLOCK_TOWERS.md`.
- **Bugs added after launch unlock progressively through a pop count system:** each new bug has a lifetime pop threshold. **Every layer popped counts**, across all games and all maps. Reaching the threshold unlocks the bug for free. It never costs Nectar and is never gacha. Thresholds are intended to be high and will be set when each new bug is introduced.
- Each tower belongs to one damage type: **Bolt**, **Burst** (area), **Beam**, **Lingering** (zones and damage over time), or **Control**.

Draft roster (names are placeholders):

| Bug | Type | Role | Path 1 | Path 2 | Path 3 |
|---|---|---|---|---|---|
| **Bee** | Bolt | Cheap, reliable single target | Rapid stings | Piercing stings | Homing and range |
| **Bombardier Beetle** | Burst | Area damage, good against Froth | Bigger blast | Cluster bombs | Rapid mortar |
| **Spittlebug** | Lingering | Foam zones that catch Mirage | Slippery foam | Corrosive foam | Flood puddles |
| **Firefly** | Beam | Sustained damage | Focus (ramps up) | Multi-beam | Heatwave (burn) |
| **Dragonfly** | Control | Slows and pushes back, counters Skimmer | Deep chill | Gale (pushback) | Whirlwind pulse |
| **Mosquito** | Bolt | Long range sniper, slow fire | Eagle eye (range) | Heavy (boss damage) | Marksman (hunts Menders) |
| **Cricket** | Support | Buffs nearby towers | Chorus (fire rate) | Resonance (range) | Serenade (coin income) |
| **Praying Mantis** | Burst | Wide sweeping area | Orbit blades | Wide sweep | Tornado (pulls bubbles in) |
| **Snail** | Lingering | Sticky slow zone | Sticky (slow) | Sinkhole (traps) | Bog (damage) |
| **Assassin Bug** | Lingering | Hunts the strongest bubble anywhere and bleeds it | Open Wounds (bleeding) | Killer Blade (stabs, bosses) | Stalker (speed, ambush) |
| **Water Strider** | Crowd, goes on water | Ripples strip everything around it; further and faster on a pond | Big Ripples (reach, great wave) | Needle Spear (jabs the strongest) | Surface Tension (slow, freeze, soak) |

Path names are a first pass. Tier 6 capstones are designed after the first four bugs are playable.

Full designs for the ten bugs (stats, all 18 upgrade tiers, art and animation) are in `docs/TOWERS.md`.

### Placement: free, not tile-based

Towers are placed **anywhere** on the map, with no grid. A tower is a circle (its **footprint**) and a placement is legal only when the whole footprint is:

1. **Off the track.** The bubbles' path is a curve with a width. Towers cannot overlap the track corridor (track half-width plus the tower's footprint radius).
2. **Off blocked areas.** Each map has hand-drawn **no-build shapes**, for example a ravine, a pond, a big rock, a tree trunk or a tall tree that reaches out of the map, a hedge wall or a flower bed. Their art tells you why: if it looks like you cannot stand there, you cannot.
3. **Clear of other towers.** Footprints may not overlap (a small gap is allowed).
4. **Inside the map** (with a small safe margin at the screen edge).

Rules for the player experience:

- **Drag to place.** Drag the tower from the shop strip. The ghost floats above the finger so the thumb does not cover it, shows the range circle, and turns green (legal) or red (illegal). Releasing on a legal spot places it. Dragging it back to the shop strip, or pressing Android Back, cancels it. Releasing on an illegal spot does nothing and keeps the tower in hand.
- **Say why.** While dragging, blocked areas and the track edge get a soft tint, and an illegal spot shows one short reason ("On the track", "Too close to another bug", "Blocked area").
- **Move later?** Towers cannot be moved after placing (sell and re-place). Selling returns most of the cost (placeholder 70%).
- Larger bugs have larger footprints, so tight maps force choices.
- Maps are authored as data: a track curve with a width, a list of no-build polygons, and a background image. The same rules run in the editor so a bad map is caught while building it.

### Upgrades: point buy

Every tower has **three upgrade paths with six tiers each**. A tower has a fixed budget of **9 upgrade points**. Each tier costs 1 point. Points cap what you may buy, while coins still pay for each upgrade during the run.

Examples of legal builds: 6/3/0, 4/4/1, 3/3/3, 5/2/2.

- Path tiers must be bought in order (tier 3 needs tiers 1 and 2 of that path).
- Tier 6 is a capstone. Only **one tier 6 of each tower type** per run.
- The 9 point budget and the capstone limit are tunable values in data.

## 6. Bubbles

Bubbles are built from **layers**, one skin inside another. There are **no health bars**. Popping a bubble destroys its outer layer and reveals the one underneath, and it is gone when the last layer pops.

### Layers

- **Bugs do not deal health damage. Every hit strips a number of layers** (Bee 1, Bombardier Beetle 2, Mosquito 4, and so on; see `TOWERS.md`). Beams, foam and slime strip layers per second, and the part layers build up until a whole one comes off.
- A normal bubble has **1 to 400 layers** (its level): 20 by round 40, then three more a round. Colours and rims repeat every 20 layers and each run of 20 adds a ring inside; past 100 there is a halo. Only Wardens and bosses take more than one hit to strip a layer. Bosses have far more.
- The level is readable without a bar. The fill colour repeats every five levels and the rim says which group of five:

| Level | Rim | Fill, lowest to highest |
|---|---|---|
| 1 to 5 | thin white | sky blue, green, yellow, orange, violet |
| 6 to 10 | thick dark | the same five |
| 11 to 15 | thick silver | the same five |
| 16 to 20 | thick gold | the same five |

  Bubbles are small (radius 11.5 to 19 map units) and grow only slightly with level. To keep a crowded track readable there are no inner rings or numbers, so the step inside a group of five is told by colour alone (see open questions).
- **Higher levels travel faster** (placeholder +5% a layer, so level 20 moves at 1.95 times the speed of level 1). A bubble slows as its layers come off.
- Popping a layer bursts a ring and droplets in that layer's colour.
- **Coins and pops are counted per layer.** Every layer pays 1 coin for the whole run, so money is scarce early and plentiful once later rounds bring far more layers. A Serenade Cricket adds up to 16%. A run starts with 800 coins in every mode. Every cleared round also gives each player a flat 100 coins, which helps the early rounds and hardly shows later. The pay per layer is in `game/data/economy.json`.
- **A leak costs one life per layer still inside**, including the layers a Froth has not split into yet. A level 3 Froth costs 7 lives (1 + 3 x 2), a level 20 Froth 58.

### Bubble types

Each type has one mark or shape of its own. A bubble is never more than a fill, a rim and one mark.

| Bubble | Behavior | Look | Counter |
|---|---|---|---|
| **Drifter** | Plain layers, nothing special | Round, with a glint | Anything |
| **Froth** | When its outer layer pops it splits into **3 Drifters one level lower** (a level 3 Froth leaves three level 2 Drifters). If the hit strips more than one layer, the rest comes off each of the three. Appears at level 2 or higher | Three white dots, one for each bubble inside | Area damage |
| **Warden** | An armoured warrior. **All damage to it is divided by 5** (placeholder `WardenToughness`), so a Bee's one-layer shot needs 5 hits to strip a layer, and a blast that would strip 5 layers from a Drifter strips 1. Beams, burn and poison are divided the same way. It marches at 80% speed. Never a Froth or Mirage. Built: from round 31 every eighth bubble, with 2 layers, plus one layer every 8 rounds up to 12 | Steel helmet with a visor slit and a red plume. One rivet for each hit the layer still needs | Anything that multiplies damage (wet and marked bubbles take more from every hit), and plain numbers: more bugs and higher tiers |
| **Gloop** | Sticks to towers it passes and slows their attack rate until popped | Drooping drop shape | Early kills, long range |
| **Boomer** | Pops in a pressure wave that briefly stuns nearby towers | Dark core | Spread towers, range |
| **Skimmer** | Blinks forward along the track in short hops | Stretched along its path | Control, towers near track end |
| **Mender** | Regrows layers on bubbles around it, fragile | Plus sign | Focus fire |

### Mirage (a trait, not a type)

**Mirage** phases between solid and hazy on a timer (placeholder 2.2 s solid, 1.6 s hazy) and can only be hit while solid.

- **It persists through every layer.** Popping a layer of a Mirage leaves a Mirage underneath.
- It sits on top of a type, so a Mirage Drifter and a Mirage Froth both exist. A Mirage Froth splits into three Mirage Drifters.
- **Look:** it changes the bubble's shape to a little **ghost** (round head, skirt with three points). It keeps the fill, rim and mark, so level and type still read. While hazy it fades and sways.
- **Counter:** lingering zones (foam holds it solid) and burst timing. Zone bugs can aim at a hazy Mirage to lay their patch in front of it.

**Gloop, Skimmer and Mender are built** (21 December 2026); Boomer is not. All three keep their behaviour on every layer, like Mirage, which is a first answer to open question 5. A Gloop joins from round 27, a Skimmer from round 22 and a Mender from round 37 (`specials` in `data/waves.json`); the numbers are in `DEV_NOTES.md`.

### Day and night

The yard moves between day and night. Night is announced and predictable, so the player prepares for it.

- **Cycle:** it follows rounds, not a clock. In every ten rounds, seven are day and three are night. The first night is rounds 18 to 20, then 28 to 30 and so on, so every mode ends on a night. A counter shows how many rounds are left ("Night in 2 rounds"), and night never starts mid-round.
- **Solar eclipse:** rounds 91 to 100 are all night, a shade darker than the ordinary kind, and the HUD says "Eclipse" instead of "Night". It runs on from the night of rounds 88 to 90, so the yard is dark for 13 rounds in a row (88 to 100). Built. It is played in Hard (100 rounds, where it is the last ten) and Impossible (150 rounds); see `docs/BOSS_PLAN.md`.
- **Seeing:** at night a tower cannot **aim** at a bubble it cannot see. Blasts, foam and slime **still hit** unseen bubbles that are caught in them.
- **The player** still sees faint outlines of unlit bubbles.

| Source | At night |
|---|---|
| **Lantern Bug** | A huge lantern (range 400 before upgrades) that lights for all towers and heroes. Its Wildfire path leaves bubbles glowing |
| **Firefly** | A smaller lantern: lights everything in its range, for all towers and heroes |
| **Mosquito, Snail** | See for themselves |
| **Bee** (Homing and Range path, tier 3) | Its goggles become night vision |
| **Vex** | Sees for themselves, and poisoned bubbles glow for everyone |
| **Luna** | Night-glow also lights bubbles inside the aura |
| Everything else, including the other heroes | Needs a bubble to be lit or glowing |

That gives three ways to handle a night: light an area (Lantern Bug, Firefly, Luna), buy bugs that see (Mosquito, Snail, an upgraded Bee) or spread glow (Vex). Lantern Bug is the one to buy before the first night, and Snail the cheapest.

**Bosses** are phased encounters, such as a Storm Cell that spawns Skimmer waves and a Tidal Leviathan that changes behavior as its layers come off. Each boss teaches a counter. **Built:** Storm Cell (round 40), Tidal Leviathan (80, Hard and Impossible), Umbra (120, Impossible) and Mother Bubble, the finale on the last round of every mode. They glow in the dark, a boss that reaches the end ends the run, and the data is in `game/data/bosses.json`. **Challenge rounds** (Rush, Fog, Armour parade) fall on rounds ending in 5 and are named in the sky label the round before; they are in `game/data/challenges.json` and pay a coin bonus when cleared. **Late game:** the late rounds add new layers (see above), Wardens come more often and heavier, and the crowd grows faster after round 50; the numbers are in `game/data/waves.json`. The details and tuning are in `docs/BOSS_PLAN.md`.

## 7. Heroes and gacha

The gacha is **only for heroes**.

- One hero per run, placed once, not sellable. The hero costs coins to deploy (see hero mods for how mods change that cost).
- Heroes level 1 to 20 within a run from time and pops, with abilities unlocking at set levels.
- **Duplicate pulls give stars.** Each hero has its own star count. Stars give **no power**. They are saved per hero and spent on **that hero's skins** once skins are introduced after launch. Until then stars simply accumulate.
- Rarity tiers: Common, Rare, Epic, Legendary. Rarity changes ability variety and ceiling, but a Common hero must still be able to clear every map.
- **Banner:** one permanent banner with all 6 heroes. There is no rotating banner at launch.
- **Pity:** an **Epic or better is guaranteed after 50 pulls**, and a **Legendary is guaranteed after 150 pulls**. Each counter resets when its rarity is pulled (the Epic counter resets on any Epic or Legendary, the Legendary counter resets on a Legendary). Counters are saved with the player's profile. When a guarantee triggers, the hero is picked at random from that rarity.
- **Rates (placeholder):** Common 70%, Rare 26%, Epic 3%, Legendary 1% per pull, before pity.
- There is no duplicate protection. A repeat pull gives a star for that hero.
- **Drop rates are shown in the UI.** Google Play requires odds disclosure for paid random items.
- The first hero is a free tutorial reward.

**Launch ships 7 heroes** (concepts are placeholders):

| Hero | Rarity | Role | Playstyle |
|---|---|---|---|
| **Honey the Worker Bee** | Common (free first hero) | All-rounder | Steady single-target damage at medium range. Active **Sting Barrage** (about every 30 s) fires homing stings at the strongest bubbles on screen. Place her centrally and forget her. Forgiving for beginners and weaker against dense Froth swarms. |
| **Captain Stag** (Stag Beetle) | Rare | Frontline bruiser | Short range, high damage, and immune to Gloop slowing and Boomer stuns. Active **Charge** knocks bubbles back along the track. Place him at a bend or chokepoint. Strong on tight maps and weak where the track is long and open. |
| **Luna the Moth** | Epic | Support, build-around | Low damage of her own. A passive **Night-glow** aura lets nearby towers hit hazy Mirages and boosts Beam and Lingering bugs. Active **Moonlight** makes a zone that slows and reveals bubbles for a few seconds. Place her in the middle of a tower cluster built around Firefly, Spittlebug and Snail. |
| **Vex the Scorpion** | Epic | Damage over time, support | Stings to poison, always picking the unpoisoned bubble in range that is furthest along the track. The poison is permanent: it keeps popping layers until the bubble is gone. Levelling only speeds it up, one layer a second per level (1 at level 1, 20 at level 20); Vex's attack speed and range stay as they are. **No active ability, two passives.** **Softening Venom:** other bugs' hits take 25% more off a poisoned bubble (placeholder). **Night Venom:** poisoned bubbles glow in the dark, so they can be seen at night. Vex also sees at night, so it can find fresh bubbles to sting. Strong beside bugs that hit hard, weak alone against a crowd. |
| **Queen Bee** | Legendary | Coverage, insurance | Stays where she is placed, but her helper bees patrol the whole track and attack anything. Active **Royal Swarm** sends a large wave of bees along the track. Great at catching leaks. Lower single-target damage, so she needs real towers for bosses. |
| **Monarch** (Butterfly) | Legendary | Reactive, high skill | The only hero who can be **moved**. Active **Migration** relocates her to any free spot (long cooldown), and while perched she buffs towers around her. Rewards watching the wave and positioning for what is coming. Weak if left in one place. |
| **Brewster** (Rhino Beetle) | Rare | Money and support | Never fights. After every round he takes 20 coins for each of his levels, for his own player. Bugs beside him hold a beer: +1 layer on every hit their shots land (+2 from level 8, +3 from level 16), nothing on damage over time, so bugs with many small hits gain most. Active **New Seat** moves one of your bugs anywhere. From level 20 a beer never wears off, which rewards moving bugs in and out of his reach. |

Design rule: rarity buys variety and a higher skill ceiling, not raw power. Honey must be able to clear every map and mode. The one-hero, placed-once rule has one exception, which is Monarch. Brewster stays put but can move other bugs.

Two details of Vex's kit are assumed until decided: with the Venom Leap mod the poison leaps no matter what popped the last layer (the poison or a tower), and Vex waits when every bubble in range is already poisoned.

### Hero mods

Each hero has a **base kit** (its attack, its active ability and its passive) and **3 mod slots** that change how that kit works. Mods are chosen on the loadout screen before a match and are locked once the game starts.

- **Slots:** **Attack**, **Ability** and **Passive**. Each slot takes one mod of its own type. Vex has no active ability, so their slots are **Attack**, **Softening Venom** and **Night Venom**.
- **Nothing is unlocked by default.** A new hero plays with its base kit and empty slots.
- **Unlocking:** every hero has its own **hero pop count**. Reaching a threshold unlocks the next mod for that hero. Mods are earned only. They are never bought, never gacha and never tied to hero stars.
- **What counts as a hero pop:** a pop is credited to the hero when the hero **landed the pop** or **caused it**. A bubble pop is caused by the hero when:
  - the hero's own attack, summon or ability killed it (including Queen Bee's helper bees and Honey's barrage)
  - a tower under one of the hero's **buffs** killed it (for example Luna boosting a Firefly, or Monarch's perch buff)
  - a bubble under one of the hero's **slows, reveals or other debuffs** was killed by anything (for example a bubble slowed by Moonlight)
  - Each popped layer credits the hero at most once, and the effect must be active at the moment of the pop. The Drifters a Froth splits into are separate bubbles.
  - Every pop still counts toward the global pop count for unlocking new bugs, whether or not a hero is credited.
- **Mods change behavior, not just numbers.** A mod might make stings pierce, turn a barrage into a slow zone or let the hero be moved. Every mod is a sidegrade with a trade-off, so no mod is strictly better.
- **Mods raise the hero's deploy cost.** Every mod has a **weight** (1 for a mild mod, 2 for a strong mod, 3 for a very strong mod), set in its data. The hero's deploy cost is:
  `base hero cost × (1 + 0.10 × total weight of equipped mods) × mode cost multiplier`
  With three weight-3 mods that is +90%. The 0.10 step is a placeholder to tune. A strong loadout costs more coins to put down, so it comes online later in the game. This keeps loadouts a real choice rather than "equip the best".
- **Not required.** Base heroes must still clear the maps. Mods add variety and personal style.
- **Launch scope:** 3 mods per slot per hero, so 9 mods per hero and 54 across the six heroes. This is a lot of content, so the vertical slice builds the system with only a few mods.
- Players can save loadout presets per hero (a nice-to-have, not a launch blocker).

Unlock threshold (placeholder, to be tuned after measuring how many pops a typical game gives): a hero's first mod in each slot opens at 1,000 hero pops. Later mods are planned at around 5,000 and 15,000.

**Built: one mod per slot for each hero.** The other two per slot are not designed yet. Every mod has to change where the hero goes or how it is played, and give something up. The numbers are in `data/heroes.json`.

| Hero | Slot | Mod | What changes | Gives up | Weight |
|---|---|---|---|---|---|
| **Honey** | Attack | **Lance Sting** | A heavy sting flies straight through a whole line of bubbles. | Homing and attack speed | 2 |
| **Honey** | Ability | **Honey Pot** | Tap a spot to drop a sticky pool that slows bubbles. | The barrage's damage | 2 |
| **Honey** | Passive | **Hive Mind** | Bees near her attack faster. | Some of her own attack speed | 1 |
| **Captain Stag** | Attack | **Full Circle** | He swipes all the way around and catches more bubbles. | A layer of popping power | 2 |
| **Captain Stag** | Ability | **Jaw Lock** | Strips every layer off the toughest bubble in reach. | Charge's knockback and crowd damage | 2 |
| **Captain Stag** | Passive | **Momentum** | Attacks faster the longer he keeps hitting. | Slower when starting cold, and Thick Shell | 2 |
| **Luna** | Attack | **Dazzle Dust** | Her dust stops each bubble briefly, once. | All her attack's popping | 2 |
| **Luna** | Ability | **Full Moon** | Lights the whole yard and holds every Mirage solid for a few seconds. | The aimed pool and its slow | 2 |
| **Luna** | Passive | **Shared Glow** | Every bug in her glow attacks faster, and can still hit hazy Mirages. | The bigger boost for Firefly, Lantern Bug, Spittlebug and Snail | 2 |
| **Vex** | Attack | **Twin Sting** | Stings two bubbles at once. | Half the poison's speed | 2 |
| **Vex** | Softening Venom | **Venom Leap** | Poison jumps to another bubble when its host is gone. | The extra damage from Softening Venom | 2 |
| **Vex** | Night Venom | **Numbing Venom** | Poisoned bubbles move slower. | Poisoned bubbles no longer glow at night | 3 |
| **Queen Bee** | Attack | **Royal Guard** | Her helpers stay close and attack together. | Patrolling the whole track | 1 |
| **Queen Bee** | Ability | **Royal Decree** | Every bug in the yard attacks faster for a short time. | The swarm | 3 |
| **Queen Bee** | Passive | **Hive Tax** | Bubbles her bees pop pay half as many coins again. | One helper | 2 |
| **Monarch** | Attack | **Wing Gust** | Gusts push bubbles back along the track. | All her attack's popping | 2 |
| **Monarch** | Ability | **Strafing Run** | Migration damages everything along her flight path. | A longer cooldown | 2 |
| **Monarch** | Passive | **Fresh Landing** | Bugs where she lands get a big boost that fades until she moves again. | The steady perch boost | 2 |
| **Brewster** | Takings | **Tip Jar** | Bugs holding his beer pay 20% more coins for what they pop. | Half of his takings | 2 |
| **Brewster** | Ability | **Last Orders** | Every bug in the yard gets a beer for a few seconds. | Moving bugs | 2 |
| **Brewster** | Passive | **Double Shot** | His beers add one more layer. | A third of their reach | 2 |

### Currencies

| Currency | Earned by | Spent on |
|---|---|---|
| **Coins** | Playing waves (in run only) | Towers and upgrades |
| **Nectar** | Medals, daily rewards, first clears, **or purchased** | Hero banner pulls |

Nectar is both earnable and purchasable, so a free player can progress at a slower pace.

A pull costs **100 Nectar**, and a 10-pull costs **900 Nectar**. Free Nectar income (medals, daily rewards, first clears) is tuned so a free player can afford about one 10-pull after a week of regular play. At that rate, the Epic guarantee (50 pulls) takes about 5 weeks and the Legendary guarantee (150 pulls) about 15 weeks for a free player. The income numbers are placeholders to tune.

### Time manipulation pack

A one-time purchase in the Bar that adds pause and 2x speed to matches. It is free while the game is a demo.

### Ads

- The game has ads. An **ad is shown after each game** (at the end of a finished run, win or lose). It is never shown mid-game, so rounds are not interrupted.
- **Rewarded ads:** optional, for bonus Nectar. The player always chooses to watch.
- **Remove ads:** a paid purchase that removes the after-game ads. Rewarded ads stay available because the player opts in to them.
- Ads use Google's AdMob SDK through a Godot Android plugin, added in the production phase.
- Families and age-rating rules must be checked before release.

### Art direction

- Chunky, rounded cartoon bugs with big eyes, thick outlines and bright flat colors.
- Each bug must be recognizable by silhouette at phone size.
- Each upgrade path adds a visible change (new wings, armor, colors). Tier 6 is a clear final form.
- Placeholder art (simple shapes and flat colors) is used until the gameplay is proven. Final art comes later.

## 8. Technical plan

Chosen from what is installed on this PC:

| Item | Found |
|---|---|
| Engine | Godot Engine (Mono) **4.5.1** (winget install) |
| Export templates | 4.5.1.stable.mono installed |
| Android SDK | `%LOCALAPPDATA%\Android\Sdk` (build-tools 34 to 36, platforms 35 and 36, emulator, API 35 image) |
| JDK | Eclipse Adoptium 21 |
| Debug keystore | present |
| Also present | .NET SDKs 8.0 and 9.0, Node 20, Git, VS Code |

Not found: Unity, Unreal, or any other engine.

**Language: C#.** The installed Godot build is the Mono edition, and a .NET 8 SDK (8.0.416) is present alongside .NET 9, so C# is ready. C# gives strong typing for the data-heavy tower, upgrade and wave systems. The risk is that Godot's Android export for C# is less mature than GDScript's, so the first scaffolding step must **prove an Android export** (a blank C# scene that builds and runs on the emulator) before any gameplay is built.

**Conventions**
- Landscape, base resolution 1920x1080, stretch mode `canvas_items`, Mobile renderer.
- All content is data-driven: towers, upgrades, bubbles, waves, maps, modes, heroes and hero mods live in `data/` as `.tres` resources or JSON. Balancing is editing data, not code.
- Hero mods are built as composable modifiers on the hero's attack, ability and passive (stat changes plus behavior flags). That keeps mods data-driven, and the hero kit must be designed with hooks for them from the start.
- Hero pop credit is tracked by tagging buffs and debuffs with their source hero. When a bubble dies, the game checks the killer and the bubble's active effects for a hero tag and credits that hero once. This must be designed in from the start, because retrofitting it is hard.
- Maps use a path (waypoints or `Curve2D`) plus a placement mask.
- Local save file first. A server is not needed for the first release.
- Billing through Google Play Billing, added late.

**Planned layout**
```
BubbleDefense/
  project.godot
  docs/            design docs
  data/            towers, bubbles, heroes, maps, modes
  scenes/          gameplay, ui, meta
  scripts/         game logic
  assets/          art, audio
```

## 9. Build phases

0. **Android export proof:** a blank C# Godot project exported and run on the emulator.
1. **Vertical slice:** 1 map (Lawn), 4 bugs (Bee, Bombardier Beetle, Spittlebug, Dragonfly), 3 bubble types (Drifter, Froth, Mirage), 1 hero with the mod system and 3 example mods, 20 rounds, all four modes' cost scaling working, upgrades with point buy.
2. **Meta layer:** save system, hero collection screen, hero mod screen, hero select, banner with pity (offline and local).
3. **Content:** 6 to 8 maps over 4 tiers, all 9 bugs, all 7 bubbles, bosses, 6 heroes.
4. **Production:** UI polish, audio, tutorial, analytics, Play Billing, AdMob ads.
5. **Android release:** closed test, balance from data, launch.

## 10. Open questions

Resolved: gacha pity is Epic or better at 50 pulls and Legendary at 150; a pull costs 100 Nectar (900 for ten); duplicates give per-hero stars spent on skins later; one permanent banner; hero pop credit rules are confirmed; Impossible mode has 150 rounds; heroes have 3 equipable mod slots (Attack, Ability, Passive); mods unlock from hero pops, which credit the hero when it lands or causes the pop; stronger mods raise the hero's deploy cost; point buy is a per-tower budget; all 9 launch bugs are unlocked and later bugs unlock by lifetime pop count (every layer counts; thresholds set later); an ad shows after each game; rewarded ads and remove-ads are both in; 6 launch heroes confirmed; day and night is planned (section 6); C#; first post-launch bugs deferred.

1. **Hero numbers.** Playstyles are drafted in section 7. Exact numbers (damage, cooldowns, level unlocks, base deploy cost, mod weights and thresholds) will be set during the vertical slice.
2. **Pull rates.** The placeholder rates are Common 70%, Rare 26%, Epic 3% and Legendary 1%. Are they acceptable?
3. **Free income speed.** With a 10-pull per week for free players, the Legendary guarantee takes about 15 weeks. Do you want free income faster than that?
4. **Skin star prices and skin count.** To decide when skins are introduced.
5. **Layered specials.** Should Gloop, Boomer, Skimmer and Mender keep their behavior on every layer (like Mirage), or lose it when the outer layer pops (like Froth)?
6. **Boss layers.** How should a boss with hundreds of layers show its progress without a health bar?
7. **Pop thresholds.** Pops now count layers, so hero mod and bug unlock thresholds need retuning.
8. **Reading levels without colour.** Within a group of five the level shows by colour alone. Should colour-blind players get an option that adds pips or a number?
9. **Layer counts for 20 layers.** Tower hits (1 to 4 layers) were set when bubbles were shallow. Upgrades and costs need tuning so late waves can be cleared.
