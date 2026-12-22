# Bubble Defense: Towers (v0.1)

All numbers are **placeholders at Medium mode** and live in data files, never in code. This document designs the nine launch bugs and the Lantern Bug: what each does, how it plays, its 18 upgrade tiers, how it looks, and how it moves. Art prompts are in `docs/ART_PROMPTS.md`, Phase H.

## 1. Ground rules

### Camera and art direction

- The map is seen **from directly above** (top-down), like a garden photographed from a ladder. Bugs are drawn the same way, so a tower can rotate to face its target.
- Every bug sprite is drawn **facing up** (head at the top of the image, tail at the bottom). The game rotates the sprite toward its target.
- Bugs keep big eyes and chunky, rounded shapes so they stay readable at about 48 dp on a phone.
- The Home screen stays a three-quarter view. That is a menu, not the map.

### Placement

Free placement (see `GAME_DESIGN.md`, section 5). Each bug has a **footprint** circle:

| Footprint | Radius (map units) | Bugs |
|---|---|---|
| Small | 36 | Bee, Mosquito |
| Medium | 42 | Spittlebug, Snail, Cricket, Firefly, Dragonfly, Lantern Bug |
| Large | 48 | Bombardier Beetle, Praying Mantis |

Map units are the 1870 x 841 map image. The live numbers are in `game/data/towers.json`; where they differ from the table in section 2 (footprints, Beetle range 270 with minimum 80, Mantis range 150, Snail range 170), the file wins.

A standard track is 90 units wide. A standard bubble is 40 to 70 units across.

### Night

At night a bug can only aim at bubbles it can see (see `GAME_DESIGN.md`, section 6). The Lantern Bug and Firefly light everything in its range for everyone, Mosquito and Snail see for themselves, and Bee gains night vision at tier 3 of Homing and Range. Every other bug needs the bubble to be lit or glowing.

### Targeting modes (every attacking tower)

**First** (default), **Last**, **Strong** (most layers), **Close** (nearest the tower). Mosquito also has **Mender** priority from its upgrade path. Lingering and Control towers aim at the best spot on the track, not a bubble. The Cricket does not target.

Built: the card of the Bee, Beetle, Firefly, Mosquito, Mantis, Weevil, Tumblebug, Atlas Moth and Ladybird has a **Target** button that steps through the modes. The Spittlebug, Snail, Dragonfly, Lantern Bug, Cricket and Garden Spider have none. Buying Hunter turns a Mosquito to Mender priority.

### Costs and selling

Placeholder base costs below are at Medium. The mode multiplier (x0.85, x1.00, x1.10, x1.25) applies to placement and every upgrade. Starting cash is 800 in every mode.

Upgrade tiers 1 to 3 cost a share of the tower's base cost: **T1 40%, T2 60%, T3 140%.** Tiers 4 to 6 are priced bug by bug (`late` in `towers.json`), steeply, so late-game coins have somewhere to go. In return every hit of a bug strips more once any path reaches tier 4, 5 or 6 (`lateBoost`; the bonus does not add up across paths). Selling returns 70% of everything spent.

| Bug | T4 | T5 | T6 | Hits at T4 / T5 / T6 |
|---|---|---|---|---|
| Bee | 1,500 | 5,000 | 25,000 | +10% / +15% / +25% |
| Snail | 1,500 | 4,500 | 20,000 | +10% / +15% / +25% |
| Spittlebug | 2,200 | 6,500 | 24,000 | +10% / +15% / +25% |
| Dragonfly | 2,500 | 7,500 | 28,000 | +10% / +15% / +25% |
| Garden Spider | 2,500 | 7,500 | 28,000 | +10% / +15% / +25% |
| Ladybird | 2,500 | 8,000 | 30,000 | +10% / +15% / +25% |
| Cricket | 3,500 | 11,000 | 45,000 | +10% / +15% / +25% |
| Bombardier Beetle | 4,500 | 14,000 | 55,000 | +10% / +25% / +50% |
| Weevil | 4,500 | 14,000 | 55,000 | +10% / +25% / +50% |
| Tumblebug | 5,000 | 15,000 | 60,000 | +10% / +25% / +50% |
| Lantern Bug | 5,000 | 16,000 | 65,000 | +10% / +25% / +50% |
| Atlas Moth | 8,000 | 25,000 | 100,000 | +15% / +35% / +75% |
| Praying Mantis | 8,500 | 27,000 | 105,000 | +15% / +35% / +75% |
| Firefly | 9,000 | 30,000 | 110,000 | +30% / +70% / +200% |
| Mosquito | 10,000 | 32,000 | 120,000 | +15% / +35% / +75% |

