# Bugs unlocked by lifetime pops (built, v1.0)

**Status: built.** All five bugs, their sprites, the pop count, the locked shop tile and the Home progress pill are in the game. The design below is the original draft; where the build differs, this section wins.

**Decisions taken:** the Weevil leads; the thresholds stand (20,000 / 75,000 / 200,000 / 500,000 / 1,200,000); the Atlas Moth keeps its "faster in any light" bonus.

**How it works.**
- `Save.TotalPops` counts every layer any bug pops, banked when a round is cleared, when a run ends, when the player leaves and when the app is paused (the same moments hero pops are banked). Dev runs (`--demo`, `--shot`, `--sim`) never write it.
- Each bug has `unlockPops` in `towers.json` (0 for the launch ten). `Save.Unlocked(def, total)` is the one test.
- The match shop shows every open bug and the **next** locked one, dark, with `15k/20k`. Tapping it says how many pops are left. When a bug opens mid-run, a message says so and its tile appears. With more than eleven bugs the shop goes to three columns.
- The Home screen has a "Next bug" pill with a progress bar. The win card shows pops this game and in all, and the next bug. An overrun run says how many pops it banked.
- The tutorial shows only the launch ten.

**Where the build differs from the draft.** The draft numbers were far too weak beside the launch roster, and were then balanced against it (see "Balance" below). As built:

| Bug | Cost | Range | Wait | Layers | Notes |
|---|---|---|---|---|---|
| Weevil | 550 | 190 | 0.8 s | 3 | Jackhammer is about 8 jabs a second, 1 layer less each |
| Tumblebug | 550 | 200 | 3.5 s | 2 | Ball hits 10 bubbles; rolls 500 units; aimed where the leader will be when it lands |
| Atlas Moth | 800 | 230 | 1.0 s | 2 | 5 jumps; a fork doubles the bubbles reached, not the jumps; Thunderhead stops at 30 bubbles |
| Garden Spider | 450 | 220 | 0.8 s a bite | 2 | 3 webs, a new one every 4 s, each catches 12 and holds 2 s; a Warden tears 3 strands and is held half as long; a boss is never held |
| Ladybird | 450 | 260 | 1.3 s | 2 | Hits 8 bubbles a throw, out and back; leads its target halfway; Seven-Spot throws half as often |

- **The Moth's light:** the "faster in light" bonus works near any other bug's light, at any hour (not only at night), since lights are always on the list.
- **The Moth's own light** is a separate `lamp` radius (100, then 200), so it does not have to use its attack range.
- **Marks:** as noted in 4.5, only the strongest `Mark` counts. A Weevil's crack bonus (T6) is separate and does add.
- **Cracks** change how much armour counts (`Bubble.Crack`) and show as a white split on the bubble. A cracked Warden shows fewer rivets.
- **A boss's armour** counts for half against a Weevil. A Warden's plates count for nothing.
- **Webs** are entities on the track (`Web`), not puddles. A held bubble glows and a held Mirage stays solid (`WebHeld`).
- **The Tumblebug's ball** (`Roller`) and **the Ladybird's shell** (`Boomerang`) are entities in `Battle.Unlocks.cs`. Mud is a new puddle kind.
- **Sprites** are in `tools/towers/bugs4.js` (run `node tools/towers/build.js`, then let Godot import). Each bug has a base and three path parts for tiers 0 to 6, like the first ten. The ladybird's shells are in the `back` slot so the wings show only beside them.

**Balance** (one seed, Medium). `--sim=bench`, the last round held on a fixed budget with no income:

| Bug | 1,500 | 4,000 | 6,000 | 8,000 | 12,000 |
|---|---|---|---|---|---|
| Launch bugs that fight alone (lowest to highest) | 4 to 14 | 10 to 20 | 13 to 30 | 15 to 35 | 20 to 40 |
| Weevil | 6 | 13 | 18 | 20 | 40 |
| Tumblebug | 10 | 20 | 30 | 35 | 40 |
| Atlas Moth | 9 | 20 | 30 | 40 | 40 |
| Garden Spider | 9 | 14 | 20 | 20 | 40 |
| Ladybird | 8 | 20 | 25 | 35 | 40 |

