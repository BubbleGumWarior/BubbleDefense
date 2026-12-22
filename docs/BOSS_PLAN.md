# Boss and challenge rounds: plan

Status: **the four bosses are built**, along with the Warden, the eclipse and the four game modes. **Three challenge rounds are built** (Rush, Fog, Armour parade), and so are Skimmer and Mender, which the bosses now send. The other challenge rounds and a full `rounds.json` are not. Sections 3 and 4 are the original design; the block below says what was built and where it differs.

## As built

- **Data:** `game/data/bosses.json` holds every boss (layers, per-mode layers, size, speed, escort, phases). `GameData.BossFor(round)` picks the boss: the finale when the round is the last of the mode, otherwise the boss whose `rounds` and `modes` match. There is no separate `rounds.json`; the schedule lives in `bosses.json`.
- **A boss round** is the usual crowd scaled by the boss's `escort` (0.5 to 0.6), with the boss walking in after `arrive` of the escort. The round does not end until every piece of the boss is gone.
- **A boss** is a bubble with a big layer count (`Bubble.Boss`, `Battle.Boss.cs`, drawing in `Bubble.Boss.cs`). It always glows, walks at its own slow speed, shrugs off 75% of stuns and pushback, and cannot be one-shot: Jaw Lock and Execute bite for 3% of its layers instead. If it reaches the end of the track the run is over and the message names the boss.
- **Boss bar:** top of the screen between the stats and the speed buttons: name, phase, layers left, and a tick at each phase change. A bug cannot be dropped under it.
- **Phase effects supported by the data:** `armor` (damage divided), `speed`, `hazy` (Mirage timing), `lightMul` (bugs' light shrinks, Umbra's blackout), `split` (breaks into several bosses sharing the layers), `spawn` (escorts every few seconds; `haste` changes their pace and `with` adds a second kind to the batch), `rain` (soaks bubbles near it), `stun` (jams the nearest bugs, heroes excepted).
- **Skimmers and Menders are the real ones.** The Storm Cell and Mother Bubble send Skimmers. The Leviathan's Wardens come with a 30-layer Mender, held to half pace (`haste` 0.5) so it marches with them instead of running ahead. A Mender cannot mend the boss itself.

| Boss | Round and modes | Layers | Phases as built |
|---|---|---|---|
| Storm Cell | 40, every mode | 1,200 | plain; Skimmers every 4 s; rain (everything near it takes +50%) |
| Tidal Leviathan | 80, Hard and Impossible | 1,800 | shell (damage / 5); sheds shell, surges at 1.7x, sends Wardens with a Mender; slows, and a slam jams the 3 nearest bugs for 3 s every 8 s |
| Umbra | 120, Impossible | 3,000 (a Warden: damage / 5 throughout) | marches with Wardens; blackout (lights at 45%) with hazy Mirages; splits in three |
| Mother Bubble | last round of every mode | 2,200 / 3,600 / 5,000 / 8,000 (Easy to Impossible) | sheds Froth; armour (damage / 5) with Wardens; hazy with Mirage Froth; sprints at 1.8x with Skimmers |

**Tuning so far (balance sim, one seed each):** the Storm Cell dies in 23 to 44 s under the scripted players, on target. Mother Bubble was too tough at the first numbers (Medium 6,000: two of six bots beat her, in 95 and 108 s), so the numbers above were cut by about 40%. Re-run on Medium (3,600): five of six bots beat her in 47 to 73 s, and the bees-only bot still loses to her, which is about right for a finale. Easy, Hard and the Leviathan's new 1,800 were **not re-run**. Hard's Leviathan took 44 to 65 s at 2,500 layers and now has 1,800. **Impossible (Umbra and the Impossible finale) has not been simulated**, because one life makes the scripted bots lose at the first leak; those numbers are guesses. Expect to retune all of them by playing.

 All numbers are placeholders to be tuned with the balance sim (`--sim=build`, `--sim=power`).

## 1. What exists today