The Lantern Bug's Wildfire capstone costs 80,000.

### Upgrade rules (from the design doc)

Three paths of six tiers, a 9-point budget, tiers bought in order, one tier 6 of each bug type per run. The best a bug can reach is 6/3/0. Capstones (tier 6) are written below as first drafts and are tuned after the first four bugs are playable.

**Buffs from several Crickets:** only the strongest of each buff kind applies fully. The others add 25% of their value.

### How upgrades look

Each bug is a base body plus **three parts, one for each path**. Buying a tier redraws only that path's part, so any mix of paths can be read straight off the tower.

| Bug | Path 1 changes | Path 2 changes | Path 3 changes |
|---|---|---|---|
| Bee | Neck scarf and stripes on the abdomen | Stinger | Antennae and goggles |
| Bombardier Beetle | Tail bulb | Pods on the wing cases | Barrels |
| Spittlebug | Nymph's headgear | Acid on the foam mound | Water around the mound |
| Firefly | Lantern | Antennae lamps | Wings |
| Lantern Bug | Lantern head | Wings | Flames at the tail |
| Dragonfly | Frost on the head | Wings | Tail |
| Mosquito | Scope | Needle | Sash, quiver and cape |
| Cricket | Bow tie and hat | Speaker wings | Coins at the tail |
| Praying Mantis | Blades on its back | Scythe arms | Headband and third eye |
| Snail | Slime trail | Shell | Moss and mushrooms on the head |

### Common numbers used below

| Term | Meaning |
|---|---|
| Range | Radius in map units |
| Rate | Attacks per second |
| Layers | Layers one hit strips (see `GAME_DESIGN.md`, section 6). Bugs deal no health damage. Where a hit is a fraction, the parts build up into whole layers |
| Pierce | Number of bubbles one projectile can pass through |

---

## 2. Roster at a glance

### Roles

| Role | Bugs | What it means |
|---|---|---|
| Opener | Bee, Snail, Spittlebug | Cheap enough to start a run with. Lower ceiling against big late crowds |
| Mid | Bombardier Beetle | Bought second: too dear to open with alone. Clears crowds |
| Late | Firefly, Mosquito, Mantis | Expensive and weak when poor. Highest ceiling once upgraded |
| Support | Cricket, Dragonfly (Snail and Spittlebug too) | Worth a spot beside damage bugs, not alone |

Check changes with `--sim=bench` (see `DEV_NOTES.md`). Every area attack has a **pierce** count: the most bubbles one blast, pulse, sweep or patch can hit, those furthest along first. The upgrade card shows it, and upgrades that raise it say so. A Cricket's Sound Barrier adds 3.

| Bug | Pierce at the start | Upgrades that raise it |
|---|---|---|
| Bombardier Beetle | 6 per blast (mini bombs half) | Wide Spray +1, Big Bladder +1, Mega Bladder +2, Volcanic Vent +7, Carpet +2, Barrage +4, Hot Barrels +2, Gatling Mortar +3 |
| Spittlebug | 6 per puddle | Wide Puddle +1, Deep Foam +3, Burning Foam +2, Acid Rain +15, Splash Zone +2, Flood +8 |
| Dragonfly | 9 per pulse | Winter +3, Glacier +3, Gale Force +2, Hurricane +4, Storm Front +14, Wide Pulse +2, Cyclone +4, Eye of the Storm +8 |
| Praying Mantis | 6 per sweep, or per turn of each blade | Whirl Dance +2, Longer Arms +1, Wide Arc +1, Reach +1, Scythe +1, Reaper's Circle +11, Vortex +2 |
| Snail | 5 per patch | Swamp +2, Mire +3, Poison Bog +2 |

Slime and foam **slow** any number of bubbles: pierce only limits their damage. The Firefly counts **beams** instead (Aurora 12) and keeps 3 bubbles burning at once (Heat Haze 11). A burn jumps once, to at most 2 bubbles.

