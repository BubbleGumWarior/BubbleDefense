# Bubble Defense: Menu Design (v0.2)

Status: design. No menus are built yet. This document covers the structure, flow and rules of the menus. The look comes from generated garden illustrations (see `ART_PROMPTS.md`).

## 1. Design direction (decided by you)

- **The menus look like a garden, not like a menu.** The main menu is one living garden scene. Its objects are the doors to every other screen.
- **Image-led and animated.** You generate layered scene art from the prompts in `ART_PROMPTS.md`. I build the layout and animation on top of it.
- **The bee on the flower is the hero door.** Clicking her opens hero selection, which is a separate menu outside the main menu.
- **Maps are not listed on the main menu.** A map drawn by ants sits in the garden. Clicking it opens a menu with all maps.
- **The shop is an insect bar** where insects drink nectar shots. The currency is called **Nectar**, and Nectar packs are the drinks.
- Rejected earlier: a dark almanac look, a wood-and-felt table, and a glossy blue mobile look.

## 2. Principles (from PRODUCT.md)

1. **Picking a map is the fastest action.** The ant map is the largest object on Home, and one tap on it opens all maps.
2. **Depth is never hidden.** Costs, rounds, mod weights and pity are on screen where decisions happen.
3. **Spending is honest.** Odds, pity and prices sit next to every purchase and pull. No countdown timers or fake urgency.
4. **Free progress is legible.** Medals, hero pops and next unlocks are always visible.
5. **Navigation never traps.** Android Back works everywhere, and the player always sees where they are.

## 3. Home: the garden hub

One scene, no scrolling. The objects are the doors. Each has a small always-visible name tag, so nothing relies on guessing.