| Piece | State |
|---|---|
| Round formula | `WaveSize = 8 + 2 x round` (plus 1.5 a round after round 50); layers climb half a layer a round and, from round 40, three more a round, with no cap short of 400 (`data/waves.json`); Froth from round 2, Mirage from round 3; Wardens from `waves.json` too (`Battle.cs`, `WaveBubble`). Before the late-game work the layers stopped at 20, round 39. |
| Warden (built) | Armoured warrior bubble. Damage to it is divided by 4, it walks at 80% speed. From round 31 every eighth bubble, 2 layers growing to 12. |
| Solar eclipse (built) | Rounds 91 to 100 are night, darker than normal, HUD says "Eclipse". |
| Bubble roster | Drifter, Froth, Warden, Gloop, Skimmer and Mender (plus the Mirage trait) exist. **Boomer is designed but not built.** |
| Game modes (built) | Easy 60, Medium 80, Hard 100, Impossible 150 rounds, with their own lives, cash and cost multiplier (`data/modes.json`). Picked on the Maps screen. |

## 2. Two facts that shape everything

**Which bosses each mode meets (decided).** There are four bosses. Storm Cell (round 40), Tidal Leviathan (80) and Umbra (120) are fixed to those rounds. The fourth, **Mother Bubble**, is the **finale: it appears on the last round of every mode**. On Medium it takes the place of the Leviathan, because round 80 is the last round there.

| Mode (rounds) | Round 40 | Round 80 | Round 120 | Last round |
|---|---|---|---|---|
| Easy (60) | Storm Cell | | | **Mother Bubble** (round 60) |
| Medium (80) | Storm Cell | (the finale) | | **Mother Bubble** (round 80) |
| Hard (100) | Storm Cell | Tidal Leviathan | | **Mother Bubble** (round 100) |
| Impossible (150) | Storm Cell | Tidal Leviathan | Umbra | **Mother Bubble** (round 150) |

The eclipse (91 to 100) is played in Hard, where it is the last ten rounds and ends with Mother Bubble, and in Impossible.

**Every boss round is already a night round.** Rounds 38 to 40, 78 to 80 and 118 to 120 are night, so all three bosses arrive in the dark, and bubbles outside a light cannot be aimed at. **Decided: a boss always glows.** It can always be targeted, so the fight is about damage and phases, not about whether you built a Lantern Bug. Its escort stays dark. The finale is a night round in every mode, so the same rule covers Mother Bubble. The eclipse (91 to 100) runs straight on from the night of 88 to 90, so the yard is dark for 13 rounds in a row.

## 3. How a boss works (systems)

1. **A boss is a Bubble with phases, not a new health system.** The game has no health, only layers, and a boss should too. Give it `Kind = Boss`, a large layer count and a toughness, and draw it large with a segmented bar instead of the five-colour layer scheme (which stops at 20 layers).
2. **Phases trigger at layer thresholds** (for example 66% and 33% of its layers). A phase changes what it does: speed, what it spawns, whether it is hittable. Each boss has 3 phases at most.
3. **Decided: a boss that leaks ends the run.** It does not cost lives by its layers; any boss reaching the end of the track is an overrun, handled like running out of lives (the run starts again). The player is told which boss got through.
4. **Pay:** layers pay coins as usual, plus a flat bonus when it dies, plus first-clear Nectar once per map and mode. Boss pops count for the hero as normal.
5. **Boss rounds are authored, not generated.** The boss walks in after the first part of an escort (a list of groups), so the player sees the fight build.
6. **Size the boss by time to kill, not by guesswork.** Target 25 to 40 seconds under focused fire from a competent build at that round. Use the sim's layers-a-second figure for the bot builds (`--sim=build`) times the target time, then adjust. The round's total layers are `LayersIn(round)` in `Battle.Sim.cs`.

## 4. The four bosses

Storm Cell and Tidal Leviathan come from the design doc, Umbra ties the eclipse to the Warden, and Mother Bubble is the finale. Each teaches one counter. All of them glow.

### Round 40: Storm Cell (first boss, every mode)

