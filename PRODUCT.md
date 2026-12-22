# Product

<!-- impeccable:product-schema 1 -->

## Platform

android

Note: Bubble Defense is a Godot game with a custom-rendered UI, not a Compose or Material app. Android system behavior (system Back, edge-to-edge insets, 48 dp touch targets, sp text, Remove animations) applies. Material 3 components do not, because game menus are custom. This is a confirmed deviation for a game, inferred from the game design document.

## Stack

Godot Engine (Mono) 4.5.1 with C#, Android export only, landscape. The menu design is prototyped first as an interactive HTML mock-up of a landscape phone screen and then rebuilt as Godot scenes. Decided in docs/GAME_DESIGN.md.

## Users

Strategy fans who play long sessions (runs of 60 to 150 rounds) and care about builds, hero mods and mastering maps. Teens and adults. They play on Android phones held in landscape, with both thumbs. Casual short-session players are not the primary audience.

## Product Purpose

Bubble Defense is a tower defense game where the player commands backyard bugs against waves of living bubbles. There is no story. Replay comes from many maps (four tiers), four modes per map that change costs and round count (60, 80, 100 and 150 rounds), and heroes won from a gacha and customized with earnable mods. The menus are how a player chooses a map and mode, picks a hero and its mods, collects heroes, and sees progress. Success is that a player can get from opening the app to a running match fast, and never gets lost.

## Positioning

The only tower defense game where the one hero tower is a collected character whose attacks and abilities are rebuilt before each match with earnable mods that cost extra to deploy. Every other tower is free to everyone, and the gacha touches heroes only.

## Operating Context

- Landscape phone, both thumbs, often held for long sessions.
- One main menu, a map and mode picker, a hero and mod loadout screen, a hero collection, a hero gacha banner, a shop for Nectar, settings, and in-match menus (pause, results).
- Ads appear after each finished game. Rewarded ads are optional for bonus Nectar. A paid remove-ads option exists.
- Nectar (the currency, called gems in earlier drafts) is earned and purchasable. Pulls cost 100 Nectar (900 for ten).

## Capabilities and Constraints

- Four map tiers (placeholder names: Lawn, Hedge, Pond, Compost Heap). Four modes per map: Easy, Medium, Hard, Impossible, with cost multipliers x0.85, x1.00, x1.10, x1.25 and 60, 80, 100 and 150 rounds.
- Medals per map and mode form a completion grid and pay Nectar on first clear.
- Six launch heroes (Honey, Captain Stag, Luna, Vex, Queen Bee, Monarch) with Common, Rare, Epic and Legendary rarity. One hero per game. Each hero has 3 mod slots (Attack, Ability, Passive). Mods unlock from that hero's own pop count, and each mod has a weight that raises the hero's deploy cost.
- Ten towers (bugs), all unlocked at launch, each with 3 upgrade paths and 6 tiers, capped by a 9 point budget. Later bugs unlock from a lifetime pop count.
- Gacha: one permanent banner, pity at 50 (Epic or better) and 150 (Legendary), placeholder rates 70, 26, 3 and 1 percent, duplicates give per-hero stars used for skins later.
- Rates, pity counters and costs must be visible (Google Play requires odds disclosure).
- Terminology: round (one wave), game (a full run), map tier, mode, hero, mod, bug (tower), pop, Nectar, coins, stars, medals.
- Undecided: hero numbers, skin prices, exact free Nectar income, art assets.

## Brand Commitments

- Name: Bubble Defense.
- Cartoony art style with chunky, rounded bugs, big eyes and bright colors. Theme is Backyard Bugs: a giant garden seen from bug height.
- No Bloons names or assets.

## Evidence on Hand

docs/GAME_DESIGN.md holds the full design. There are no art assets, logos or screenshots yet. Do not invent real prices, player numbers or reviews. Demonstration content (hero names, mod names, map names) comes from the design doc and is synthetic.

## Product Principles

1. Picking a map is the fastest action from the home screen. Everything else supports the next match.
2. Depth is never hidden. Strategy players see numbers, costs and trade-offs, such as a mod's deploy-cost weight, without extra taps.
3. Spending is honest. Odds, pity counters, prices and what Nectar buys are always on screen where the decision is made. Nothing pressures the player.
4. Free progress is legible. Players always see what they earned, what unlocks next and how far away it is.
5. Navigation never traps. Back always works, every screen is reachable in a few taps, and the player always knows where they are.

## Accessibility & Inclusion

Teens and adults. Text uses sp units and must survive a larger system font. Touch targets are at least 48 dp. Information must not rely on color alone (rarity, mode and medal states carry shape or text too). The Remove animations setting is honored. Gacha and spending flows follow store policy for odds disclosure.