| Bug | Type | Footprint | Base cost | Range | Rate | Layers | Job |
|---|---|---|---|---|---|---|---|
| Bee | Bolt | Small | 200 | 230 | 1.4 | 1 | Cheap, reliable single target |
| Bombardier Beetle | Burst | Large | 520 | 260 (min 60) | 0.7 | 3 | Area blasts, anti-Froth |
| Spittlebug | Lingering | Medium | 400 | 220 | 0.4 | 0.5 layers/s | Foam that forces Mirage solid and boosts damage |
| Firefly | Beam | Medium | 800 | 240 | continuous | 1.5 layers/s, ramps to x3 | Boss and tank melter |
| Dragonfly | Control | Medium | 450 | 200 | 1 pulse per 2 s | slow 25% | Slows, pushes back, stops Skimmers |
| Mosquito | Bolt | Small | 1000 | 520 | 0.75 | 4 | Long-range sniper |
| Cricket | Support | Medium | 500 | 200 aura | none | none | Buffs rate, range or income |
| Praying Mantis | Burst | Large | 850 | 120 | 0.8 sweeps | 2 | Close sweep, pulls bubbles in |
| Snail | Lingering | Medium | 250 | 160 | 0.3 | slow 30% | Slime patches that slow or trap |

**Who answers which bubble:**

| Bubble | Best answers |
|---|---|
| Drifter | Bee, anything |
| Froth | Bombardier Beetle, Praying Mantis |
| Mirage | Spittlebug (forces solid), Firefly, Beetle timing |
| Gloop | Mosquito (kill it before it reaches towers), Bee homing |
| Boomer | Spread towers, Mosquito and Bee range |
| Skimmer | Dragonfly (Gale path), Snail, towers near the end of the track |
| Mender | Mosquito (Marksman path), Firefly focus |

---

## 3. The bugs

Each table lists **T1 to T6** per path. Effects are cumulative unless they say otherwise. "Cap" marks the tier 6 capstone.

### 3.1 Bee (Bolt)

**Role.** The cheap workhorse you place first and keep adding. Fast stings, short to mid range, weak against crowds on its own.

**Look.** A slim scout bee with a pointed abdomen, a tiny stinger, and big friendly eyes. Yellow and dark brown, wings blurred in motion. Smaller than the hero Honey, who is a round worker bee.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Rapid Stings** | Quick Wings: +25% rate | Twin Sting: 2 stings per shot | Buzz Saw: +30% rate | Hail: 3-sting fan | Frenzy: +40% rate | **Stinger Storm:** 5-sting fan, +50% rate again |
| **2. Piercing Stings** | Sharp Tips: pierce 2 | Barbed: +1 layer | Long Lance: pierce 3 | Lancer: pierce 4 | Skewer: pierce 5, +1 layer | **Impaler:** pierces all; strips more layers with each bubble hit |
| **3. Homing and Range** | Keen Eyes: +15% range | Homing: never misses | Scout Flight: +25% range | Tracker: re-aims after a miss | Hawk Eyes: +40% range | **Hawk Swarm:** each volley hits every bubble in range |

**Evolved forms.** Rapid: wings a blur, racing stripes, a second pair of small stingers. Piercing: a long silver spear-stinger. Homing: goggles, big wings, glowing antenna tips.

### 3.2 Bombardier Beetle (Burst)

**Role.** The area-damage anchor. Lobs bombs from its tail. Has a minimum range, so it cannot hit what is right next to it. Best against Froth.

**Look.** A rounded beetle with an orange head and thorax and dark teal-black wing cases. The tail tip points up like a turret and glows when it fires.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Bigger Blast** | Wide Spray: +20% radius | Hot Acid: +1 layer | Big Bladder: +15% radius | Shockwave: blast knocks back slightly | Mega Bladder: +15% radius | **Volcanic Vent:** bigger blast leaves a burning ring for 3 s |
| **2. Cluster Bombs** | Twin Pods: 2 bombs | Cluster: bomb splits into 3 | Seeker Pods: minis seek bubbles | Carpet: splits into 5 | Pod Factory: splits into 6 | **Barrage:** each shot scatters 6 minis along the track |
| **3. Rapid Mortar** | Quick Reload: +25% rate | Twin Tubes: alternating fire | Auto Loader: +50% rate | Rolling Fire: +100% rate | Hot Barrels: +1 layer | **Gatling Mortar:** near-constant small blasts |