- **Teaches:** area damage and control. Short, forgiving.
- **Look:** a dark thunderhead bubble with a flicker of lightning.
- **Phase 1 (100% to 66%):** walks slowly, escorted by Froth. Plain damage race.
- **Phase 2 (66% to 33%):** spawns a pair of Skimmers every few seconds (blink forward in short hops). Needs Dragonfly-style control or bugs placed near the track end.
- **Phase 3 (below 33%):** rain. Bubbles near it count as **wet**, which means they take more from every hit, so the player's damage jumps and the fight ends fast. A reward phase, so the first boss does not feel unfair.

### Round 80: Tidal Leviathan (Hard and Impossible only)

On Medium round 80 is the last round, so it belongs to Mother Bubble and the Leviathan is skipped.

- **Teaches:** sustained single-target damage and the Warden lesson (damage is divided, so raw numbers and damage multipliers matter).
- **Look:** a huge armoured bubble with a shell of plates.
- **Phase 1 (shell):** takes damage like a **Warden** (divided by 5 or more), escorted by Wardens. Weakens the player's chip damage.
- **Phase 2 (surge, below 66%):** sheds the shell, moves at twice the speed for a short sprint, then slows again. Spawns Menders that regrow the escort (needs Mender).
- **Phase 3 (below 33%):** wave knockback: pushes the nearest towers' attacks off for a few seconds (a stun like Boomer's). Spread bugs and range win it.

### Round 120: Umbra, the Eclipse Colossus (Impossible only)

- **Teaches:** light. It is the night boss that rewards a proper lighting setup, and it ties the eclipse (91 to 100) and the Warden together.
- **Look:** a giant Warden-shaped bubble with a black-and-gold plume, wearing a corona like an eclipse.
- **Phase 1:** a marching Warden at huge scale, with a retinue of Wardens and Mirages. Always visible (glows).
- **Phase 2 (below 66%):** **blackout.** It drowns the lights: every lit area shrinks, towers' light radius is halved for a few seconds each time it pulses. Players need several light sources.
- **Phase 3 (below 33%):** it splits into three Wardens, like a Froth, each carrying a third of the layers that are left.
- **Needs built:** the Froth split already works. Light-radius debuff is new (small, in `UpdateLight`).

### Last round of every mode: Mother Bubble (the finale)

- **Teaches:** everything. It is the exam: one phase for each kind of bubble the player has met.
- **Look:** a colossal pearly bubble with smaller bubbles of every type drifting inside it, a crown of foam, and a warm glow so it is always visible.
- **Phase 1 (100% to 75%), Froth:** when a layer comes off it sheds a ring of Froth. Area damage.
- **Phase 2 (75% to 50%), Armour:** a Warden shell: damage to it is divided by 5. Raw numbers and damage multipliers.
- **Phase 3 (50% to 25%), Veil:** it turns hazy like a Mirage on a timer and can only be hit while solid. Foam and burst timing.
- **Phase 4 (below 25%), Rush:** it sprints and calls Skimmers. Control and bugs at the track end.
- **Strength by mode:** the same boss with more layers, a longer escort and faster phases as the mode gets harder. Layers are sized per mode from the sim's layers-a-second so it takes 30 to 45 seconds under good fire on every mode.
- **Reward:** killing it wins the run (the win card appears when the last round is cleared, as now), with a bonus of Nectar the first time on each mode.

## 5. Challenge rounds (between the bosses)

A challenge round breaks the pattern, so players do not just face more of the same. **Built:** `game/data/challenges.json` (`Battle.Challenge.cs`). Each entry reshapes one round: the size of the crowd (`count`), the gap between bubbles (`gap`), their walking speed (`haste`), their kind (`kind`: drifter, froth or warden; empty keeps the usual mix), whether all are Mirages, layers added or taken away, and a coin `reward` of that many coins for each round number, paid when the round is cleared. A boss round is never one, and the tutorial has none.

The sky label names the challenge the round before ("Round 14 of 80 · Day · Fog"), and a banner shows when it starts.

