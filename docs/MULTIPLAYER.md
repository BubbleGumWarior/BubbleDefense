# Bubble Defense: Co-op over the local network (design)

Status: built (18 December 2026) and tested between copies on one PC and between the PC and an Android emulator. **Not yet tried on real phones or a real Wi-Fi network.** Numbers are placeholders.

## 1. The rules

- 1 to 4 players in one yard, on the same Wi-Fi or phone hotspot. No internet server.
- Lives, rounds, pops and the win or loss are shared.
- Coins are split evenly. Each player has their own wallet.
- Each player brings one hero, so up to 4 heroes. No two players can have the same hero.
- A bug belongs to whoever placed it. Only the owner can upgrade or sell it.
- Players can give coins to each other.

## 2. The main technical choice: every phone runs the same match

Phones send only **player actions** (place, upgrade, sell, cast, give, ready). The host puts them in order and stamps each with a tick. Every phone, host included, runs the whole simulation from that same list.

Why this fits the code:

- `Battle.Simulate(dt)` is already one function, and the sims already run it at a fixed step.
- Delayed hits are callbacks inside `Fx` effects (`Fx.Add(..., end:)`). Sending the match state to clients would mean rewriting those, plus a second way of drawing everything. Sharing actions leaves drawing as it is.
- The only randomness found in the match code is cosmetic (`GD.Randf` for sparkles, puddle dots, a lightning zigzag).
- Traffic is tiny, and after a short drop a phone only needs the actions it missed.

**Making the match identical.** Add, subtract, multiply, divide and square root give the same result on every device tested. What can differ, and the fix:

| Can differ between phones | Fix |
|---|---|
| Sine, cosine, angles and powers (the system maths library). **Confirmed to differ** between Windows and Android | **Done:** `game/src/DMath.cs`, built from the five operations above. Anything that changes a match uses it |
| The track curve (`Curve2D`, Godot's native code) | So far identical everywhere tested. Our own track sampling only if a real phone differs |
| Frame rate | Fixed 60 ticks a second |
| Screen shape | One agreed build area (section 5) |
| App version | Refuse to join on a different version or data |

Cosmetic things (sparkles, wing beats) may differ and do not affect the match. The risk is a source missed here: one tiny difference grows into two different matches. So it is tested before anything else is built (phase 0 in section 9), and the drift check stays on in the game. If phones still differ, the fallback is for the host to simulate alone and send what it sees, which is a much larger job.

## 3. Screens

Home: the **Solo** ant opens Maps as today. The **Co-op** ants open a panel with **Host** and **Join**.

- **Host:** pick map and mode, then the lobby.
- **Join:** a list of games found on the network, plus "Enter address" for networks that block discovery. The host's lobby shows its address.
- **Lobby:** up to 4 seats with name, color, hero and mods. Each player picks a hero from their own collection. A hero someone has taken is greyed out for the rest; the host settles two picks at the same moment. Host presses Start when everyone is ready.
- A match cannot be joined after it starts. A player who was in it can always come back to their seat.

## 4. In the match

### Seats, colors and name labels

| Seat | Color | Shape |
|---|---|---|
| 1 | Sky blue `#4fc3ff` | Circle |
| 2 | Orange `#ff9a3c` | Triangle |
| 3 | Pink `#ff6fc8` | Square |
| 4 | Yellow `#ffe14d` | Diamond |

Every placed bug and hero shows its name under it ("Bee", "Luna") in the owner's color, with a dark outline and the owner's shape in front. The shape is there because `PRODUCT.md` says nothing may rely on color alone. Labels are drawn on the overlay layer, so night does not dim them.

Tapping someone else's bug shows its card with "Sam's Bee" and no upgrade or sell buttons.

### Coins

- Everything the team earns goes into a pool and is paid out in equal whole coins: `share = pool / players; each wallet += share; pool -= share * players`. The remainder waits in the pool, so wallets never drift apart from rounding.
- This covers starting cash, pop income, challenge rewards and Cricket bonuses.
- Buying, upgrading and deploying a hero come out of your own wallet. A sale pays the owner.
- An overrun restarts the run and every wallet, as in solo.

Every mode starts with 800 coins for the whole team, split between the players. Only bug prices change with difficulty.

| Players | Coins each |
|---|---|
| 1 | 800 |
| 2 | 400 |
| 3 | 266 |
| 4 | 200 |

With 4 players on Hard or Impossible, 200 is less than a Bee (220 and 250). Players pool coins by giving them to each other until the first bugs are down.

### Giving coins

A row of player chips shows each name, color, coins and connection state. Tap a teammate, then 50, 100, 500 or All. The gift is checked against your wallet when it takes effect, and the receiver gets a message.

### Heroes

- Each seat has its own hero, mods, level, cooldown and ability button.
- A player whose heroes are all taken plays without one. New players only own Honey, so two new players have one hero between them.
- Every hero levels from time and from every pop, as in solo. Saved hero pops follow the existing credit rule, for that hero only.

### Rounds and controls

- A round starts when every connected player has tapped Ready. Auto-continue is a host switch.
- Pause and 2x belong to the host, and need the host's time pack. While paused, everyone can still place, upgrade, sell and give.
- One tier 6 of each bug per **team**.

### What each phone saves

- Your own hero's hero pops.
- Lifetime pops: the team's pops divided by the number of players.
- You can only build bugs you have unlocked yourself.

## 5. Network

- **Transport:** Godot ENet over UDP, one reliable ordered channel. Port 47624.
- **Discovery:** the host broadcasts a small beacon once a second on port 47625 (game id, host name, map, mode, seats taken, version).
- **Local only:** the host rejects any address that is not private (10.x, 172.16 to 31.x, 192.168.x, 169.254.x).
- **Version check:** joining requires the same protocol version and the same hash of `game/data/`. Different builds would fall out of step.
- **Turns:** the sim runs at a fixed 60 ticks a second. Ten times a second the host sends a turn: "run up to tick N, with these actions". Phones never run past the last turn received. An action takes about 0.1 to 0.2 s to appear, so the placing phone shows a faded bug at once.
- **Drift check:** every second each phone reports a hash of lives, wallets, bugs and bubbles. A mismatch is shown, not ignored.

| Message | Direction | Contents |
|---|---|---|
| `hello` | to host | version, data hash, build, session token, game id if rejoining, last tick run |
| `welcome`, `reject` | to client | seat and game id, or why not |
| `pick` | to host | hero, mods, ready |
| `lobby`, `start` | to all | seats, map, mode, agreed build area |
| `act` | to host | one action: seat, sequence number, type, values |
| `turn` | to all | end tick, ordered actions, speed, who is being waited for |
| `ping` | both ways | keeps the link alive; a player's ping carries the state hash |
| `desync`, `end`, `bye` | | copies differ; game over; leaving the lobby |

Actions: `place`, `upgrade`, `sell`, `cast`, `give`, `ready`, `auto`, `pause`, `away`, `back`, `leave`. Speed travels with the turn: 2x means twice the ticks per turn. Every phone checks each one (ownership, coins, legal spot) at the tick it takes effect, so all reach the same answer.

**Screen shapes.** Today a legal spot depends on the screen: the shop strip and buttons cover different ground on different phones (`SpotProblem`, `PlayRight`). In co-op each phone reports its covered areas in the lobby, and the match blocks all of them for everyone.

## 6. Reconnecting

A seat belongs to a random **session token** saved on the phone, not to an IP address, which can change when Wi-Fi drops.

| What happens | What the game does |
|---|---|
| Blip under 3 s | ENet resends. At most a small stutter. |
| A player is silent for over 4 s | Their chip shows "away". The match waits up to 15 s, then carries on; the host can tap "Carry on" sooner. Their bugs keep fighting and their coins keep arriving. |
| Their phone comes back | It retries after 1 s, slowing to every 5 s, and listens for the beacon in case the host's address changed. It gets the missed turns and fast-forwards. |
| Their app was closed | The Co-op panel shows "Rejoin your match". The phone gets the full action list and replays it behind "Catching up". |
| The host drops | The others see "Lost the connection. Waiting for the host" and keep retrying until they tap Leave. Leaving then keeps their seat. |
| The host's app was closed | The host appends every turn to `user://coop_match.bin`. On relaunch the Co-op panel offers "Resume hosting", replays, and the others reconnect. |
| The host never returns | Each player's pops are already saved, as they are banked during the match. |

Actions carry sequence numbers. Anything sent just before a drop is sent again, and the host ignores repeats, so nothing is bought or given twice. The screen is kept on during a match.

Moving the host to another phone is possible later, since every phone holds the whole match. It is left out of the first version to avoid two phones both acting as host.

## 7. Where the code is

| Where | What |
|---|---|
| `game/src/Net/Protocol.cs` | Messages, actions, seats, colors, the agreed build area, version and data check |
| `game/src/Net/Session.cs` | Hosting, joining, lobby, turns, reconnect, the beacon and the game list |
| `game/src/Net/CoopStore.cs` | Name, session token, what is needed to rejoin, banked pops |
| `game/src/Battle/Battle.Coop.cs` | One seat per player: wallet and hero; applying actions; the state hash |
| `game/src/Battle/Battle.CoopHud.cs` | Player chips, giving, banners, name labels, leaving |
| `game/src/Battle/Battle.CoopBot.cs` | Dev only: a scripted player for test matches |
| `game/src/Home.Coop.cs` | Co-op panel, game list, lobby |

Solo is a match with one seat and no network, so there is only one set of rules. The `--sim=sync` match code did not change when seats were added.

## 8. Android

- The export preset has `permissions/internet`, `access_network_state`, `access_wifi_state` and `change_wifi_multicast_state` on.
- Android 17 blocks local network access for apps targeting API 37 or higher unless they are granted [`ACCESS_LOCAL_NETWORK`](https://developer.android.com/privacy-and-security/local-network-permission). Apps targeting lower levels, as this one does, still have access for now; raising the target later means asking for it when the player first taps Co-op.
- Test discovery on real phones. Guest and school Wi-Fi often stops devices seeing each other; a phone hotspot is the fallback.

## 9. Build order

0. **Proof (go or no-go). Done; two real phones still to compare** (`Battle.SyncTest.cs`).
1. **Seats without network.** Done: wallets, ownership, labels, several heroes, giving.
2. **Network.** Done: discovery, lobby, turns.
3. **Reconnect and host resume.** Done, tested with simulated drops and closed copies. Airplane mode, a phone call and closing the app on a real phone are still to try.
4. **Later:** moving the host.

### Test results (18 December 2026)

Copies of the game played by scripted players, comparing state hashes every 600 ticks. None differed.

| Test | Result |
|---|---|
| Four players on one PC, one leaving part way, to round 23 | same match |
| A 9 s network stall | the player came back and stayed in step |
| A guest closed and rejoined | same match |
| The host closed and resumed | same match |
| Hard enough to overrun and restart | same match |
| Android emulator joining a PC host | same match |
| PC joining an Android emulator host | same match |

The game list (discovery) was seen working between two PC copies only.

### Phase 0 results (18 December 2026)

The check plays 14 rounds across four maps: every hero with and without mods, all 15 bugs, night, challenges and bosses, about 6 minutes of match and 354 checkpoints.

| Where | Match code same as PC | Time taken |
|---|---|---|
| PC (Windows x86_64), two runs, and twice in one run | yes | 7 s |
| Android emulator, x86_64 app, before `DMath` | **no, all 14 rounds differed** | 46 s |
| Android emulator, x86_64 app | yes, all checkpoints | 42 s |
| Android emulator, arm64 app (instructions translated) | yes, all checkpoints | 173 s |
| A real phone | **not tried** | |

**To compare two phones:** install the same APK on both, open Co-op, tap "Phone check". Both must show the same "Match" and "Math" codes. "Data" must match too; if it does not, the two builds differ.

- Run it again after any change to the match code. On the PC: `godot --headless --path game res://scenes/Yard.tscn -- --sim=sync`.
- A matching code covers what the script does. It does not sell or upgrade during a round, and it runs no tutorial.
- Rejoining and host resume replay the match. At the emulator's x86_64 speed (about 8 times real time, without drawing), 30 minutes of match take about 4 minutes, so phase 3 needs this measured on a real phone and may need a faster way back in.

## 10. Choices made here that you may want to change

1. One tier 6 of each bug per team, not per player.
2. The match pauses up to 15 s when a player drops.
3. A round waits for everyone to tap Ready.
4. Only the host controls pause and 2x.
5. Lifetime pops are the team's pops divided by the players.
6. A player who chooses to leave: their bugs stay and keep fighting but nobody can change them, their coins are shared out, and the split is among those left.
7. Bubbles are not made tougher for more players. Four heroes are stronger than one, so this needs playtesting.

## 11. Home screen (built)

The ants' map on Home is two doors: the pair on the left is **Co-op**, the ant on its own is **Solo** (`Home.cs`, `BuildStage`). Co-op opens the panel with your name, Host, Join, Rejoin or Resume when there is a match to go back to, and Phone check. The art is `game/assets/art/home.jpg`, from `design/art/home/home-solo-coop.webp`; the earlier picture is `home-before-coop.jpg` beside it.