| Object in the garden | Opens | Tag |
|---|---|---|
| **The lone ant** on the right of the ant-drawn map (the map is the largest object) | Map menu (all maps) | Solo |
| **The two ants** on the left of the same map | Co-op: host or join on the local network (see `MULTIPLAYER.md`) | Co-op |
| **Bee on a flower** (the player's equipped hero) | Hero selection (separate menu) | Heroes |
| **Insect bar** in a hollow log, lantern glowing | Shop | Bar |
| **Glowing flower bud** | Bloom (hero pull) | Bloom |

Also on Home:
- **Quick start tag** attached to the ant map: last map, mode and hero ("Meadow Loop, Medium"). One tap to start a match.
- **Top right:** Nectar (a Nectar drop pill), daily reward status, and settings (a plain gear).
- **Idle hints:** the object a player has not used yet (for example Bloom when they have enough Nectar) gives a small gentle wiggle. No badges, no red dots with numbers.

## 4. Screen map

| Screen | Entered from | Scene |
|---|---|---|
| Home | Launch | The garden hub |
| Map menu | Ant map on Home | A huge map drawn by ants on a dried leaf |
| Pre-match sheet | A map in the Map menu | Sheet over the map |
| Hero selection | Bee on Home, pre-match sheet | Greenhouse |
| Hero detail and mods | A hero in Hero selection | Same greenhouse |
| Bloom (pull) | Bud on Home, a link inside Hero selection | Dusk clearing with the bud |
| Bar (shop) | Bar on Home | Inside a hollow log bar |
| Results (win, lose) | End of a match | Sunrise or dusk garden |
| Daily reward, Settings, Pause, Popups | Various | Sheets and small panels |

## 5. Core flow

```
Launch → Splash → Home
Home → Solo ant → Map menu → a map → Pre-match sheet → Start → Match
Home → Quick start tag → Match
Home → bee → Hero selection → a hero → Hero detail (mods) → Equip → back
Home → bud → Bloom → Pull → Reveal → Hero detail
Home → bar → Bar → a drink → Confirm → Nectar
Match → Pause → Resume / Settings / Quit
Match end → Ad (after each game) → Results → Home or Replay
```

Tap counts: Home to a running match is 3 taps (ant map, a map, Start). Quick start is 1 tap.

## 6. Per-screen design

### Map menu (opened from the ant map)

- **Scene:** a large map drawn by ants on a dried leaf, with trails of seeds and pebbles between the four zones: Lawn, Hedge, Pond, Compost Heap. The ants walk along the trails.
- **Transition:** the ant map on Home zooms up to fill the screen.
- **Interaction:** every map is a marker on its zone. Tap a marker to open the Pre-match sheet.
- **Per map:** name, rounds, and one stamp per mode (cleared, cleared with no leaks, or empty). Locked maps are covered with soil and show what unlocks them.
- **Back:** a leaf-shaped Back button top left returns to Home.

### Pre-match sheet

- **Layout:** a sheet over the map with three columns.
  1. **Mode:** Easy, Medium, Hard, Impossible. Each shows rounds, cost multiplier and lives.
  2. **Hero:** the equipped hero and three mod slots with their weights. Tapping opens Hero selection.
  3. **Summary:** hero deploy cost (updates live as mods change), starting cash, and the Start button.

### Hero selection (separate menu)

- **Scene:** a greenhouse with flowers on shelves, one per hero.
- **Entered from:** the bee on Home, or the Hero column of the pre-match sheet.
- **Owned heroes** show their painted portrait. **Unowned heroes** are a silhouette with their rarity, and a link to Bloom.
- **Detail view:** large portrait, role, three mod slots (Attack, Ability, Passive), the mod list with pop requirements, hero pop progress, stars, skins (later), and an Equip button.
- **The equipped hero** is the one shown on the flower on Home.

### Bloom (pull)

- **Scene:** a dusk clearing with the glowing bud. Pulling opens the bud and the hero is revealed.
- **Always visible:** the price (100 Nectar, 900 for ten), pity counters (Epic in N, Legendary in N), and an Odds button that opens the full rates table.
- **No pressure:** no timers, no "last chance" language. A pull needs a confirm step showing the Nectar spent.

### Bar (shop)

- **Scene:** the cozy inside of a hollow log. A ladybug bartender, a few insect patrons, a counter with drinks.
- **Nectar packs are drinks** on the counter, from a single nectar shot to a keg. Tap a drink to open a confirm step with the real price.
- **Other items:** Remove ads (plainly labeled), and an optional rewarded ad for a free shot.
- **No bundles or limited-time offers at launch.**

### Results

- **Win:** sunrise garden. **Lose:** dusk garden with bubbles. Medals stamp on.
- **Shown:** rounds reached, pops, hero pops earned, mods that just unlocked, Nectar earned.
- **Ad:** an ad appears after each game, before the results. An optional rewarded ad doubles the Nectar.

## 7. Navigation and behavior rules

- **Home has no rail.** Every other screen has a Back leaf (top left) and the Nectar pill (top right).
- **Back:** Android Back goes one level up everywhere. On Home it asks once before exiting.
- **Depth:** no more than three levels from Home.
- **Thumbs:** the main objects and buttons sit in the lower two thirds, within reach of both thumbs in landscape. Nothing important is in the top center.
- **Targets:** at least 48 dp, with at least 8 dp between them. A scene object's tap area is larger than its picture.
- **Safe areas:** keep UI at least 24 dp from the screen edges and clear of display cutouts.
- **Text:** sp units, readable at a larger system font. Information never relies on color alone (rarity and medals also use shape and text).
- **Popups:** only the daily reward on launch, and it is dismissible with one tap.

## 8. Interface elements inside a garden

Text and controls are drawn by the game, never baked into images. Three container types only:

| Element | Material | Used for |
|---|---|---|
| **Wooden tag** | A painted plant label | Object name tags, labels, secondary buttons |
| **Leaf** | A broad green leaf | The primary button (Start, Pull) and the Back button |
| **Nectar drop** | A glowing golden drop | Nectar (the currency) and counters |

Medals are wax or ink stamps. Locked items are covered in soil or vines.

## 9. Animation

All scenes are built from layers: background, objects, foreground and particles. That lets the garden move without video.

| Scene | Idle motion |
|---|---|
| Home | Grass and leaves sway, the bee breathes and her wings flutter, ants shuffle around the map, the bar lantern flickers, the bud pulses, bubbles and seeds drift, light shifts slowly |
| Map menu | Ants walk along the trails, a gentle drifting light |
| Hero selection | Dust and pollen in light beams, heroes breathe |
| Bloom | Fireflies, mist, a pulsing bud, light rays; the bud opens on a pull |
| Bar | The bartender wipes a glass, patrons sip, lantern flicker |
| Results | Petals and sparks (win), drizzle and slow bubbles (lose) |

Interaction feedback:
- **Press:** the object squashes slightly and brightens. Release springs back.
- **Open:** a short zoom into the object (ant map zooms into the Map menu, bee zooms into Hero selection). Transitions are interruptible.
- **Reduce motion:** with Android's Remove animations on, the scene is still and screens crossfade.

Performance limits (to protect mid-range phones):
- A target of 60 fps on a mid-range Android phone.
- Compressed textures, a fixed small number of particles per scene (for example under 40), and no full-screen shader that runs on every pixel unless needed.

## 10. Layout zones

All generated scenes are 20:9 landscape and are composed with calm areas for interface:

- **Top 12%:** back button, currency and settings (low detail).
- **Bottom 22%:** primary buttons and tags (soft ground).
- **Objects and subjects:** inside the central 80%, so cropping to other phone ratios never cuts them.

## 11. Decisions and open questions

Decided:
- The currency is called **Nectar** (it was "gems" in earlier drafts).
- Settings is a plain gear in the top right.
- The ad-free purchase is called **Remove ads**.
- The bee's wings are generated as a separate image so they can flutter.

Open: none for the menu structure right now.