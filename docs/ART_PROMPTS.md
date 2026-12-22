# Bubble Defense: Image Prompt Pack (v0.2, layered and animated)

You generate these with any image generator. I build the menus and the animation from the results.

Because the scenes move, each scene is made of separate pieces: a **background plate** (the empty scene), **objects** (cut out on a plain background), **foreground leaves**, and **particles**. I place and animate them in the game.

## How to use this

1. **Work in phases (A to F below).** I can build each screen as soon as its phase is done, so you can start with Phase A.
2. **Generate the Home concept first** (Phase A, step 1), 4 variants, and pick the best. It sets the style and the layout for everything.
3. **For every other image, attach the Home concept as a style reference** and add: "Match the art style, color palette and lighting of the attached reference image."
4. **Paste the STYLE block at the start of every prompt**, then the prompt.
5. **Aspect ratio for backgrounds:** 20:9 landscape (for example 2400 x 1080). If your tool only offers 21:9 or 16:9, use that. Keep important subjects inside the central 80%.
6. **Objects and cutouts:** use **transparent PNG output** if your tool supports it. If not, the prompts ask for a plain pure white background, and you can remove it with a background remover (remove.bg, Photopea, Krita or similar). Keep the object's whole silhouette, with no cropping.
7. **No text anywhere in any image.** The game draws all text. If an image has letters, numbers, writing on signs, buttons, frames or a phone around it, regenerate.
8. **Save files** to the folders and names given. Tell me when a phase is done.

## STYLE block (paste first, every time)

```
Stylized hand-painted 2D digital illustration for a mobile game. A bug's-eye view of a lush backyard garden. Bold clean shapes, soft painterly gradients, subtle paper grain, warm golden-hour backlight with gentle rim light. Saturated leaf greens, warm gold, coral and sunflower-yellow accents, with teal haze in the distance. Cartoony and charming, chunky rounded forms, expressive big-eyed insects. No text, no letters, no numbers, no logos, no writing on any sign or label, no interface, no buttons, no frames, no borders, no watermark, no phone mockup.
```

Colors to keep: leaf green, warm gold, coral, sunflower yellow, teal haze, dark soil brown. Avoid neon, purple and blue-violet glow.

## Cutout ending (add to every object and character prompt)

```
Isolated on a plain flat pure white background, no ground shadow, no frame, whole silhouette visible with space around it, no text.
```

---

## Phase A: Home (the garden hub)

Folder: `design/art/home/`

### A1. Home concept (`home-concept.png`). The style anchor and layout guide.

```
[STYLE]
Wide landscape scene, 20:9, a garden hub at golden hour for a mobile game menu, with four clearly separated objects, each a clear focal point. On the left: a flat stone table holding a large hand-drawn map on a green leaf, held down by pebbles, with three tiny ants gathered around it, studying it (map drawn only with trails, berries and little landmarks, no writing). On the right: a friendly round worker bee with big shining eyes sitting on a large coral-pink flower, turned slightly toward the left, lit from behind. In the center background: a charming insect bar built into a hollow log, with a round door, warm lantern light and tiny acorn-cap stools outside. In the center foreground: a small closed flower bud glowing softly with golden light. A winding dirt path runs between them toward a wooden garden gate in the far distance. A few translucent soap bubbles float in the warm sky. Soft out-of-focus leaves frame the edges. The bottom fifth is soft ground with little detail.
```

### A2. Background plate (`home-bg.png`). The empty garden.

```
[STYLE]
Reference: the attached Home concept. Same scene, same lighting, same sky and path, but completely empty. Remove the stone table and map, the ants, the bee and flower, the bar, the bud, and all foreground leaves. Keep the winding dirt path, the distant garden gate, grass, fence, distant trees and warm sky. Leave the left side, the center and the right side open ground where objects will be placed. Wide landscape 20:9. No characters, no buildings, no bubbles.
```

### A3. Objects (cutouts)

Add the Cutout ending to each. Attach the Home concept as a reference.