Past round 20 the bench steps five rounds at a time, so treat small gaps as noise. `--sim=power`, layers a second against an endless crowd (five tiers to six, by path): Bee 46 to 146, Bombardier Beetle 54 to 149, Mosquito up to 229; Weevil Drill 14, Crack 13, Gnaw 98; Tumblebug 123, 143, 19; Atlas Moth up to 103; Garden Spider Venom Bite 59, its web paths under 10; Ladybird Heavy Shell 182, Quick Return 136, Warning Colours 23. The low figures are control, support and boss paths, which this test does not measure. The test crowd tops out near 320.

**Dev:** `--sim=unlocks` stages each bug and checks it (20 checks). `--unlock=all` opens every bug, `--pops=N` pretends N lifetime pops, `--bugs=weevil,tumblebug` with `--demo` places the named bugs, `--lives=N` stops a demo restarting.

**Not done / to watch:** the real pop rate of real players (thresholds are placeholders); the Atlas Moth's Shock and Moonglow paths are support and measure low on their own; the Garden Spider's web paths are control, so judge them with a team (`--team=bee+gardenspider`); the Weevil has not been re-run on the Armour parade since the balance pass; the Ladybird is only as good as the stretch of straight track it can see.

---

# Original draft (v0.1)
The ten launch bugs are open from the first run. This document designs the **next five**, which the player earns by popping. All numbers are placeholders at Medium mode and belong in `game/data/towers.json`, as in `TOWERS.md` (whose rules for footprints, tiers, prices, the 9 point budget and night all apply here unchanged).

## 1. The rules for an unlock bug

From `GAME_DESIGN.md`: a new bug has a **lifetime pop threshold**. Every layer popped counts, across every game, map and mode. Reaching it unlocks the bug **for free**. It never costs Nectar and is never gacha.

Rules this document adds:

1. **Sideways, not up.** An unlock bug is not a better version of a launch bug. It does a job the launch roster does badly or not at all, so a new player is not locked out of winning and a veteran gets new answers. A bug that is merely stronger would make the launch roster feel like a trial.
2. **The next unlock is always visible**, with a progress bar and the real number (`GAME_DESIGN.md`, "Free progress is legible").
3. **Earlier unlocks answer things the player has just met.** The first one comes with the knights (Wardens appear on round 31), and the third is a fresh way to handle the night.
4. **Every bug keeps the three-path, six-tier shape,** one tier 6 per type per run, and the 9 point budget. A new bug is priced like the others: tiers 1 to 3 as a share of the base cost, tiers 4 to 6 bug by bug (see `TOWERS.md`).
5. **The late game adds layers, not toughness** (`BOSS_PLAN.md`, 7b). Only Wardens and bosses take more than one hit to strip a layer. So the answer to armour is a bug that **ignores armour**, not one that hits harder.
6. **Built from what exists.** Every new effect below uses a status the game already has (mark, glow, held, wet, slow, stun, haul, pierce, lights) or one small new thing, listed in section 5.

## 2. The pop count

### What it is

`Save.TotalPops`: layers popped, by anyone, in any game, banked when a game ends (the same moment hero pops are banked). Heroes' own pops (`hero_pops`) stay separate and keep unlocking their mods.

### How many pops a game gives

A layer pays 1 coin, so the coins a scripted player earns track its pops. One seed of the balance sim, Medium:

| Round reached | About how many pops so far |
|---|---|
| 20 | 5,000 |
| 30 | 16,000 |
| 40 | 33,000 |
| 50 | 83,000 |
| 60 | 190,000 |
| 70 | 370,000 |
| 80 (a Medium win) | 670,000 |

A Hard win (100 rounds) is about 1.7 million. A 60-round Easy win is about 190,000. **The scripted players are better than most people**, so a real player will earn less. Measure real games before fixing the numbers; the thresholds live in data so that is a one-line change.

### The thresholds