**Evolved forms.** Bigger Blast: swollen red-hot abdomen. Cluster: abdomen with several small nozzles. Rapid: twin tail cannons with smoke puffs.

### 3.3 Spittlebug (Lingering)

**Role.** Does not pop much on its own. Spits foam onto the track. Any bubble standing in foam is **wet**: a Mirage cannot turn hazy, and wet bubbles lose **15% more layers from every tower.** Pairs well with everything, and is the Mirage answer.

**Look.** A small green nymph sitting inside a mound of white foam, with big eyes peeking over the top. Seen from above it is a fluffy round mound with two eyes.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Slippery Foam** | Wide Puddle: +25% radius | Slick: slows 45% | Long Lasting: +50% duration | Ice Rink: slows 55% | Deep Foam: +50% radius | **Foam Party:** puddles also form further along the track; slows stack |
| **2. Corrosive Foam** | Sour Spit: +1 layers/s | Acid Bite: wet bonus +25% | Burning Foam: +0.25 layers/s | Etch: wet bonus +40% | Dissolve: Menders cannot regrow layers in foam | **Acid Rain:** foam rains over the whole range; does not slow |
| **3. Flood Puddles** | Big Spit: 2 puddles | Overflow: puddles merge, bigger | Splash Zone: +1 puddle | Quick Spit: +50% rate | Tidal: puddles slowly spread | **Flood:** a river of foam covers the track in range for 6 s |

**Evolved forms.** Slippery: glossy, shiny foam with teal highlights. Corrosive: yellow-green acid foam with fizzing bubbles. Flood: a bigger mound with water pooling around it and small leaves floating.

### Lantern Bug (added after launch design)

**Role.** The night specialist: a huge light that every bug can use, with weak but wide damage of its own. Cost 600, medium footprint, range 400 (light and attack are the same circle). Every 1.5 s it flashes, stripping 1 layer from up to 4 bubbles.

**Look.** A big hollow head drawn as a glowing paper lantern over folded violet wings.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Far Light** | Bright Wick: +10% range | Clear Glass: +15% range | Tall Lamp: +20% range | Mirror: +20% range | Searchlight: +30% range | **Harvest Moon:** lights and reaches the whole map |
| **2. Bright Flash** | Hot Flame: flashes 20% faster | Sharp Light: 2 layers | Wide Flash: hits 8 | Glare: 3 layers | Sunburst: much faster, hits 15 | **Supernova:** every 10 s strips 10 layers from all in range |
| **3. Wildfire** | Kindle: flashed bubbles burn 0.5 layers/s for 3 s and glow | Dry Tinder: burns 5 s | Lasting Glow: once burned, glows until popped | Hot Embers: 1 layer/s | Ring of Fire: everything in the light catches | **Wildfire** (80,000, above the usual tier 6): fire strips 3 layers/s, spreads and never goes out |

A glowing bubble can be aimed at in the dark after it leaves the light.

### 3.4 Firefly (Beam)

**Role.** A steady beam of light that **ramps up** the longer it stays on one target. Resets when it changes target. Excellent against tanks and bosses, poor against fast swarms.

**Look.** A dark slim body with a large glowing lantern abdomen in warm gold-green, long antennae and small glassy wings.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Focus** | Brighter Glow: +1 layers/s | Lens: ramps faster | Pinpoint: max ramp x4 | Hold Fast: keeps ramp 1 s after a kill | Laser Focus: +6 layers/s | **Solar Core:** +8 layers/s, ramp to x10, beam pierces to a second bubble |
| **2. Multi-beam** | Second Spark: 2 targets | Three Lights: 3 targets | Wide Glow: +20% range | Fanned: 5 targets | Constellation: +3 layers/s per beam | **Aurora:** beams 12 bubbles at once, +6 layers/s each |
| **3. Heatwave** | Warm Light: burn 1 layers/s for 3 s | Hot: burn 2 layers/s | Spread Fire: burn jumps to nearby bubbles | Scorch: burn 4 layers/s for 5 s | Wildfire: bigger spread radius, +1 beam | **Heat Haze:** keeps 11 bubbles near the tower alight; no aiming |

**Evolved forms.** Focus: a single big lens-like glowing abdomen. Multi-beam: a three-lobed glow with extra glowing antennae. Heatwave: orange-red hot glow with a heat shimmer.