| File | Prompt (after STYLE) |
|---|---|
| `home-ant-map.png` | A flat stone table holding a large hand-drawn map on a green leaf, held down by four pebbles. The map is drawn only with trails, little berry landmarks and tiny doodle shapes. Three tiny friendly ants stand around the table, studying the map and pointing. Three-quarter front view. |
| `home-bee-flower.png` | A friendly round worker bee with big shining eyes and a small smile, sitting on a large coral-pink flower with a short green stem and two leaves. Three-quarter view, turned slightly left. Draw the bee WITHOUT wings, only small bumps where the wings attach (the wings are made separately in A4). If your tool keeps adding wings, accept it and tell me. |
| `home-bar.png` | A charming insect bar built into a hollow log, seen from the front, with a round wooden door standing open and a warm glow inside, two small hanging lanterns, a leaf awning, and two tiny acorn-cap stools outside. A hanging sign shaped like a tiny shot glass, with no writing. |
| `home-bud.png` | A small closed flower bud on a short green stem with two leaves, glowing softly from within with warm golden light, a few golden sparkles around it. |

### A4. Wings (`home-bee-wings.png`). Optional, for wing flutter.

```
[STYLE]
A pair of translucent bee wings, spread out symmetrically as seen from above, with fine golden veins and a soft sheen, no body. Isolated on a plain flat pure white background, no shadow, no text.
```

### A5. Foreground leaves (`home-fg.png`)

```
[STYLE]
Wide landscape 20:9. Large out-of-focus foreground leaves and blades of grass along the bottom edge and in the two top corners, overlapping and framing, with the whole center left empty and pure white. Isolated on a plain flat pure white background, no text.
```

### A6. Particles (`particles-bubbles.png`, `particles-motes.png`)

Black backgrounds are on purpose. I use them as glowing, see-through effects.

```
[STYLE]
A set of 12 translucent soap bubbles of different sizes with a soft green and gold sheen, evenly spaced, on a pure flat black background. No text.
```

```
[STYLE]
A set of soft glowing golden light specks of different sizes and 6 small dandelion seeds, evenly spaced, on a pure flat black background. No text.
```

---

## Phase B: Map menu (the ants' map)

Folder: `design/art/maps/`

### B1. Map background (`maps-bg.png`)

```
[STYLE]
Wide landscape scene, 20:9, a huge map seen from straight above, drawn by ants on a large dried tan leaf, pinned at the corners with pebbles. Berry juice and soil as ink. Four regions drawn as small landmark scenes made of garden objects, arranged from left to right in order of difficulty: first a grassy lawn with daisy doodles, second a hedge maze drawn with twig lines, third a pond drawn as a teal blob with lily pad stamps, fourth a compost heap drawn with brown mounds and mushrooms. Dotted trails of seeds and pebbles connect the four regions in order. Doodles and landmarks only, no writing, no letters, no numbers. Soft dark vignette at the top and bottom edges, low detail there. No ants in the image (they are made separately).
```

### B2. Ants (`maps-ants.png`). For walking along the trails.

```
[STYLE]
Eight tiny friendly ants seen from above, each in a slightly different walking pose, spaced widely apart. Cartoony, black and deep brown with small bright eyes. Isolated on a plain flat pure white background, no shadow, no text.
```

---

## Phase C: Hero selection (the greenhouse)

Folder: `design/art/heroes/`

### C1. Greenhouse background (`heroes-bg.png`)

```
[STYLE]
Wide landscape scene, 20:9, the inside of a sunlit glass greenhouse, with empty stone plinths of slightly different heights, topped with different blooming flowers. Warm light streams through the glass roof. Soft out-of-focus leaves frame the edges. Top and bottom fifths are low detail. No insects.
```

### C2. Banner art (the only AI images for heroes)

One painting per hero and no group painting: heroes get added later, and a group shot would need repainting each time.

Heroes in a match are drawn in code like the other bugs (`tools/towers/heroes.js`), so no sprite prompts are needed.

For each banner attach two references: `design/art/home/home-concept.png` (style) and that hero's `design/art/heroes/ref/hero-<name>-sprite.png` (colors and accessories). If your tool has no 21:9, use 16:9.