| # | Bug | Pops | What it takes (scripted player) | What the player has just met |
|---|---|---|---|---|
| 1 | **Weevil** | 20,000 | One game to about round 32 | Wardens, round 31 |
| 2 | **Tumblebug** | 75,000 | One game to round 45, or two to 38 | Crowds of high-layer bubbles |
| 3 | **Atlas Moth** | 200,000 | One good game to round 60 | Night (every ten rounds) |
| 4 | **Garden Spider** | 500,000 | About one Medium win | Bosses, challenge rounds |
| 5 | **Ladybird** | 1,200,000 | Two Medium wins, or one Hard win | The deep game |

Spacing: each unlock is 2.5 to 4 times the one before, so the first arrives in the first week and the last is a long-term goal, not a wall. Do not tune these by hours played; tune them by games played.

## 3. The roster

| Bug | Type | Footprint | Base cost | Range | Job |
|---|---|---|---|---|---|
| **Weevil** | Bolt | Medium | 700 | 190 | Ignores armour: the answer to Wardens and boss shells |
| **Tumblebug** | Burst (rolling) | Medium | 450 | 200 | Rolls a mud ball down the track, popping what it meets |
| **Atlas Moth** | Chain | Medium | 900 | 230 | Arcs jump between bubbles and light them; best at night |
| **Garden Spider** | Lingering (trap) | Medium | 550 | 220 | Webs that catch and hold bubbles, then bite |
| **Ladybird** | Boomerang | Medium | 650 | 260 | A shell out and back through a line of bubbles; marks them |

Why these five and not others: the launch roster has no armour answer, no lane attack, no chain, no trap and no mark supplier. Each of these fills one of those. Others considered are in section 7.

**Who answers which bubble** (additions to `TOWERS.md`):

| Bubble | New answers |
|---|---|
| Warden | Weevil (ignores the plates), Garden Spider (webs hold it, though it tears three strands) |
| Mirage | Garden Spider (held bubbles are solid), Ladybird (marks keep it solid at the top path) |
| High-layer crowd | Tumblebug (a ball goes through all of it), Atlas Moth |
| Night | Atlas Moth (lights what it hits, and is lit by Lanterns), Garden Spider (held bubbles glow) |
| Boss | Weevil (halves a boss's armour phase), Ladybird (marks stack with everything) |

---

## 4. The bugs

Effects are cumulative unless they say otherwise. "Cap" is the tier 6 capstone, first drafts like the others.

### 4.1 Weevil (Bolt): the armour breaker

**Role.** A slow, heavy snout jab at one bubble. Against an ordinary bubble it is a poor Bee. Against a Warden it is the best bug in the game, because **its hits ignore the Warden's plates** (a Warden takes five times the hits from everything else; from the Weevil, one). Against a boss in an armoured phase it ignores half the armour, so it helps and does not solve the phase.

Base: cost 700, range 190, one jab every 1.4 s, 2 layers. Damage numbers are plain; the point is what they are not divided by.

**Look.** A round beige-brown beetle with a long, down-curved snout, a pitted shell and tiny elbowed antennae on the snout. From above: a fat oval body with a thin dark snout pointing at the target. The snout tip glints.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Drill** | Sharp Snout: +1 layer | Steady Hand: each jab in a row on the same bubble adds +0.5 layers (up to +3) | Hardened Tip: +1 layer | Deep Bore: adds +1 a jab (up to +6), and keeps the ramp 1 s after a kill | Diamond Tip: +2 layers | **Core Drill:** no cap on the ramp, and x2 against bosses |
| **2. Crack** | Hairline: a bubble it hits is cracked for 2 s: every bug's hits count at double strength against its armour | Wider Crack: lasts 3 s | Splinter: armour counts at one third (all bugs' hits three times as good) | Spreading Crack: the crack jumps to 2 armoured bubbles nearby, lasts 4 s | Shattered Plate: a cracked bubble takes full hits from every bug | **Shatter:** a cracked bubble also takes +50% from every bug, and the crack spreads to every armoured bubble within 150 |
| **3. Gnaw** | Quick Gnaw: +25% rate | Sharp Teeth: +1 layer | Wood Chipper: +30% rate | Twin Jab: each attack also hits the next bubble | Relentless: +40% rate | **Jackhammer:** six jabs a second, 1.5 layers each |

