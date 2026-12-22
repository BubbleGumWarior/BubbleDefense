# Bubble Defense: Resume a solo match

Status: built (18 December 2026) and tested on the PC and on the Android emulator. **Not yet tried on a real phone.**

Before this, leaving a solo match lost it. Co-op already has "Rejoin your match" and "Resume hosting" (`MULTIPLAYER.md`, section 6), so this covers solo only.

One addition to the screens: Android Back on either question returns to the mode sheet.

## 1. The rules

- Leaving a match, closing the app or a crash keeps the run.
- You come back to the **start of the round you were in**. Bugs bought, upgraded or sold during that round are undone, coins and all.
- **One saved run per map**, whatever its mode. Several maps can hold one at the same time.
- The game opens on Home as usual. The saved run is waiting on its map.
- The tutorial, co-op and dev runs are never saved here.

## 2. Screens

**Solo map screen:** a map with a saved run carries a badge: "Continue · Medium · round 23". The badge has words, not only color (`PRODUCT.md`).

**Tapping that map** opens the mode sheet with a new top row:

- **Continue** (main button): "Medium, round 23 of 80, 41 lives, Luna".
- **Abandon:** asks once, then deletes the run.
- The four mode cards stay below. Picking one asks: "You have a game on round 23 here. Start a new one and lose it?"

**Leaving a match:** Back still leaves at once. A short message on Home says the run is saved.

## 3. When the game saves

The save is only ever written **while nothing is on the track**:

| Moment | Why |
|---|---|
| A round is cleared | The next resume point |
| You place, upgrade or sell between rounds | So shopping done before you leave is kept |
| Send round is tapped, just before it starts | This is what you come back to |

While a round runs the file is left alone, so quitting or crashing returns you to the last write. Nothing depends on Android warning the app before it closes.

The one exception is the pop counters (section 5).

## 4. What is saved

One file per map, `user://run_<map>.cfg`.

| Part | Contents |
|---|---|
| Header | Format version, map, mode |
| Run | Rounds cleared, lives, coins, the part-coin remainders (`_bank`, `_income`), pops, tier 6 already used (`_capstones`, which selling does not give back), next bug id |
| Each bug | Type, position, the three tiers, coins spent, pop count, target mode |
| Hero | Which hero and mods, whether it is placed, position, level, XP, ability cooldown, hero pops |
| Banked | Pops already added to lifetime and hero totals |

Not saved: bubbles, shots, effects, patches, webs and rolling balls. There are no bubbles between rounds, and the rest fade on their own. Night, challenges, bosses and open lanes follow from the round number.

## 5. Edge cases

| Case | What happens |
|---|---|
| Pops popped, then the round is replayed | They must not count twice. The banked counters are written every time pops are banked, mid-round too, and `BankPops` already only adds what is above that mark |
| The run is won | Save deleted |
| The run is overrun | Save deleted as the yard restarts; the new run saves as normal |
| Nothing placed and no round sent | Nothing is saved |
| Crash while writing | Write to a temporary file, then rename over the old one |
| Unreadable file, unknown version, or a map, bug or hero that no longer exists | That save is dropped with a message. The game still opens |
| An update changes prices or stats | The run continues with the new numbers |
| Auto-continue was on | It comes back off, so the round waits for you |

**Accepted loophole:** closing the game during a bad round gives that round again.

## 6. Where the code is

| Where | What |
|---|---|
| `game/src/RunStore.cs` | Read, check, write and delete the per-map files |
| `game/src/Battle/Battle.Resume.cs` | Take the snapshot, and rebuild the yard from it |
| `game/src/Battle/Battle.ResumeCheck.cs` | Dev only: the check below |
| `Battle.cs`, `Battle.Coop.cs` (`Do`), `Battle.Auto.cs` | Where it saves, restores and deletes |
| `Battle.Unlocks.cs`, `Battle.Hero.cs` | Keep the banked counters in the save |
| `Battle.Tutorial.cs` | "Play Meadow Loop" carries on a saved run instead of overwriting it |
| `Home.cs`, `Home.Modes.cs` | Badge, Continue, Abandon, replace warning, "Game saved" message |

## 7. Checks

- `godot --headless --path game res://scenes/Yard.tscn -- --sim=resume` plays through the real actions and checks what the file holds at each point, that a restored yard matches, that replayed pops count once, and that a bad file, an overrun and a win delete the run. It uses its own files, not the player's. Run it after adding anything a bug or hero must remember between rounds.
- On the PC, through the real screens: Continue, Abandon, the replace warning, Back, and killing the game mid-round then continuing.
- On the Android 15 emulator, mid-round each time: force stop, Android killing the app in the background, swiping it out of recent apps and a reboot all kept the start of that round. A fake incoming call and switching to the home screen left the live match running. Android Back saved from the yard and closed the two questions.
- **Still to do on a real phone:** the same swipe, call and restart, and check the mode sheet fits around a notch or camera hole.

## 8. Choices made here that you may want to change

1. Continue keeps the hero and mods the run started with, even if you have equipped another since.
2. One save per map, not per map and mode.
3. Abandon asks for confirmation.
4. Closing the game to retry a round is allowed.