**Honey (Common)**, save as `banner-honey.png`

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and warm lighting of the attached painted garden image. Bold clean shapes, soft painterly gradients, subtle paper grain, gentle warm rim light. Cartoony and charming, chunky rounded forms, big expressive eyes. A hero banner featuring Honey, a friendly and dependable worker bee with fuzzy yellow and dark brown stripes, a coral-red neck scarf, a small leather satchel and clear veined wings, hovering with a determined little smile and her stinger ready. Use the attached character sprite only for the hero's colors, markings and accessories; draw a painted three-quarter view, not top-down. The hero is large in the right half of the image, the whole body in frame. Background: a sunny clover meadow with golden pollen drifting, warm morning light. The left 40 percent is calm, darker and low in detail so the game can put text there. Wide cinematic banner, 21:9. No text, no letters, no numbers, no logos, no interface, no buttons, no frame, no border, no watermark.
```

**Captain Stag (Rare)**, save as `banner-stag.png`

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and warm lighting of the attached painted garden image. Bold clean shapes, soft painterly gradients, subtle paper grain, gentle warm rim light. Cartoony and charming, chunky rounded forms, big expressive eyes. A hero banner featuring Captain Stag, a broad and noble stag beetle with a glossy chestnut shell, two large antler-like mandibles, a teal captain's sash with a brass button and stern heavy brows, lowering his head to charge. Use the attached character sprite only for the hero's colors, markings and accessories; draw a painted three-quarter view, not top-down. The hero is large in the right half of the image, the whole body in frame. Background: a dirt path between mossy roots, dust and pebbles kicked up, low dramatic evening sun. The left 40 percent is calm, darker and low in detail so the game can put text there. Wide cinematic banner, 21:9. No text, no letters, no numbers, no logos, no interface, no buttons, no frame, no border, no watermark.
```

**Luna (Epic)**, save as `banner-luna.png`

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and warm lighting of the attached painted garden image. Bold clean shapes, soft painterly gradients, subtle paper grain, gentle warm rim light. Cartoony and charming, chunky rounded forms, big expressive eyes. A hero banner featuring Luna, a calm pale mint-green luna moth with wide wings ending in long flowing tails, crescent eye spots, a fluffy cream collar, feathery golden antennae and gentle half-closed eyes, floating gracefully. Use the attached character sprite only for the hero's colors, markings and accessories; draw a painted three-quarter view, not top-down. The hero is large in the right half of the image, the whole body in frame. Background: a quiet garden at night under a large moon, soft moonlight on white flowers, deep teal shadows. The left 40 percent is calm, darker and low in detail so the game can put text there. Wide cinematic banner, 21:9. No text, no letters, no numbers, no logos, no interface, no buttons, no frame, no border, no watermark.
```

**Vex (Epic)**, save as `banner-vex.png`

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and painterly finish of the attached painted garden image. Bold clean shapes, soft painterly gradients, subtle paper grain, strong rim light. Stylized cartoon, but dangerous and a little scary, not cute. A hero banner featuring Vex, a venomous scorpion with a glossy dark mahogany-brown armoured shell, two large heavy pincers, eight sharp jointed legs, narrowed glowing venom-green slit eyes under heavy brows, two small fangs, a small compact body, and an oversized segmented tail that is the focus of the picture: thick, raised high and curling well clear of the body, ending in a swollen green venom bulb and a long curved stinger with one glowing drop of poison. Crouched low and about to strike. Use the attached character sprite only for the hero's colors, markings and shape; draw a painted three-quarter view, not top-down. The hero is large in the right half of the image, the whole body and tail in frame. Background: cracked stones and dry roots at dusk, long shadows, a faint green mist, a few soap bubbles with a sickly green glow. The left 40 percent is calm, darker and low in detail so the game can put text there. Wide cinematic banner, 21:9. No text, no letters, no numbers, no logos, no interface, no buttons, no frame, no border, no watermark.
```

**Queen Bee (Legendary)**, save as `banner-queen.png`

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and warm lighting of the attached painted garden image. Bold clean shapes, soft painterly gradients, subtle paper grain, gentle warm rim light. Cartoony and charming, chunky rounded forms, big expressive eyes. A hero banner featuring a regal Queen Bee with a long golden-and-brown striped body, a honeycomb crown, a cream royal ruff with a red jewel and large golden wings, one raised hand commanding a swarm of tiny worker bees. Use the attached character sprite only for the hero's colors, markings and accessories; draw a painted three-quarter view, not top-down. The hero is large in the right half of the image, the whole body in frame. Background: a grand hall of glowing golden honeycomb, rich warm light and rays. The left 40 percent is calm, darker and low in detail so the game can put text there. Wide cinematic banner, 21:9. No text, no letters, no numbers, no logos, no interface, no buttons, no frame, no border, no watermark.
```

**Monarch (Legendary)**, save as `banner-monarch.png`

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and warm lighting of the attached painted garden image. Bold clean shapes, soft painterly gradients, subtle paper grain, gentle warm rim light. Cartoony and charming, chunky rounded forms, big expressive eyes. A hero banner featuring Monarch, a graceful monarch butterfly with huge orange wings edged in black with white dots, a slim dark body with white spots, long curled antennae and kind wise eyes, wings fully spread in flight. Use the attached character sprite only for the hero's colors, markings and accessories; draw a painted three-quarter view, not top-down. The hero is large in the right half of the image, the whole body in frame. Background: a sunset sky above the flower tops, orange petals swept along on the wind. The left 40 percent is calm, darker and low in detail so the game can put text there. Wide cinematic banner, 21:9. No text, no letters, no numbers, no logos, no interface, no buttons, no frame, no border, no watermark.
```