**Evolved forms.** Drill: a long silver drill-bit snout with spiral grooves. Crack: a thick plated head, splinters of white at the snout. Gnaw: a blurred snout, wood chips flying, bigger jaws.

**Plays as.** Drill is the boss and Warden killer. Crack is a support: one Weevil makes a parade of Wardens fair for the other bugs. Gnaw is the generalist. A cracked Warden beside a Spittlebug's wet bonus is the best-paid combination in the game.

### 4.2 Tumblebug (Burst, rolling): the lane clearer

**Role.** A dung beetle with a ball of mud. Every 5 seconds it rolls the ball onto the nearest point of the track in its range and sends it **up the track against the bubbles**, 500 units at 180 a second. The ball strips 2 layers from each bubble it touches (once each), up to 10 bubbles. In a dense late crowd it is a bowling ball; against a thin early one it is a dribble. That is on purpose: it is a crowd bug.

Base: cost 450, range 200 (where the ball begins), a ball 30 units across.

**Look.** A glossy blue-black beetle on its front legs, pushing a big brown ball almost as wide as itself. Seen from above, a round ball with a beetle behind it. The ball cracks and sheds crumbs while it rolls.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Bigger Ball** | Packed Mud: +25% ball size | Heavy: +1 layer | Boulder: +30% size, hits 16 | Rolling Thunder: hits 24, and shoves each bubble back 60 | Meteor: +2 layers | **Avalanche:** the ball rolls to the start of the track and grows with every bubble (+3% size, +0.1 layer each) |
| **2. Rolling Stock** | Quick Roll: 20% shorter wait | Twin Balls: a second ball 0.6 s behind | Faster Hands: 25% shorter wait | Triple: a third ball | Production Line: 30% shorter wait | **Stampede:** each ball splits into three halfway along |
| **3. Dirty Work** | Sticky Mud: bubbles it hits are slowed 25% for 2 s | Marked Mud: bubbles it hits take +10% from every bug for 3 s | Mud Trail: the ball leaves a strip that slows 30% for 4 s | Clog: the strip lasts 8 s and slows 40% | Compost: layers the ball pops pay 50% more coins | **Dung Heap:** the ball ends in a mound (radius 90, 12 s) that slows 60% and strips 1 layer a second |

**Evolved forms.** Bigger Ball: a ball with stones and twigs stuck in it. Rolling Stock: a line of small balls behind the beetle. Dirty Work: a green-brown ball dripping slime, flies buzzing.

**Plays as.** Place it where the track runs straight toward it, so the ball rides a long run of the crowd. Bigger Ball is raw crowd damage; Rolling Stock is constant coverage; Dirty Work makes it a support for the rest. It cannot touch a bubble that is not on the stretch the ball rolls over, so it is weak at a sharp corner.

### 4.3 Atlas Moth (Chain): the night bug

**Role.** A moth drawn to light. It throws an arc of static at the first bubble in range, and the arc **jumps** to the next bubble within 110, up to 4 jumps (5 bubbles), 1 layer each. Every bubble it touches **glows for 1.5 s**, so it is visible in the dark to every bug. It is **drawn to light**: while it stands inside the light of any bug (the Lantern Bug, the Firefly, and the like), it fires 25% faster. In daylight there are no lights, so by day it is just a decent chain bug; at night, with a Lantern beside it, it is strong.

Base: cost 900, range 230, one arc every 1.6 s.