| Name | What it does | Rounds (Medium) | Teaches |
|---|---|---|---|
| **Rush** | Fast Drifters, packed tight. Round 15: 1.5x speed, 2 layers fewer. From 45: 1.3x the crowd at 2x speed | 15, 45, 75 (then 105, 135) | Coverage, control |
| **Fog** | Every bubble is a Mirage. From 55: 1.3x the crowd | 25, 55 (then 85, 115, 145) | Foam and zone bugs |
| **Armour parade** | Wardens and nothing else. Round 35: half the crowd, 3 layers more. From 65: 0.3x the crowd, 2 layers more (late Wardens are already many layers and hardened) | 35, 65 (then 95, 125) | Damage numbers and multipliers |

Each is two entries in the file, an early one and a late one, because one set of numbers cannot be right at round 15 and at round 75. They fall on rounds ending in 5, so they never meet a boss (40, 80, 120, the last round); the parade on 95 falls in the eclipse and is played in the dark.

**Tuning:** the first Rush (2x speed, 1.25x the crowd) cost the scripted players 3 to 93 lives on round 15 and ended one run, so round 15 is softer now. With the old late game no challenge cost a good build a life, so the late versions were first set very high (2.5x the crowd at 3x speed) and did nothing. After the late-game ramp (section 7b) the same numbers killed every scripted player, because the bubbles of those rounds had grown much tougher; the late numbers now sit between the two. The parade is the sharpest: a Warden already takes five hits a layer, and by round 65 it has 10 or more layers, so it needs a small crowd.

Not built: Mender train, Skimmer storm and a Golden round (a coin-rich breather). The bubbles the first two need now exist. Rush stays fast Drifters: it is about speed alone.

## 6. Making rounds data-driven (the foundation)

Today a round is a formula. To author bosses and challenge rounds without a code change per round, add `game/data/rounds.json`:

- Keep the formula as the **default** for every round that has no entry.
- An entry overrides one round: a list of groups `{ kind, layers, count, gapSeconds, delaySeconds, mirage }`, an optional `boss` id, an optional `banner` text and an optional `pay` multiplier.
- `UpdateWave` walks the groups in order instead of counting down `_toSpawn`. The tutorial already feeds bubbles from a queue, so the same path can be reused.
- Boss definitions go in `game/data/bosses.json`: layers, toughness, speed, phase thresholds, what each phase spawns.

This matches the project convention that balance is editing data, not code.

## 7. Warden tuning notes

**Decided: damage divided by 5** (it was 4). That makes a Warden exactly 5 times as tanky for every bug, so no bug gets an edge. A different design makes heavy hitters matter: **flat armour**, where each hit has its damage reduced by a fixed amount (so a one-layer Bee shot does almost nothing and a five-layer blast does most of its damage). That is more interesting for towers with big, rare hits and punishes spam of weak shots. Either works; the code change is only in `Bubble.Pop`.

Balance sim (one seed each), Medium with divide-by-5 Wardens: the same six players survive all 80 rounds as before, with identical lives, so the Warden is **still not a threat**. Hard (100 rounds, eclipse included): three players survive all 100, one of them without a leak. The late game of both modes is easy for a good build, so it needs more than a few Wardens: more toughness, more of them, or flat armour. The Armour parade (section 5) now places Wardens deliberately, but the scripted players still clear it without losing a life.

## 7b. The late game (built)

**The rule:** only Wardens and bosses take more than one hit to strip a layer. No ordinary bubble gets tougher as the game goes on; the late game **adds new layers** instead. (An earlier version multiplied the toughness of every layer from round 35 and was removed for breaking this rule.)

**The problem, measured.** The balance sim reports `peak`: how far along the track the crowd got in the five rounds before each mark (1.00 is a leak). With the old formula the strong scripted players' crowds died in the first 12 to 16% of the track from round 60 on. The layers stopped climbing at round 39 (the old cap of 20), the money grew with the crowd, and the build's power climbed to a cap of about 64 bugs and 300 upgrades. After that nothing could threaten it.