**Brewster (Rare)**, save as `banner-brewster.png`. Attach the Home concept. His sprite is redrawn to match the painting once it exists.

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and warm lighting of the attached painted garden image. Bold clean shapes, soft painterly gradients, subtle paper grain, gentle warm rim light. Cartoon game art with chunky rounded forms and expressive eyes, but a serious, grown-up character: no grin, no wink, nothing cute. A hero banner featuring Brewster, a rhinoceros beetle bartender: huge, heavy-shouldered, calm and stern, an old hand who has seen it all. Glossy dark chestnut shell and one large curved horn rising from his nose. He wears a classic charcoal felt fedora with a pinched crown, a wide brim and a deep coral-red band, pulled low so the brim shades his brow, sitting clearly on his head behind the horn. Narrowed, steady eyes looking straight at the viewer, heavy brows, a firm unsmiling mouth. A thick brown cigar clamped in the corner of his mouth, with a glowing orange ember and a slow curl of grey smoke. A crisp cream shirt with sleeves rolled to the elbows and black sleeve garters, a fitted dark teal waistcoat with brass buttons and a gold watch chain, a black bow tie. With two arms he polishes a glass mug with a white cloth, a third sets a full frothy mug of golden nectar beer firmly on the counter, and a fourth holds a gold coin between its claws. Draw a painted three-quarter view, not top-down. The hero is large in the right half of the image, the whole body and hat in frame. Background: a dim, quiet insect bar inside a hollow log, a polished dark wooden counter, shelves of glowing nectar bottles, low amber lantern light and drifting cigar smoke. The left 40 percent is calm, darker and low in detail so the game can put text there. Wide cinematic banner, 21:9. No text, no letters, no numbers, no logos, no interface, no buttons, no frame, no border, no watermark.
```

**Silk (Rare)**, save as `banner-silk.png`. Spiders are hard for generators: keep her upright on a leaf with a simple background, and state the leg count.

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and warm lighting of the attached painted garden image. Bold clean shapes, soft painterly gradients, subtle paper grain, gentle warm rim light. Cartoony and charming, chunky rounded forms, big expressive eyes. A hero banner featuring Silk, a friendly golden garden spider drawn as a cute cartoon character, not realistic, not hairy, not scary. She has a round, plump golden-yellow abdomen with a dark chestnut-brown stripe pattern and a cream cross mark, a small rounded rust-brown head with just two big, shining, friendly eyes and a small smile, and a thin teal silk scarf. She has exactly eight legs, four on each side, each leg thick, smooth and clearly jointed, banded in gold and brown, with the legs spread in a stable, balanced stance so every leg can be counted. She stands upright on a broad green leaf, facing the viewer in a relaxed three-quarter pose, one front leg raised and holding a glinting silk thread that curls up and away. Draw a painted three-quarter side view, not top-down. The hero is large in the right half of the image, the whole body and all eight legs in frame. Background: a simple, soft, out-of-focus garden at golden hour with a few large leaves and one small dewy web in the far distance, and a couple of soap bubbles. The left 40 percent is calm, darker and low in detail so the game can put text there. Wide cinematic banner, 21:9. No text, no letters, no numbers, no logos, no interface, no buttons, no frame, no border, no watermark.
```