**Look.** A big, soft-looking moth with wide brown-and-orange wings that each carry a clear window, feathery antennae and a fuzzy body. The wings are drawn open from above. Arcs are thin white-blue lines.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Static** | Longer Arc: +1 jump | Reaching Arc: +25% jump distance | Storm Wings: +2 jumps, 1.5 layers | Forked: the arc forks into two bubbles at every jump | Static Cloud: +2 jumps, 2 layers | **Thunderhead:** no limit on jumps, and each jump hits 10% harder than the one before |
| **2. Shock** | Tingle: arcs slow 20% for 1.5 s | Jolt: bubbles hit are stunned 0.2 s | Static Cling: stun 0.4 s | Overload: stun 0.6 s | Paralysing Arc: stun 0.8 s | **Thunderclap:** every 5th arc stuns every bubble it touches for 2 s (a boss only for a quarter of that), and arcs strip 3 more layers |
| **3. Moonglow** | Glowing Dust: bubbles it hits glow for 3 s | Soft Light: the moth gives off light, radius 100 | Lantern Link: +40% rate in any light | Moon Dust: glowing bubbles take +15% from every bug | Bright Wings: its light is radius 200 | **Eclipse Breaker:** its light never shrinks in an eclipse or a boss blackout, and it lights every bubble in its range; arcs strip 4 more layers |

**Evolved forms.** Static: a crown of crackling tendrils at the wing tips. Shock: darker, bluer wings with bright electric veins. Moonglow: pale silvery wings that shed glittering dust, and a soft halo.

**Plays as.** Moonglow is the night answer: it carries its own light and turns every glowing bubble into a bigger target for the whole yard. It also solves the eclipse (rounds 91 to 100) and Umbra's blackout. Static is a crowd bug; Shock is a control bug that mostly stops what it hits.

### 4.4 Garden Spider (Lingering, trap): the web layer

**Role.** A spider spins **webs across the track** at the best spot in its range, one every 5 seconds, up to 3 at a time. A web **catches 8 bubbles** and then tears. A bubble that hits a web is held for 1.5 s. Held bubbles glow, and a held Mirage is solid. The spider also bites: every 1.5 s it bites one held bubble for 1 layer (path 2 improves this). A Warden is heavy: it takes 3 strands of web, so it tears a web faster and is held for a shorter time. A boss is not held.

Base: cost 550, range 220.

**Look.** A round, tan-and-brown garden spider with a pale cross on its back and long jointed legs, sitting in a small round web. Webs are drawn as fine white lines with dew drops.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Strong Silk** | Tough Strands: hold 2 s | Thick Web: catches 12 | Sticky: hold 2.5 s | Dewdrops: held bubbles take +15% from every bug | Steel Silk: hold 3 s, catches 20 | **Cocoon:** the first time a bubble is caught it is held 6 s (a Warden 3) |
| **2. Venom Bite** | Fangs: the bite lands every 1 s | Neurotoxin: 2 layers | Paralysis: a bitten bubble is held +1 s | Quick Fangs: a bite every 0.8 s | Widow: 4 layers | **Black Widow:** bites every held bubble each second for 5 layers |
| **3. Wide Web** | Quick Spinner: a web every 4 s | Wide Web: +30% width | Fast Silk: a web every 3 s | Four Webs: up to 4 at a time | Mesh: +50% width, a web every 2.5 s | **Parlour:** up to 10 webs, laid along all the track in range |

**Evolved forms.** Strong Silk: thick glistening threads and a bigger web with dew. Venom Bite: a black body with a red hourglass and big fangs. Wide Web: long legs and a huge round web behind it.

**Plays as.** The trap bug: it turns a stretch of track into a holding pen, and bugs that are good at single targets (Mosquito, Weevil) clear what is held. It is weak against a thin fast stream (Skimmers or a Rush, which tear through) and against bosses. Cocoon and Black Widow make it a damage bug in its own right.

### 4.5 Ladybird (Boomerang): the marker

**Role.** Throws a spotted shell at the furthest-along bubble in range. The shell flies on along that line to the edge of the range and **comes back**, hitting each bubble at most once each way, 1 layer a hit, up to 8 bubbles a throw. It is a line bug: strongest where the track runs straight through its range.

Base: cost 650, range 260, a throw every 1.6 s.

**Look.** A glossy red ladybird with seven black spots and a black head. The thrown shell is a red half-dome with spots, spinning. From above the beetle sits with her shells lifted.