### 3.5 Dragonfly (Control)

**Role.** Controls the pace of the fight. Sends a pulse every 2 s that slows bubbles in range. Upgrades add pushback and damage. It is the Skimmer answer.

**Look.** A slender emerald-teal body with two pairs of long, clear wings and big wrap-around eyes.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Deep Chill** | Cool Breeze: slow 35% | Frost Wings: slow 45%, lasts longer | Winter: slow 55% | Deep Freeze: 0.5 s freeze on pulse | Glacier: slow 65%, 0.8 s freeze | **Absolute Zero:** every few pulses freeze 2.5 s; bosses are only slowed |
| **2. Gale** | Gust: pushback 20 | Strong Gust: pushback 40 | Gale Force: pushback 70 | Skimmer Stopper: Skimmers cannot blink in range | Hurricane: pushback 100, +range | **Storm Front:** a constant wind belt; bubbles drift backward |
| **3. Whirlwind Pulse** | Faster Pulse: -25% interval | Wide Pulse: +25% radius | Twin Pulse: 2 pulses per cycle | Spiral: pulses do 0.4 layers | Cyclone: +radius | **Eye of the Storm:** a constant spinning pulse that drags bubbles to the centre and cuts deeper |

**Evolved forms.** Deep Chill: frosted ice-teal wings and white tips. Gale: oversized wings with wind streaks. Whirlwind: a spiral pattern on the wings and a small swirl ring.

### 3.6 Mosquito (Bolt)

**Role.** The long-range sniper. A slow, hard-hitting needle that reaches most of the map. Strong against bosses and Gloop, and has a path built to hunt Menders.

**Look.** A tiny, thin body with a long proboscis pointing forward like a lance, long legs, and a big expressive eye.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Eagle Eye** | Long Needle: +20% range | Scope: +30% range | Aim True: +1 layer, pierces 2 | Hawk Sight: +50% range and rate | Spotter: +10% to its target, pierces 4 | **Sniper Nest:** whole map; 15 layers, pierces 10, fires twice as fast |
| **2. Heavy** | Fat Needle: +2 layers, pierces 2 | Heavy Hit: 0.5 s stun, pierces 3 | Boss Bane: +100% vs bosses, pierces 4 | Armour Piercer: ignores Gloop slow | Titan Needle: +6 layers, pierces 6, +25% rate | **Harpoon:** 16 layers, pierces 10, pins for 2 s, fires twice as fast |
| **3. Marksman** | Hunter: Mender priority mode | Quick Draw: +50% rate | Mender Hunter: triple layers off Menders | Priority Mark: +25% from all, pierces 5 | Double Tap: 2 shots, +100% rate | **Execution:** pops any non-boss bubble of level 2 or lower outright, +3 shots, +8 layers |

**Evolved forms.** Eagle Eye: a big scope-like eye. Heavy: a thicker body and a large needle. Marksman: a tiny feathered hunter's cap and a fine needle.

### 3.7 Cricket (Support)

**Role.** Does not attack. Buffs the towers in its range. The upgrade path decides which buff.

**Look.** An olive-brown cricket with big back legs, long antennae and wings raised as if singing. Faint musical swirls rise from it.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Chorus (fire rate)** | Hum: +20% rate | Harmony: +30% | Chorus Line: +40% | Crescendo: +50% | Symphony: +70% | **Orchestra:** +110% rate, and a free extra shot every 5th attack |
| **2. Resonance (range)** | Echo: +8% range | Deep Echo: +12% | Amplify: +16% | Reverb: +20%, projectiles +20% speed | Resonance: +25% | **Sound Barrier:** +40% range, +3 pierce for towers in range |
| **3. Serenade (coins)** | Coin Song: +5% pop income | Tip Jar: +8% | Ballad: +12% | Encore: a round-end bonus | Platinum: +16% | **Golden Concert:** pays 250 coins each round per tower in range |

**Evolved forms.** Chorus: a small band of musical notes circling it. Resonance: large wings that look like speaker membranes, with sound rings. Serenade: a warm gold sheen and tiny coin sparkles.

### 3.8 Praying Mantis (Burst)

**Role.** A close-range area fighter that sweeps blades around itself. Great at a track corner, risky for anything with long range. Its tornado path pulls bubbles into the blades.