**Rolo (Rare)**, save as `banner-rolo.png`

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and warm lighting of the attached painted garden image. Bold clean shapes, soft painterly gradients, subtle paper grain, gentle warm rim light. Cartoony and charming, chunky rounded forms, big expressive eyes. A hero banner featuring Rolo, a sturdy, cheerful dung beetle: a broad, rounded matte olive-brown shell with a warm copper sheen, a flat shovel-shaped head with small ridged horns, strong thick back legs with tiny gripping claws, a battered little tan work cap, and a determined, good-natured grin. He is pushing a huge ball of packed clay and earth, taller than himself, with pebbles and a little clover leaf stuck in it, braced on his front legs and leaning into it with all his weight, dust kicking up behind him. Draw a painted three-quarter view, not top-down. The hero and the ball are large in the right half of the image, the whole body and the whole ball in frame. Background: a dry curving dirt track through the garden with grass tufts and scattered pebbles, low late-afternoon sun, drifting dust. The left 40 percent is calm, darker and low in detail so the game can put text there. Wide cinematic banner, 21:9. No text, no letters, no numbers, no logos, no interface, no buttons, no frame, no border, no watermark.
```

**Dot (Epic)**, save as `banner-dot.png`

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and warm lighting of the attached painted garden image. Bold clean shapes, soft painterly gradients, subtle paper grain, gentle warm rim light. Cartoony and charming, chunky rounded forms, big expressive eyes. A hero banner featuring Dot, a brave and kind ladybug guardian: a glossy, domed coral-red shell with seven bold black spots, a small black head with white cheek patches and big warm shining eyes, short black antennae with golden tips, and a small round golden charm pendant on a thin chain at her neck. Her shell wing-cases are lifted slightly open to show delicate translucent wings underneath, and she stands tall and protective, one front leg held out in front of her as if shielding someone behind her, with a determined, gentle smile. Draw a painted three-quarter view, not top-down. The hero is large in the right half of the image, the whole body in frame. Background: a garden gate at the end of a path at golden-hour sunset, warm light streaming through the leaves, a few soft golden light motes and a glossy soap bubble drifting in from the left that she stands ready to stop. The left 40 percent is calm, darker and low in detail so the game can put text there. Wide cinematic banner, 21:9. No text, no letters, no numbers, no logos, no interface, no buttons, no frame, no border, no watermark.
```

---

## Phase D: Bar (the shop)

Folder: `design/art/bar/`

### D1. Bar background (`bar-bg.png`)

```
[STYLE]
Wide landscape scene, 20:9, the cozy inside of an insect bar built in a hollow log: curved wooden walls, a long polished bar counter across the lower middle, shelves of small glowing nectar bottles on the back wall, hanging lanterns, a round window showing the garden at golden hour. No characters, no drinks on the counter. Top and bottom fifths are low detail.
```

### D2. Characters (cutouts)

Add the Cutout ending to each.

| File | Prompt (after STYLE) |
|---|---|
| `bar-bartender.png` | A friendly ladybug bartender wearing a small apron, polishing a tiny thimble glass with a cloth, seen from the front, upper body only. |
| `bar-patrons.png` | Three insect patrons side by side, spaced apart: a beetle, a moth and a bumblebee, each sitting on an acorn-cap stool holding a tiny glass, side view. |

### D3. Drinks (`bar-drinks.png`). Each one is a Nectar pack.

```
[STYLE]
Five servings of glowing golden nectar in increasing size, evenly spaced in a row: a single tiny shot glass, a tray of three shots on a leaf, a tall bottle with a cork, a small wooden barrel, and a large brass-hooped keg. No labels, no writing. Isolated on a plain flat pure white background, no shadow, no text.
```

---

## Phase E: Bloom (the pull)

Folder: `design/art/bloom/`

| File | Prompt (after STYLE) |
|---|---|
| `bloom-bg.png` | Wide landscape scene, 20:9, a garden clearing at dusk with a mossy stump in the center and soft mist over the grass. The sky is deep teal fading into warm orange at the horizon. No bud, no flower on the stump, no characters. Top and bottom fifths low detail. |
| `bloom-bud-closed.png` | A large closed flower bud, glowing from within with warm golden light, with a few leaves. Add the Cutout ending. |
| `bloom-bud-open.png` | The same large flower fully bloomed, petals open wide, radiant light pouring out of the center. Add the Cutout ending. |

Fireflies and petals come from the particle sets (A6).

---

## Phase F: Results and splash

Folder: `design/art/misc/`. Single images. I animate them with particles.

| File | Prompt (after STYLE) |
|---|---|
| `win.png` | Wide landscape scene, 20:9, a garden at sunrise. Golden light over the lawn, dew sparkling on every leaf, a small group of friendly bugs (a bee, a beetle, a ladybug) celebrating in the distance. A calm, clear area in the middle and bottom for results. |
| `lose.png` | Wide landscape scene, 20:9, a garden at overcast dusk. Large glossy soap bubbles have drifted over the lawn and flower beds, reflecting a dim sky. A few small bugs look up at them, worried but not scared. Gentle mood, never scary. A calm, clear area in the middle and bottom for results. |
| `splash.png` | Wide landscape scene, 20:9, a backyard at golden hour. On the right in the distance, a big old garden sprinkler combined with a bubble machine sprays thousands of glossy soap bubbles across the garden. In the foreground on the left, a small group of curious bugs look up at the bubbles. The center is clear and calm for a logo to be placed later. |