| Path | T1 | T2 | T3 | T4 | T5 | T6 (Cap) |
|---|---|---|---|---|---|---|
| **1. Heavy Shell** | Heavier: +1 layer | Wide Shell: hits 12 | Spotted Wing: +1 layer | Big Shell: 40% bigger, hits 20 | Lacquer: +2 layers | **Seven-Spot:** seven shells in a fan |
| **2. Quick Return** | Fast Return: 20% shorter wait | Long Throw: +20% range | Light Shell: 25% shorter wait | Ricochet: the shell bounces off the last bubble it hits to 2 more before it returns | Slingshot: 30% shorter wait | **Boomerang Storm:** two shells always in the air, each ricochets 5 times |
| **3. Warning Colours** | Red Warning: bubbles it hits take +10% from every bug for 3 s | Bold Spots: +15%, 4 s | Poison Colours: +20% | Danger Signs: a marked Mirage is held solid | Hazard Stripe: +30%, 5 s | **Warning Spots:** +50% for 6 s, and each hit also marks 4 more bubbles nearby |

**Evolved forms.** Heavy Shell: bigger, shinier, deeper red. Quick Return: shell halves slightly open, ready to throw. Warning Colours: bright yellow and black warning stripes over the red.

**Plays as.** Heavy Shell and Quick Return make a plain crowd bug. Warning Colours is the team buff. A mark adds to the Spittlebug's wet bonus, but **marks do not add to each other**: `Bubble.Mark` keeps the strongest one running, so the Ladybird's +40% beats the Moth's +15% dust and the Spider's +15% dewdrops rather than stacking with them. That keeps the numbers safe and makes the Ladybird the specialist at it; it also means the other bugs' small marks are only worth having without a Ladybird. If you would rather they stack, that is a change to `Bubble.Mark`.

---

## 5. What needs building

| Bug | New code | Uses what exists | Effort |
|---|---|---|---|
| Weevil | A bubble flag `Cracked` and a "ignores plates" hit (`Pop` with its own toughness); a boss gets half the armour | `Bubble.Pop`, `Toughness`, `ArmorMul`, `Mark` for the damage multiplier | Small |
| Atlas Moth | A chain attack (jump to the nearest unhit bubble, 110 units, N times) and a light source for itself (to the same list the Lantern Bug feeds); a rate bonus when inside a light | `Glow`, `Slow`, `Freeze`, the light list, `Hero` auras for the rate buff | Medium |
| Ladybird | A projectile that goes out and back along a line, with hit tracking per leg | Shot code in `Tower.Attacks`, `Mark`, `SetMirage`, `Held` | Medium |
| Tumblebug | A roller entity that runs along the track curve and hauls | `Puddle`, `Haul`, `Slow`, the curve sampling | Medium |
| Garden Spider | A web entity on the track (strands, hold timer, tear) and a bite | `Puddle`, `Held`, `Glow`, `Freeze` | Medium |

Also needed once:

- `Save.TotalPops`, written when a game ends, and `unlockPops` on every bug in `towers.json` (0 for the launch ten).
- The bug shop in the match: a locked tile shows a soil patch with the threshold and the player's count. Tapping it says what is left to pop. The shop gets longer (15 bugs), so the right column has to scroll.
- The Home screen shows the next unlock with a progress bar. The results screen lists any bug just unlocked, as it lists mods.
- Dev: `--unlock=all` and `--pops=N` for testing, and the sim keeps playing the launch ten only until each bug has a bot recipe.
- Art: each bug is a base body plus three path forms (20 images), drawn in code as the others are; the generator is `tools/towers`.
- The tutorial and the `--demo` flag show the launch ten only.

## 6. Tuning notes

- The Weevil's real job is the **Armour parade** (a late round of nothing but Wardens). With the Weevil's crack, a parade should go from the hardest challenge round to an easy one. Run `--sim` with a Weevil build against the late parade to check.
- A Tumblebug's strength is the crowd size. Check the Easy mode's late rounds so it is not a free win.
- Wet and mark add (`Bubble.DamageMul` is `1 + wet + mark`), and only the strongest mark counts. Cracks work on armour, not on `DamageMul`, so they stack with both. Do not let marks multiply each other.
- Check each new bug with `--sim=bench` and `--sim=power` before fixing its price.