**Look.** A bright leaf-green mantis with a triangular head, big eyes and two folded scythe arms held up in front.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Orbit Blades** | Spinning Blade: 1 blade orbits | Two Blades | Faster Orbit: +40% speed | Four Blades | Whirl Dance: +1 layer | **Blade Storm:** 6 blades constantly cut anything they touch |
| **2. Wide Sweep** | Longer Arms: +20% range | Wide Arc: full-circle sweep | Double Sweep: 2 per attack | Reach: +40% range | Scythe: +2 layers | **Reaper's Circle:** a giant sweep that also slows |
| **3. Tornado** | Draft: pulls bubbles slightly | Swirl: stronger pull | Tornado Arms: pull plus a few layers | Vortex: stronger pull, +range | Maelstrom: even stronger pull | **Eye of Green:** pulls each bubble to the centre, holds it 1.5 s and cuts much deeper |

**Evolved forms.** Orbit: golden glinting forearms with small blades. Wide Sweep: huge spread scythes. Tornado: green-white spiral wind around the arms.

### 3.9 Snail (Lingering)

**Role.** The cheap slow-down. Leaves a slime patch on the track that slows bubbles, no damage at first. The path decides whether it glues, traps, or poisons.

**Look.** A friendly round snail with a swirled shell, eye stalks and a shiny slime trail behind it.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Sticky** | Gooey: slow 40% | Tacky: patch lasts +50% | Tar: slow 50% | Glue Trap: 0.5 s stop on entry | Cement: slow 60% | **Superglue:** each bubble is stuck 3 s the first time it enters |
| **2. Sinkhole** | Pit: patch pulls to the centre | Deepening: stronger pull | Sink: traps for 1 s | Quicksand: traps 1.5 s, then slows | Abyss: +radius | **Bottomless:** sends non-boss bubbles back 40% of the track (10 s cooldown) |
| **3. Bog** | Mud: 1 layer/s | Peat: 1.5 layers/s | Swamp: 2 layers/s, bigger | Toxic: poison lasts 1 s after leaving | Mire: +radius | **Poison Bog:** the patch grows over time; its layers/s rises; patches stack |

**Evolved forms.** Sticky: an amber glossy shell dripping glue. Sinkhole: an earthy shell over a dark swirl. Bog: a mossy shell with tiny mushrooms and green slime.

---

## 4. Animation

Each bug is a small set of **layers** that the game animates with Godot tweens and an `AnimationPlayer`. There are no frame-by-frame sprite sheets. This keeps the art cost low and the animation smooth at any size.

### Layers per bug

| Layer | Rotates to face the target? | Notes |
|---|---|---|
| `shadow` | No | Soft dark ellipse under the bug. Made in code. |
| `body` | **Yes** | The main sprite (base or evolved form). Faces up. |
| `wings` | Follows body | Only for Bee, Firefly, Dragonfly, Mosquito. Drawn separately so they can flutter. |
| `fx` | No | Muzzle flashes, glow, tier-6 aura. Made from particles and shader. |
| `ring` | No | Range circle and selection ring. Made in code. |

### Animation states (every bug)

| State | What happens |
|---|---|
| **Idle** | A slow 2% breathing scale and a tiny sway. Wings flutter (wings layer scale-Y 0.85 to 1.0 at 14 Hz). Cricket antennae twitch. |
| **Aim** | The body turns toward the target with a smooth ease (about 0.12 s), with a small overshoot. |
| **Attack** | A quick squash and stretch on the body (0.08 s), a recoil kick backward, an effect spawned, and a brief flash. Specific per bug, see below. |
| **Place** | Drops in from above: scale 1.4 to 1.0 with a bounce, a puff of dust, and the range ring fades in. |
| **Upgrade** | A bright pulse, the body pops to x1.2 then settles to the new form, with sparkles in the path colour. |
| **Selected** | A glowing ring and a small hop. |
| **Stunned** (Boomer wave) | The body shakes, wings stop, a small ring of stars turns above it. |
| **Slowed** (Gloop on it) | A green slime blob on the body and animation speed x0.6. |
| **Sell** | Shrinks to nothing with a poof and a few coins popping out. |

### Per-bug attack animation