---

## Checks before you send images

- No text, letters, numbers, logos, writing on signs, buttons or borders.
- Backgrounds really are empty (no extra characters or objects that should be separate layers).
- Cutouts have their whole silhouette and a clean edge.
- Calm areas (top fifth, bottom fifth) are low detail.
- All images share the same style, palette and light. If one drifts, regenerate it using the Home concept as a reference.

## File list

| Folder | Files |
|---|---|
| `design/art/home/` | `home-concept.png`, `home-bg.png`, `home-ant-map.png`, `home-bee-flower.png`, `home-bar.png`, `home-bud.png`, `home-bee-wings.png`, `home-fg.png`, `particles-bubbles.png`, `particles-motes.png` |
| `design/art/maps/` | `maps-bg.png`, `maps-ants.png` |
| `design/art/heroes/` | `heroes-bg.png`, `banner-<name>.webp` or `.png`, one per hero |
| `design/art/bar/` | `bar-bg.png`, `bar-bartender.png`, `bar-patrons.png`, `bar-drinks.png` |
| `design/art/bloom/` | `bloom-bg.png`, `bloom-bud-closed.png`, `bloom-bud-open.png` |
| `design/art/misc/` | `win.png`, `lose.png`, `splash.png` |

---

## G. Sub-menu paper panel (Maps, Heroes and the other screens that open from Home)

One reusable image. It sits over the dimmed Home garden, and the map tiles / hero tiles are drawn on top of its empty paper.
Do NOT paste the STYLE block here: it says "no frames, no borders", which this image needs. This prompt carries its own style.

| File | Notes |
|---|---|
| `design/art/panel/paper-panel.png` | Landscape, about 2:1 or the widest ratio your tool allows. Plain white background outside the panel. |

```
A hand-painted 2D game UI panel in a stylized cartoony backyard-garden style: one large sheet of warm cream parchment paper, slightly curled and worn at the corners, with subtle paper grain and soft fibre texture. The paper is framed on all four sides by a border of real-looking twigs and thin sticks, lashed together at the four corners with green vines and twine, with a few small leaves and tiny moss patches on the twigs. Golden-hour warm light, soft painterly shading, chunky rounded forms, a gentle drop shadow under the whole panel. The inside of the paper is completely EMPTY, flat and evenly lit: no drawings, no map, no stains, no text, no marks, so that interface content can be placed on it. The twig frame is thin, about 6 percent of the image width on each side, so the paper takes up most of the image. Landscape orientation, wide aspect ratio about 2:1, the panel fills the image edge to edge with a small margin. Isolated on a plain flat pure white background. No text, no letters, no numbers, no logos, no characters, no insects, no buttons, no watermark.
```

Tips: if the tool draws too much clutter, add "minimal, clean, simple twig frame". If the paper comes out with a pattern, add "plain blank paper, no pattern". After it is generated, the white outside the twigs is removed with the cutout script.

---

## Phase H: Towers (the nine bugs)

Folder: `design/art/towers/`. Designs, upgrade paths and animation are in `docs/TOWERS.md`.

**How the towers are drawn.** The map is seen from directly above, so every tower is drawn **top-down, facing straight up**, and the game rotates it toward its target. Do not use the garden STYLE block for these (it is a side view with a background). Use the TOWER STYLE block below instead.

**Always attach the Home concept as a style reference**, and for evolved forms also attach that bug's **base image**.