## 7. Considered, not chosen (a waiting list)

| Idea | What it would do | Why not now |
|---|---|---|
| **Cicada** | Once every 14 s a shriek slows every bubble on the map | Close to a hero ability. A good sixth unlock at about 3 million pops |
| **Stink Bug** | A cloud that makes bubbles turn and walk back | Dragonfly's Gale path and the Snail already shove and trap |
| **Hornet** | A fast, fragile dive attack on the furthest bubble | Close to the Bee, and the Mosquito already covers long range |
| **Ant Hill** | Ants that walk the track and pop bubbles | Needs a ground-unit system the game does not have |
| **Stag Beetle** | A big, rare melee hit | The hero Captain Stag already has Jaw Lock |

## 8. Open questions

1. **Thresholds.** The numbers in section 2 rest on scripted players. Do you want them higher, to make the later bugs a long goal, or lower, so a new player gets one in the first week?
2. **Order.** The Weevil comes first because Wardens appear on round 31. Would you rather lead with a friendlier bug (the Tumblebug)?
3. **Is the Atlas Moth's "drawn to light" worth the complexity?** It makes it a Lantern Bug partner but means the moth is plain by day. A simpler version is a flat chain bug with the glow.
4. **Can a player see a locked bug's upgrades before they unlock it?** Showing the whole tree as a goal is a strong pull; hiding it keeps a surprise.
5. **Should the unlock also pay a little Nectar the first time,** as a thank-you, or is "a bug for free" enough?

## Round two: six bugs past the Ladybird

They extend the ladder at about ×2.3 a step. Nothing sits between the old five.

| Unlock (lifetime pops) | Bug | What it does | Built on |
|---|---|---|---|
| 2,800,000 | **Stink Bug** | Lobs a stink cloud: wears layers off what stands in it, stops Menders, can hold a Mirage solid. Sees in the dark. | puddles (`Stink`) |
| 6,500,000 | **Farming Ant** | Attacks nothing. Pays coins at the end of every round (a farm), interest on what you hold (capped), and honeydew lifts the coins a neighbour earns. | round-end payout, Cricket-style |
| 15,000,000 | **Whirligig Beetle** | Whirlpools that pull and slow. It may stand on land or on a pond; on water it reaches further and its pools grow. | puddles (`Whirl`) |
| 35,000,000 | **Antlion** | Digs pits on the track. A pit goes off once on what walks in (pops and freezes), then refills. | `Pit`, like a web |
| 80,000,000 | **Rhino Beetle** | A slam round it: strips, throws bubbles back, stuns, marks. Horn path cuts a Warden's plates. | `Slam` |
| 190,000,000 | **Ant Nest** | Sends ants to bite bubbles, tire, and go home to rest. Sees in the dark. | `Ant`, inside the tower |

Code: `Tower.Late.cs`, `Battle.Late.cs`. Probes and unlock checks: `Battle.LateCheck.cs`. Sprites: `tools/towers/bugs7.js` (`node tools/towers/sheet7.js` writes a contact sheet to `tools/towers/out/sheet7.html`).

New stat keys: `solid`, `solvent`, `soften`, `honey`, `farm`, `interest`, `interestCap`, `sendEvery`, `pits`, `pitSize`, `pitHold`, `pitSlow`, `pitWide`, `reload`, `ants`, `antSpeed`, `stamina`, `rest`, `biteGap`, `cleave`, `waterRange`, `waterRate`, `waterBlob`.

Checked: `--sim=towers`, `--sim=unlocks`, `--sim=sync` and `--sim=mods` pass. **Not done:** the farm, interest, pit and ant numbers are first guesses and have not had a balance pass (`--sim=bench`, `--sim=power`); nothing has been played by eye in the game yet, only drawn on the contact sheet. The Farming Ant has tier 4 to 6 boosts of 1.1/1.15/1.25 only to satisfy the tier check; they do not change its income.