**What was done** (all in `game/data/waves.json`, no code constants):

- **New layers.** A bubble can now have up to 400 layers. They climb half a layer a round as before, and **from round 40 three more a round**: about 20 layers on round 40, 70 on round 60, 130 on round 80, 230 on round 100. A bubble that is high enough to feel the late game shows it: the colours and rims repeat every 20 layers, and each full run of 20 adds a **white ring inside the bubble** (up to four), and past 100 layers a **gold halo**. Layers go on paying 1 coin each.
- **A speed cap.** More layers mean a faster bubble up to layer 20 (as before, 0.05 a layer); past that, only 0.01 a layer, and nothing walks faster than 3x the base speed, so a 200-layer bubble is quick but still readable.
- **More Wardens, sooner.** Every 8th bubble from round 31 as before, every 4th from 51 and every 3rd from 66. A Warden gains a layer every 4 rounds (it was every 8), up to 20. These are the knights, so they are allowed to be tough.
- **A bigger crowd after round 50:** 2.5 more bubbles a round on top of the 2 a round.

**Result (one seed each, the four strong players).** Their crowds get 40 to 50% of the way along the track in the rounds before 60 and 25 to 45% through the 60s and 70s, up to 50% at round 80. On Medium the two best players win with every life; two others lose (one to the late Rush on round 75, one to the finale). Hard: the best player wins with 49 lives (its crowd reached 67% at round 100); another loses on round 85. Old figures for comparison: 12 to 16% on the same rounds, everyone winning. The early game is unchanged (weak players still lose at round 6 to 12).

**Costs of this approach:**

- **A leak costs one life for each layer inside.** With bubbles of 70 layers on round 60, **one leak can end a Medium run** (100 lives) and one leak is worse than a boss's escort ever was. That fits a hard late game, but it is a big change in feel. If it is too harsh, cap what a bubble costs (for instance 20 lives at most) in `LayersInside`.
- **The money explodes.** Income follows the layers, so by round 60 the scripted players have more than 100,000 spare coins. Nothing in the shop takes it, because the build is capped by the number of places to put a bug. A pay step in `economy.json` (a lower coins-a-layer from round 40) would stop the rewards from running away; nothing is changed yet.
- **Wardens are the same Wardens.** The late Armour parade and the late Wardens are tuned in the same file, and the challenge rounds (section 5) now sit on top of 70 to 130 layers, so they were softened.

**Not tested:** Impossible (1 life, 150 rounds, up to 400 layers). The scripted players cannot play it, so the numbers there are a curve, not a measurement.

## 8. Order of work

1. ~~Game modes~~ Done.
2. ~~Boss entity and the four bosses~~ Done (see "As built").
3. ~~Build **Skimmer and Mender** and swap them into the bosses~~ Done (Storm Cell phase 2, Mother Bubble phase 4, the Leviathan's escort).
4. ~~Challenge rounds~~ Rush, Fog and Armour parade are done, as a short file of round shapes instead of a full `rounds.json` (see section 5). The Mender train, Skimmer storm and Golden round are not built.
5. ~~Raise the late game~~ Done as new layers, more Wardens and a bigger late crowd (section 7b). Still to do: decide what a leak costs late, stop the spare coins running away, retune the bosses, and play all four modes by hand.
6. Add a boss-aware check to the sim for Impossible (a mode with 1 life needs bots that do not leak).

## 9. Decided, and still open

Decided: modes first (done); bosses glow; a boss that leaks ends the run; every mode ends on a finale boss; a fourth boss is the finale and replaces the Leviathan on Medium; Warden damage divided by 5.

Still open:

1. Is **Mother Bubble** the right name and shape for the finale?
2. Boss pay: layers pay 1 coin each as usual. Should a boss also drop a flat coin bonus?
3. Should clearing a mode's finale for the first time pay Nectar (suggested), and how much?
4. The late game is raised (section 7b), but its numbers rest on scripted players. Should one leak of a 70-layer bubble really cost 70 lives, and should coins a layer fall late?