### TOWER STYLE block (paste first, every tower prompt)

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the art style, palette and warm golden-hour lighting of the attached reference. A single cartoony insect seen from DIRECTLY ABOVE (top-down view), facing straight UP: the head at the top of the image, the tail at the bottom, perfectly symmetrical left to right. Chunky rounded shapes, a bold clean silhouette, soft painterly shading, subtle paper grain, a warm rim light from the top left, big friendly expressive eyes. Square image, the insect centered and filling about 70 percent of the frame. Isolated on a plain flat pure white background, no ground shadow, no frame, the whole silhouette visible with space around it. No text, no letters, no numbers, no logos, no interface, no watermark.
```

Colors: leaf green, warm gold, coral, sunflower yellow, teal, dark soil brown. Avoid neon and purple.

### H1. Base forms (do Bee, Bombardier Beetle, Spittlebug and Dragonfly first)

Save as `<bug>-base.png`. Bugs marked **no wings** get their wings from the wings prompts below, so the wings can flutter. If your tool keeps drawing wings, accept it and tell me.

| File | Prompt (after TOWER STYLE) |
|---|---|
| `bee-base.png` | A slim, plucky scout bee with yellow and dark brown stripes, a pointed abdomen ending in a small stinger at the bottom, two short antennae at the top, six small legs, and big shining eyes. **No wings**, only two small bumps at the shoulders where wings attach. |
| `beetle-base.png` | A rounded bombardier beetle with an orange head and thorax and glossy dark teal-black wing cases with a center line. Its abdomen tip curls up and forward over its back like a small cannon barrel, ending in a round orange nozzle that points up past its head. Six short legs. |
| `spittlebug-base.png` | A round, fluffy mound of white soap foam seen from above, with a small green nymph peeking out of the top edge: only its head with two big friendly eyes is visible, facing up. Soft pearly highlights on the foam, no color tint on the foam. |
| `dragonfly-base.png` | A slender emerald-teal dragonfly with a long segmented body, a big rounded head at the top with huge wrap-around eyes, and a thin tail at the bottom. **No wings**, only small bumps at the shoulders where the wings attach. |
| `firefly-base.png` | A dark, slim firefly with a rounded head and two long antennae at the top, and a large, softly glowing lantern abdomen in warm gold-green at the bottom. **No wings**, only small bumps at the shoulders. |
| `mosquito-base.png` | A tiny, thin mosquito with a long proboscis pointing straight up past its head like a lance, six long thin legs spread out, one big expressive eye, and a slim striped body. **No wings**, only small shoulder bumps. |
| `cricket-base.png` | An olive-brown cricket with big folded back legs on both sides, long antennae curving back over its body, and its folded wings raised slightly on its back with a visible vein pattern, as if singing. A cheerful face. |
| `mantis-base.png` | A bright leaf-green praying mantis with a triangular head at the top, big eyes, and two folded scythe arms held up in front, wings folded flat on its back. Slim body, four thin legs. |
| `snail-base.png` | A friendly round snail seen from above, with a large swirled shell in warm brown and gold, a soft cream-grey body, two eye stalks with big shining eyes at the top, and a glossy slime shine on the body. |

### H1. Wings (separate, for the four flying bugs)

Attach the matching base image so the wings fit. Save as `<bug>-wings.png`.

| File | Prompt (after TOWER STYLE, but with "no insect body") |
|---|---|
| `bee-wings.png` | A pair of translucent bee wings spread out symmetrically as seen from above, each wing a rounded teardrop with a fine golden vein pattern and a soft sheen, joined at the center, no body. |
| `dragonfly-wings.png` | Two pairs of long, clear dragonfly wings spread out symmetrically as seen from above, with a fine teal-gold vein web and a small dark mark near each tip, joined at the center, no body. |
| `firefly-wings.png` | A pair of short, glassy beetle-like wings spread out symmetrically as seen from above, smoky translucent with fine veins and a faint warm glow, joined at the center, no body. |
| `mosquito-wings.png` | A pair of narrow, delicate translucent mosquito wings spread out symmetrically as seen from above, with thin dark veins and a soft sheen, joined at the center, no body. |

### H1. Effects sheet 1 (`fx-sheet-1.png`)

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the attached reference style. A neat sheet of separate small game effect sprites arranged in a clean grid with plenty of empty space between them: (1) a small golden bee sting dart pointing up, (2) a round dark bomb with a lit spark fuse, (3) a tiny mini bomb, (4) a glob of white soap foam, (5) a round flat foam puddle seen from above, (6) a round puff of orange and yellow explosion smoke, (7) a soft glowing golden light orb, (8) a small puff of brown dust. Each item is drawn separately, seen from above. Isolated on a plain flat pure white background. No text, no letters, no numbers, no watermark.
```

### H3. Effects sheet 2 (`fx-sheet-2.png`)