| Bug | Attack animation |
|---|---|
| Bee | The abdomen flicks down and a sting darts forward. Wings buzz harder (x1.5 frequency) for 0.15 s. |
| Bombardier Beetle | The tail tip lifts, glows orange, and a bomb pops out with a puff of smoke. The body kicks back. |
| Spittlebug | The foam mound swells, the nymph's eyes squint, and a glob of foam arcs to the track and splats into a puddle. |
| Firefly | The abdomen glows brighter (the glow grows with the ramp), and a beam line shimmers to the target. Beam width follows the ramp. |
| Dragonfly | Wings spread wide and a ring pulse expands to the range edge, with wind streaks. |
| Mosquito | A quick pull-back, then the proboscis snaps forward and a thin needle streaks out with a tiny flash. A long, slow reload bob. |
| Cricket | Back legs rub, small musical notes float up, and a faint ring pulses out to the buffed towers. Buffed towers show a small up arrow in the buff colour. |
| Praying Mantis | The arms cock back, then a bright crescent sweep spins around the bug. Orbit blades circle continuously. |
| Snail | The head lifts, a slime glob arcs to the track and spreads into a shiny patch. The shell wobbles. |

### Effects sprites needed (small, shared)

Sting dart, bomb with a spark, mini-bomb, foam glob, foam puddle, light bead and beam glow, wind swirl ring, needle, music notes and ring, blade crescent, slime glob and slime patch, pop sparkles, and a buff arrow. Most of these are drawn by code (lines, circles, particles). The ones that need a painted look are in the effects sheets in `ART_PROMPTS.md`.

### Performance rules

- Pool projectiles and effects, never create them in the middle of a wave.
- At most about 40 active particle emitters on screen. Beyond that, effects are simplified.
- The "Remove animations" setting turns off breathing, wing flutter and decorative particles and keeps only what gameplay needs (attack flashes, buff arrows).

---

## 5. Art: drawn as vector shapes by Claude (decision)

The tower art is **not** generated as images. All 36 forms (9 bugs x base + 3 paths) are drawn as layered SVG shapes by the generator in `tools/towers/` (`lib.js`, `bugs1.js`, `bugs2.js`, `build.js`) and animated in code. Run `node tools/towers/build.js` to rebuild:

- `game/assets/towers/<bug>-<form>.svg` plus `manifest.json` (layers per form). Forms are `base`, `p1`, `p2`, `p3`. Layers are `legs`, `trail`, `glow`, `shell`, `body`, `arms`, `wings`. Each is a `<g data-layer>`, so Godot or the web gallery can animate them separately.
- `tools/towers/out/gallery.html`: the live animated Bug Yard (aim, attack, upgrade, place, sell, drag placement with the track, a ravine and a tree as blocked areas).
- Tier 5 and 6 looks (scale, glow, aura) are shader and particle work on top of these forms, as written in section 1.
- Wing flutter scales the `wings` layer on its Y axis about the wing pivot, around 14 Hz.

The image prompts in `ART_PROMPTS.md` Phase H are kept only as an optional route if painted art is wanted later.

## 5b. Old image budget (optional route)

Per bug: **1 base**, **3 evolved forms**, and **1 wings** image for the four flying bugs. Total: 36 body images, 4 wings images, 2 effects sheets.

Everything is drawn top-down and facing up, on a plain white background for cutouts (see Phase H in `ART_PROMPTS.md`).

| Step | Images | Unlocks |
|---|---|---|
| **H1. First playable four** | Base Bee, Beetle, Spittlebug, Dragonfly, plus Bee and Dragonfly wings, plus effects sheet 1 | The first map and its towers |
| **H2. Their evolved forms** | 12 images (3 each for those four) | Visible upgrades |
| **H3. The other five** | Base Firefly, Mosquito, Cricket, Mantis, Snail, plus Firefly and Mosquito wings, plus effects sheet 2 | The full roster |
| **H4. Their evolved forms** | 15 images | The finished look |

Until art exists, the game can use simple coloured placeholder shapes, so the logic can be built first.

## 6. Open questions

- Footprint, range and cost numbers need a playtest pass once the first map runs.
- Tier 6 capstones are first drafts. Several are strong (Sniper Nest, Bottomless, Eye of Green) and may need cooldowns or costs raised.
- Should towers be allowed to be moved for a small fee, instead of sell and re-place? Current rule: no.