```
Stylized hand-painted 2D digital illustration for a mobile game, matching the attached reference style. A neat sheet of separate small game effect sprites arranged in a clean grid with plenty of empty space between them: (1) a thin translucent swirling wind ring, (2) a thin silver needle pointing up, (3) a small cluster of three golden music notes, (4) a soft round sound-wave ring, (5) a bright golden crescent blade, (6) a glob of green-grey slime, (7) a flat round shiny slime patch seen from above, (8) a small green poison bubble, (9) a golden sparkle burst, (10) a chunky green upward arrow. Each item is drawn separately. Isolated on a plain flat pure white background. No text, no letters, no numbers, no watermark.
```

### H2 and H4. Evolved forms

Attach the **base image of the same bug** and write:

```
[TOWER STYLE]
Reference: the attached base image of the same insect. Keep the same bug, the same top-down view, the same facing up, the same size and the same art style, but it has evolved: <EVOLVED DETAIL>. Keep the silhouette close to the base so it swaps in place.
```

Save as `<bug>-<path>.png`. **Replace `<EVOLVED DETAIL>` with the row below.** For bugs without wings in the base, keep no wings.

| File | `<EVOLVED DETAIL>` |
|---|---|
| `bee-rapid.png` | leaner and more aggressive, with a second pair of small stingers at the tail, racing stripes in orange, and a streamlined body |
| `bee-piercing.png` | a long, glinting silver spear-stinger at the tail, a slightly bigger body, and a proud look |
| `bee-homing.png` | small goggles over big eyes, longer antennae with glowing golden tips, and a slightly broader body |
| `beetle-bigblast.png` | a swollen, red-hot, glowing abdomen and a wider nozzle, with a faint heat shimmer |
| `beetle-cluster.png` | an abdomen with several small round nozzles clustered at the tip, like a bunch of little pods |
| `beetle-mortar.png` | two parallel tail cannon barrels side by side, with small smoke puffs |
| `spittlebug-slippery.png` | a larger, glossier foam mound with teal and golden highlights and a slick wet shine |
| `spittlebug-corrosive.png` | yellow-green acid foam with fizzing bubbles and a few popping blobs, a slightly sour look |
| `spittlebug-flood.png` | a bigger foam mound with a ring of water pooling around it and two tiny floating leaves |
| `dragonfly-chill.png` | frosted ice-teal body with pale blue-white frost patterns and crystal tips |
| `dragonfly-gale.png` | a slightly bigger body with curved wind streak lines flowing around it |
| `dragonfly-whirl.png` | a spiral pattern on the body and a faint swirling ring around it |
| `firefly-focus.png` | one big bright lens-like glowing abdomen with a white-gold core |
| `firefly-multi.png` | a three-lobed glowing abdomen, with glowing tips on the antennae |
| `firefly-heat.png` | an orange-red hot glowing abdomen with a heat shimmer, slightly scorched look |
| `mosquito-eagle.png` | one oversized scope-like eye with a golden ring and a longer proboscis |
| `mosquito-heavy.png` | a thicker, sturdier body and a much bigger needle-like proboscis |
| `mosquito-marksman.png` | a tiny feathered hunter's cap on its head and a fine, polished needle |
| `cricket-chorus.png` | a tiny circle of golden music notes floating around it, wings raised wider |
| `cricket-resonance.png` | large wings shaped like round speaker membranes with ring patterns, and a deeper brown color |
| `cricket-serenade.png` | a warm gold sheen on the wings and tiny gold coin sparkles around it |
| `mantis-orbit.png` | forearms with golden glinting edges and two small golden blades floating beside it |
| `mantis-sweep.png` | huge, wide-spread scythe arms |
| `mantis-tornado.png` | green and white spiral wind swirling around the scythe arms |
| `snail-sticky.png` | an amber, glossy shell dripping golden glue, with a sticky shine |
| `snail-sinkhole.png` | an earthy brown shell over a small dark swirling hole in the ground below it |
| `snail-bog.png` | a mossy shell with two tiny mushrooms growing on it, and green slime |

### File list for Phase H

```
design/art/towers/
  <bug>-base.png            (9)
  <bug>-wings.png           (4: bee, dragonfly, firefly, mosquito)
  fx-sheet-1.png, fx-sheet-2.png
  <bug>-<path>.png          (27 evolved forms)
```

**Suggested order, so I can build the first map early:** `bee-base`, `beetle-base`, `spittlebug-base`, `dragonfly-base`, `bee-wings`, `dragonfly-wings`, `fx-sheet-1`. Then the 12 evolved forms for those four bugs. Then the other five bugs.
