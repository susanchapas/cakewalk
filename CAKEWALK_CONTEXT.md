# Cakewalk: Complete Design and Game Context

This file holds everything decided so far for **Cakewalk**: the game plan, the brand and UI design system, every token value, every component, every asset, and the Unity implementation notes. It is written as context for an AI coding agent or a developer working in the Unity codebase. When this file and a guess disagree, this file wins.

- Engine: **Unity** (UI Toolkit preferred; uGUI and TextMeshPro notes included).
- Source of truth for the design system: the "Cakewalk" Design System artifact (https://claude.ai/artifact/BwmF2kzaSEk7RRqGGWYaqE). Its files follow the paths in section 9.
- All UI sizes are in pixels at the **1920 x 1080 reference resolution**.
- The CSS and HTML in this file are reference drawings that pin down exact values. The shipping target is Unity.

## Contents

1. Game overview
2. Hard rules and design decisions (read first)
3. Brand book
4. Design tokens (every value)
5. Components (every component)
6. Assets (every file)
7. Reference styling (component CSS)
8. Unity implementation
9. Design system file map
10. Open questions to reconcile

---

## 1. Game overview

### Identity

| | |
| --- | --- |
| Title | Cakewalk |
| Genre | 3D physics comedy delivery game ("strand" style, like Death Stranding) |
| Camera | Third person |
| Art style | Low poly, cartoon comedy, with dog-pun street signs (for example "No Barking" signs in place of "No Parking") |
| UI archetype | Playful Tactile, cozy chaos |
| Core tension | Keep a fragile cake upright on a physics wagon while using, and suffering from, a flea infestation to get past suburban hazards |
| Bakery | **Le Pawtisserie**, a bakery with dog delivery workers |
| Head baker | **Mrs. Crumb**, who answers questions through scripted dialogue |
| Town | **Butterhill** |

### Story

A cute courier dog (the player) pulls a fragile three-tier birthday cake on a wagon across the town of Butterhill to a little girl.

**First level:** the cake is for **Emma**, an 8-year-old at an orphanage who loves princess stories, doggies and cake. She writes to Mrs. Crumb asking for a magic birthday cake so the other kids will share it and be her friends, and offers her favorite princess book in exchange. Her letter is shown as crayon drawings with UI dialogue and soft, distantly sad music.

### Hazards and enemies

- Cars, mud, ice, water, and frosting-stealing cats and squirrels.
- Dog pound officers (also dogs) patrol and catch loose dogs.
- The player picks up fleas from dumpsters. Fleas make the dog scratch and can damage the cake, so they must be washed off quickly.

### Levels (districts)

1. Bakery Row (tutorial)
2. Market District
3. Riverside Park
4. Hilltop Heights

Each new district adds a new hazard.

### Controls (keyboard and mouse)

| Input | Action |
| --- | --- |
| WASD | Move |
| Mouse | Camera; aim and throw |
| Space | Hop |
| Ctrl | Sprint |
| F | Bark |
| T | Talk |
| X | Shake off |

### Win and lose

- **Win:** deliver the cake with integrity above 0. Earn one to three stars.
- **Lose:** cake integrity hits 0, or pound officers catch the dog three times.

### Mechanics

**Physics**

- Wagon towing (core): the wagon is jointed to the player and swings on turns, stops and slopes.
- Cake integrity (core): hits, water, mud and cars lower a 0 to 100 score and can knock tiers off.
- Surfaces and ramps (additional): mud, ice and cobblestone change wagon handling. Random objects work as ramps.

**Tactical maneuvering**

- Dog pound stealth (core): officers patrol with raycast vision cones. The player hides behind cars and hedges.
- Flea removal (core): fleas are removed by moving through sources of clean water, which opens a bathing mini-game in a new scene (Nintendogs style).
- Bark and bone decoy (additional): barks lure officers. Bones lure cats and squirrels.

**Progression**

- District unlocks (core): each new district adds a new hazard.
- Star rating (core): stars from cake integrity unlock the next district.
- Wanted level (additional): each sighting adds more and faster officers.

**In-game economy**

- Treats (core): the currency, found on risky routes.
- Bakery carts (core): spend treats on cake repairs and wagon upgrades.
- Flea colony (additional): fleas are spent on distractions but cause scratching. Water washes them off in a short cutscene. Muddy puddles do not. A Nintendogs-style bath lets the player scrub off fleas with the mouse.

**Social interaction**

- Neighbor favors (core): scripted NPCs give tips and pay treats for favors.
- Mrs. Crumb (core): the head baker answers questions through script.
- Animal relationships (additional): treats make cats and squirrels friendly. Barks and fleas make them hostile.

**Extra gimmicks**

- Zoomies treat: a golden treat in traffic gives a short burst of speed and invincibility.
- Wet shake: the player shakes off water or mud onto nearby NPCs.
- Mail carrier rivalry: the player barks at her on sight, which can alert officers.

### Content inventory

- **Player and ally:** player (third-person controller), wagon, three-tier cake, flea colony.
- **AI:** dog pound officers, van, squirrels, cats, pigeons, traffic cars, mail carrier.
- **NPCs:** Mrs. Crumb, crossing guard, vendor, gardener, dog wash attendant, party host.
- **Terrain:** one Unity Terrain with hills, a river, a park, roads, houses, shops and trees.
- **Props:** dumpsters, hydrants, sprinklers, puddles, parked cars, ramp objects, punny signs, dog wash.
- **Instantiation:** a bark raycast spawns a noise marker where the ray hits, and the bark also spawns a bark burst sprite at the dog's mouth (see Bark effect). Others: thrown bone decoy, dog pound van, random ramps, zoomies treats.
- **Pickups:** treats, golden zoomies treats, frosting patches.
- **Effects:** frosting splat, water and mud splash, flea swarm, bubbles, bark bursts.
- **Sound and music:** a theme per district, bath theme, barks, wagon rattle, car horns, animal sounds.
- **Scripts:** player, player name, wagon, cake integrity, officer AI, flea colony, bath mini-game, dialogue, level manager.
- **Scenes:** main menu, four districts, dog wash.

---

## 2. Hard rules and design decisions (read first)

These came directly from the creator's feedback while the system was built. Treat them as requirements.

**Look and feel**

1. The style is bright, shiny and kawaii: saturated candy colors, glossy jelly stickers, warm brown outlines, white die-cut rims, soft warm shadows, paper grain and crafty details (gingham, sprinkles, washi tape, confetti). Flat, minimal or plain "clean" UI is wrong for this game.
2. Never use black or near-black outlines or hard offset block shadows in the UI. Outlines are `cinnamon` (#7A5446); shadows are soft and tinted with cinnamon. The provided bark burst art is the one exception and keeps its black.
3. Colors are the saturated reference palette (Airplane View, Peony Bundle, Pure Sun, Limeade, Autumn Lavender, Bubble Gum, Tomato Jam, Monet Ponds, Tropical Rain), pushed slightly brighter. Do not go back to milky or washed-out pastels.
4. Fonts: **DynaPuff** for display, **Quicksand** for body. Every UI sample must render in these brand fonts, never a system fallback.
5. Title pills, ribbons, speaker name tags and labels always sit **level**. Never rotate a tag or label. Only pinned paper (the wanted poster and its photo) may sit at a slight angle.
6. The stamina meter fill has **no gloss highlight**. It uses slowly moving white candy stripes instead.
7. Meter fills must clearly contrast with the empty track: tracks are dark `chocolate` (#5C3B2E) with tiny light polka dots.

**Accessibility**

8. Text contrast is WCAG **AAA**: 7:1 for normal text, 4.5:1 for large text (24px and up, or 19px bold and up). Small text only sits on cream, frosting, parchment, pure-sun or limeade. Text on every other fill is large.
9. Icons inside colored buttons, icon buttons and tags must **never share the color of their fill**. Use the mocha **ink** icon set (`*-ink.svg`) there; it reads at 4.7:1 or better on every fill. Full-color icons are for light backgrounds and the HUD.
10. Status never relies on color alone: always pair a color with an icon and a word.
11. Offer a "Calm UI" setting that stops jitter, pulse, wobble, pop, candy-stripe motion and confetti drift.

**Specific components**

12. The **wanted poster** is only: torn paper (torn top and bottom), two washi tape strips, the word "Wanted" (no sparkles or other decoration around it), an instant photo with its caption written on the frame, and a reward button below. No description lines, no "last seen" text, no tear-off tabs.
13. The **"Delivered!" level clear card** has a dense band of confetti and sprinkles (about 200 pieces) hugging its border, spilling slightly inside and well outside. Confetti never covers the title, stars or buttons.
14. The **wagon** is a classic red steel kids' wagon with **no branding**: cherry red body, white pinstripe, black tires with white hubcaps, a long T-handle.
15. The **bark bursts** keep their exact center pivot (128, 128). The sound lines are thin (7px) plain black lines with sharp corners and flat, square-cut ends. Nothing in the bark is rounded. The spiky burst stays yellow `#ffd23f` with a black outline.

---

## 3. Brand book

Cakewalk is a 3D physics comedy delivery game. You pull a very fragile cake through the suburbs on a wobbly wagon while a flea infestation both helps and hurts you. The look is **Playful Tactile**, or cozy chaos, in a bright kawaii key: saturated candy colors, glossy jelly pills, warm brown outlines and die-cut stickers with a white rim, on grainy cream paper with gingham, sprinkles and washi tape. Every screen should look like a sheet of shiny puffy stickers. Reference points are *Animal Crossing*, *Pokopia* and *Overcooked*.

The game is built in Unity. Every size in this system is given at the **1920 x 1080 reference resolution**, and the Unity section explains how to carry tokens, stickers and springs into UI Toolkit or uGUI.

### Core identity

| | |
| --- | --- |
| Title | Cakewalk |
| Genre | 3D physics comedy, Death Stranding style delivery |
| Archetype | Playful Tactile, cozy chaos |
| Core tension | Keep a fragile cake upright on a physics wagon while using, and suffering from, a flea infestation to get past suburban hazards |
| Feel | Bouncy, shiny, kawaii. Everything is a glossy die-cut sticker on grainy cream paper. |

Three rules hold the whole system together:

1. **Every interactive thing is a die-cut sticker.** It has a thin `cinnamon` outline, a white `frosting` rim around that, and a soft, warm `shadow-sticker` underneath. Nothing is black and nothing has a hard shadow.
2. **Mocha text, sized for its fill.** Small text sits only on cream, frosting, parchment, pure-sun or limeade, where `mocha` reads at 7:1 or better. Every other fill is saturated, so text on it is large (24px, or 19px bold) and reads at 4.5:1 or better, which is AAA for large text. The dark ground, `tropical-rain`, takes large white text.
3. **Everything springs.** Nothing moves linearly. Elements overshoot a little and settle, like a cake on a wagon.

### Voice and copy

The game talks like a friendly neighbor who has seen a lot of dogs. Warm, short and a little silly, never mean to the player.

- Write in second person and present tense: "You dropped a layer." Use "we" only for the neighbors.
- Buttons are verbs in sentence case, one to three words: "Start delivery", "Keep walking", "Retry".
- Tags and meter labels are UPPERCASE `label` style, one or two words: "STAMINA", "STRIKE 2", "FRAGILE".
- Save the exclamation mark for reward moments and urgent warnings, one at a time: "Delivered!", "Catcher nearby!"
- Gentle dog and baking puns are welcome once per screen at most: "Fetching...", "A piece of cake. Mostly."
- Use numerals for counts and scores: "Strike 1 of 3", "1,280 treats".
- Button prompts name the input inside a `.ck-key` cap: "[X] Hold to scratch".
- No emoji in UI text. Use the sticker icons in `assets/Icons` instead.

Sample lines:

> Oh, a three-layer lemon cake! Mind the sprinklers on Maple Street, dear.
>
> Cake took a hit. Two layers left.
>
> Strike 2 of 3. The dog catcher is on your street.

### Color

Saturated candy colors on warm cream paper, drawn in soft brown. The palette comes from the reference swatches (Airplane View, Peony Bundle, Pure Sun, Limeade, Autumn Lavender, Bubble Gum, Tomato Jam, Monet Ponds, Tropical Rain), pushed a little brighter so they glow under the gloss.

#### Core

| Token | Hex | Role | Text on it |
| --- | --- | --- | --- |
| `mocha` | #4A3028 | All text | (ink) |
| `cinnamon` | #7A5446 | Every outline, and the hue of every soft shadow | (line) |
| `cocoa` | #634539 | Secondary text | 8.2:1 as text on `cream` |
| `cream` | #FFF8F1 | Main paper and screen ground, with paper grain | Mocha 11.4:1 |
| `frosting` | #FFFFFF | The white sticker rim, gloss, raised paper | Mocha 12.0:1 |
| `parchment` | #FFF1D6 | Old paper: wanted posters, recipe cards, notes | Mocha 10.8:1 |
| `latte` | #F3E3D7 | Toggle tracks when off, quiet wells | Mocha 9.6:1 |
| `chocolate` | #5C3B2E | Meter tracks, with tiny polka dots | (track) |
| `pure-sun` | #FFD84A | Cards, rows, secondary buttons, gingham, reward gold | Mocha 8.7:1 |
| `limeade` | #C9DB5A | Success, candy-striped stamina, toggles and checks when on | Mocha 7.9:1 |
| `peony-bundle` | #FF9AAA | Primary buttons, damage, strikes | Mocha 6.0:1, large text |
| `airplane-view` | #7FB2F0 | Tactical UI and water | Mocha 5.5:1, large text |
| `tomato-jam` | #F0845C | Active and selected fills, the Play pill, treats | Mocha 4.7:1, large text |
| `cherry` | #E8473F | The wagon's red paint and small accents | (no text) |
| `brick` | #B8322B | Headline red on parchment, 24px and up | 5.3:1 on `parchment` |
| `berry` | #CF4F86 | Selection ring only | (ring) |

#### Accents

| Token | Hex | Role | Text on it |
| --- | --- | --- | --- |
| `bubble-gum` | #FF8EC4 | The player's dog: the paw, collar, map marker, name tag, cosmetics | Mocha 5.7:1, large text |
| `autumn-lavender` | #C3B6F2 | Rare and secret: shortcuts, recipe cards, nap and dream moments | Mocha 6.5:1, large text |
| `monet-ponds` | #B5BA62 | Flea infestation: the ITCHY tag, flea timers, scratch prompts | Mocha 5.8:1, large text |
| `tropical-rain` | #008471 | The dark ground: the pound screen and night levels | White 4.6:1, large text |

Semantic aliases sit on top of the brand names. Prefer them in code so roles stay clear: `ink`, `ink-muted`, `line`, `rim`, `surface`, `surface-raised`, `surface-card`, `surface-well`, `meter-track`, `danger`, `success`, `tactical`, `active`, `ring`, `reward`, `itchy`, `player`, `rare`, `surface-deep`, `ink-on-deep` and `scrim`.

Rules:

- Set all text in `ink` (`mocha`). Use `ink-muted` (`cocoa`) for hints and captions on `cream`, `frosting` or `parchment`.
- Put small text (below 24px, or below 19px bold) only on `cream`, `frosting`, `parchment`, `pure-sun` or `limeade`. Labels on every other fill are DynaPuff at 24px or larger, or `label` style (20px and up, bold).
- Outline every sticker in `line` (`cinnamon`), never in `mocha`. Tint every shadow with `cinnamon`. Never use black or grey shadows.
- Fill meters on a `meter-track` (`chocolate`): Limeade reads at 6.5:1 on it and Peony Bundle at 4.9:1.
- On `tropical-rain`, set only large text directly on the ground, in `ink-on-deep` (white). Put anything smaller on a `frosting` card. Switch the selection ring to `pure-sun` there (3.3:1).
- Use `peony-bundle` for one primary action per screen and for anything that hurts the cake or the dog.
- Keep `airplane-view` for water, maps and pausing, so the player learns that blue means "plan".
- Use `bubble-gum` only for the player's own dog, so the player can always find themselves on the map and in a crowd of neighbors' pets.
- Save `cherry` for the wagon and `brick` for wanted-poster headlines, so red always points at the wagon or at trouble.
- `pure-sun` doubles as reward gold. Mark rewards with the sparkle icon so they read apart from ordinary yellow cards.
- `berry` is reserved for the selection ring. Never fill a surface with it.
- Dim gameplay behind menus with `scrim` (Mocha at 45%).
- Keep title pills, ribbons and name tags level. Never rotate a tag or label; only pinned paper (posters, photos) may sit at a slight angle.
- Use no more than three accent colors on one screen, plus the core paper and ink. Confetti is the one exception.
- Status colors never appear alone. Pair each with an icon and a word: a strike badge plus "STRIKE 2", a check plus "DELIVERED", a flea plus "ITCHY".

### Typography

Two rounded families, both under the SIL Open Font License, with static TTFs in `fonts/` for Unity and the web.

- **DynaPuff** (`display`), 600 and 700. Chunky, puffy and tightly tracked. Logos, level clears, wanted posters, button labels and HUD numbers.
- **Quicksand** (`body`), 500 to 700, used at 600 or 700 so its strokes hold on `cream`. Menus, dialogue, hints and settings.

| Style | Size / line | Use |
| --- | --- | --- |
| `display-xl` | 120 / 108, 700 | "Delivered!", title screen |
| `display-lg` | 72 / 72, 700 | Screen titles, the wanted poster |
| `display-md` | 48 / 52, 700 | Panel headings |
| `display-sm` | 32 / 36, 600 | Button labels, card titles |
| `hud-number` | 44 / 44, 700 | Treat count, timers, score |
| `body-lg` | 30 / 42, 700 | Dialogue and tutorial hints |
| `body` | 26 / 36, 600 | Menus and settings rows |
| `label` | 22 / 28, 700, +3% tracking, uppercase | Tags and meter labels |
| `caption` | 20 / 26, 700 | Tooltips and prompts. The minimum size. |

- Never set text below `caption` (20px at 1080p). Players sit far from TVs.
- Never set body copy in DynaPuff, and never set a title in Quicksand.
- Use tabular figures for counters so numbers stop jumping as they tick.

Other faces worth a test if Quicksand ever feels too light in motion: **Fredoka** (heavier, very round), **Nunito** (rounded, with more weights) or **Baloo 2** (bouncy, with strong numerals). Each is OFL and pairs well with DynaPuff.

### Sticker UI ("cozy skeuomorphism")

The UI should feel like a sheet of shiny, puffy die-cut stickers on a scrapbook page: round, glossy and full of small crafty details.

**Outlines.** Every interactive element gets a `cinnamon` outline: `stroke-md` (3px) on buttons, cards, meters and toggles; `stroke-lg` (4px) on large panels, posters and the dialogue box; `stroke-sm` (2px) on tags, tooltips and toggle knobs.

**Sticker rim and shadow.** Outside the outline sits a white `frosting` rim, then a soft, warm shadow. Each shadow token carries both:

- `shadow-sticker-sm`: 3px rim, 4px drop with 8px blur. Tags, tooltips, small icons.
- `shadow-sticker`: 5px rim, 8px drop with 16px blur. Buttons, cards, meters.
- `shadow-sticker-lg`: 6px rim, 12px drop with 24px blur. Panels, posters, end cards.
- `shadow-lift`: the rim with a deeper, softer drop for hover and selection.
- `shadow-pressed`: the rim with almost no drop, for a sticker pressed flat.

**Gloss (the jelly look).** Every button, icon button, counter, tag and checkbox face is shiny:

- A top-to-bottom sheen: white at 50% fading to clear by the middle, so the top half looks lit like a candy.
- A bright inner top edge (white, 3px) and a soft inner bottom shade (mocha at 14%, 5px), so the face looks rounded.
- A white highlight dash and dot in the top-left corner, tilted a little, like light on a jelly bean.
- Button labels carry a faint white emboss under the letters.
- Meter fills have no gloss: the stamina fill uses moving candy stripes instead, and cake layers carry rainbow sprinkles.

**Texture.** Flat color only appears inside small stickers. Everything larger gets a craft detail:

- Paper grain (a fine warm noise at 9%) on the screen ground, panels, dialogue boxes, cards and posters.
- A dashed stitch line 12px inside every panel and dialogue box, like a sewn patch.
- Tiny light polka dots on every meter track.
- Gingham under menus, washi tape on pinned papers, confetti on reward screens.

**Corner radii (the squish factor).** Bigger and rounder than a typical UI.

- `radius-sm` 12px: tags, tooltips, checkboxes.
- `radius-md` 24px: settings rows, small dialogs, photo frames.
- `radius-lg` 40px: main menus, level end cards, wanted posters, dialogue boxes.
- `radius-pill` 9999px: every button, meter, toggle and counter.

**Spacing.** An 8px grid with a 4px half step: `space-1` 4, `space-2` 8, `space-3` 12, `space-4` 16, `space-6` 24, `space-8` 32, `space-12` 48, `space-16` 64. Leave at least `space-6` between stickers so their white rims never touch. Keep HUD elements `space-12` from the screen edge so they survive TV overscan.

### States and motion

All UI motion uses springs. The default spring is **stiffness 300, damping 15, mass 1** (a damping ratio of about 0.43, so it overshoots once or twice and settles in roughly 0.4 seconds). Where a spring is not available, use the overshoot curve `cubic-bezier(0.34, 1.56, 0.64, 1)` (`ease-out-back` in Unity USS).

| State | Scale | Shadow | Other |
| --- | --- | --- | --- |
| Rest | 1 | `shadow-sticker` | |
| Hover or gamepad highlight | `scale-hover` 1.05 | `shadow-lift` | Lifts 2px. Paw cursor |
| Pressed | `scale-press` 0.95 | `shadow-pressed` | Sinks 2px and lies flat on the paper. Pressed paw cursor. |
| Selected (gamepad, keyboard) | 1.05 | `shadow-lift` | `ring-width` 4px `ring` (berry) outline, `ring-offset` 9px outside the outline, clear of the white rim |
| Disabled | 1 | rim only | `cream` fill, dashed `cocoa` outline, `ink-muted` label |

- The press snaps in fast (about 80 ms) and springs back out on release.
- The paw cursor lives in `assets/Cursors`. Its hotspot is the tip of the top-left toe, at pixel (15, 16).
- The selection ring sits on the screen ground, `ring-offset` outside the outline. Berry reads at 3.5:1 or better on the light grounds. On `tropical-rain` the ring is `pure-sun` (5.0:1).

**Status effects.**

- **Flea infestation:** anything tied to the dog (stamina meter, portrait) does a quick scratch jitter: 0.35 seconds of ±3px, ±1.5° shaking roughly every three seconds. Add a `monet-ponds` ITCHY tag with the flea icon to the meter label.
- **Wanted level:** when the player is one strike from the pound, the pound meter pulses between `frosting` and `peony-bundle` and breathes to 1.04 scale on a 1.4 second loop, and the note changes to "Catcher nearby!"
- **Cake wobble:** at one layer left, the cake icon rocks ±4° from its base on a 0.6 second loop.
- **Reward pop:** on every pickup the treat counter pops to `scale-pop` 1.15 and springs back. Big rewards (a star, a new rank) also flash a `pure-sun` sparkle.

**Calm UI.** Offer a "Calm UI" setting, on by default when the platform reports reduced motion. It stops jitter, pulse, wobble and pop. Every state must still read from its icon and its words alone.

### Motifs, patterns and textures

Use prints, grain and craft details to break up flat color on large areas. Keep prints low-contrast behind text, and never put a print behind body text smaller than `body-lg`.

- **Picnic gingham** (`assets/Motifs/gingham-tile.svg`): `pure-sun` bands at 40% over `cream`, a 48px tile, with paper grain on top. The main menu and pause screen ground.
- **Paw, sparkle and heart scatter** (`paw-scatter-tile.svg`): asymmetric paws, four-point sparkles and tiny hearts in very pale pink, yellow and blue on `cream`. Empty states, loading screens and behind dialogue.
- **Dog treats:** the currency icon and the loading spinner. The treat turns in springy quarter steps.
- **Torn paper edges** (`torn-edge.svg`): the top and bottom of wanted posters and notes, as if ripped from a telephone pole.
- **Washi tape:** translucent striped tape (pink and white, or blue and white) holds up posters, recipe cards and photos.
- **Candy stripes and sprinkles:** diagonal white stripes slide along the stamina fill, and each cake layer carries rainbow sprinkles.
- **Confetti and sprinkles:** a dense band of outlined rectangles, ribbons, dots, sprinkles, tiny stars and triangles in palette colors hugs the border of reward cards and drifts gently.

### Iconography

Icons are original kawaii stickers drawn on a 64px grid: a bright fill, a soft `cinnamon` outline, a white die-cut rim, a glossy white highlight and a soft warm shadow. Food and water icons have little faces (dot eyes, a tiny smile and pink blush). They live in `assets/Icons` as SVG.

| Icon | Meaning | Fill |
| --- | --- | --- |
| `paw` | The dog, the cursor, "continue" | Bubble Gum pink |
| `sparkle` | Rewards, new items, decoration | Pure Sun yellow |
| `treat` | Currency, loading. Has a face. | Peachy jam |
| `cake` | Cake integrity. Has a face. | Sponge yellow, peony frosting, jam cherry |
| `wagon` | The wagon, physics hints | Classic red steel wagon (unbranded): cherry body, white pinstripe, black tires with white hubs, a long T-handle |
| `flea` | Infestation status | Soft brown with blush |
| `droplet` | Sprinklers, hydrants, water. Has a face. | Airplane View blue |
| `strike` | A pound strike | Peony pink |
| `check` | Delivered, confirm | Limeade green |
| `pause` | Pause | Airplane View blue |

- Icon art uses bright, fixed colors so small icons pop at any size.
- Every icon also has an **ink version** (`*-ink.svg`): a solid `mocha` silhouette with `cream` details and no rim. Inside a colored button, icon button or tag, always use the ink version, so the icon never shares the color of its fill. Mocha icons read at 4.7:1 or better on every fill, well above the 3:1 that icons need. Use the full-color stickers on cream, frosting and parchment, and in the HUD.
- Show icons at 38, 56 or 76px. The white rim takes up the outer edge, so icons need a little more room than flat ones.
- Always pair a status icon with a word.
- Draw new icons with the same recipe: one bright fill, a 2.5px cinnamon outline, a 4px white rim, one glossy highlight and the soft shadow. Faces go only on friendly objects, never on warnings.

### Bark effect

Every time the dog barks, a comic bark burst spawns at its mouth. The eight files in `assets/Bark` cover the eight facing directions; pick the one closest to where the dog faces on screen, place its center on the mouth, then pop it in and fade it out (see `assets/Bark/README.md`). The burst is provided art with its own yellow and black colors, so use it as it is.

### Logo

`assets/Logos/cakewalk-wordmark.svg` is the word "Cakewalk" set in DynaPuff Bold, converted to outlines. Each letter is tilted a few degrees for bounce. It is filled pink with a `cinnamon` outline, a thick white sticker rim and a soft warm shadow.

- Place it on `cream`, `pure-sun` or gingham.
- Give it clear space equal to the height of its "C" on all sides.
- Do not recolor, re-tilt or add effects. Use the SVG as provided.

### Accessibility

- Text pairs meet WCAG AAA: 7:1 for normal text and 4.5:1 for large text (24px and up, or 19px bold).
- Rings, meter fills and icons that carry meaning meet 3:1 against what is next to them.
- Saturated fills only ever carry large text; small text stays on the light papers listed under Color.
- Status never depends on color alone: every state has an icon and a word.
- Calm UI removes jitter and pulse. Nothing important flashes more than three times per second.
- All controls are reachable by gamepad, with the `ring` selection outline always visible on the selected item.

---

## 4. Design tokens (every value)

These are the exact values in `tokens.json`. Aliases point at another token by name.

### Colors (theme: Daylight)

| Token | Value | Usage |
| --- | --- | --- |
| `mocha` | `#4A3028` | Brand ink for all text. Small text sits on cream (11.4:1), frosting (12.0:1), parchment (10.8:1), pure-sun (8.7:1) or limeade (7.9:1). On the other saturated fills, text is large (24px, or 19px bold) and passes AAA large: autumn-lavender 6.5:1, peony-bundle 6.0:1, bubble-gum 5.7:1, monet-ponds 5.8:1, airplane-view 5.5:1, tomato-jam 4.7:1. |
| `cinnamon` | `#7A5446` | Soft brown outline on every sticker, and the hue of every soft shadow. 6.6:1 against the white sticker rim. |
| `cocoa` | `#634539` | Secondary text on cream (8.2:1), frosting (8.6:1) and parchment (7.8:1). |
| `cream` | `#FFF8F1` | Main paper and screen ground, with a light paper grain on top. |
| `frosting` | `#FFFFFF` | The white die-cut rim around every sticker, glossy highlights and raised paper. |
| `parchment` | `#FFF1D6` | Old paper: wanted posters, recipe cards, notes pinned around town. |
| `latte` | `#F3E3D7` | Toggle tracks when off and quiet recessed wells. |
| `chocolate` | `#5C3B2E` | Meter tracks, with tiny lighter polka dots. Limeade fill on it 6.5:1, peony-bundle 4.9:1. |
| `pure-sun` | `#FFD84A` | Cards, settings rows, secondary buttons, the gingham and reward gold. Mocha text 8.7:1. |
| `peony-bundle` | `#FF9AAA` | Primary buttons and danger: cake damage, pound strikes, warnings. Mocha large text 6.0:1. |
| `airplane-view` | `#7FB2F0` | Tactical UI and water: sprinklers, hydrants, map, pause. Mocha large text 5.5:1. |
| `limeade` | `#C9DB5A` | Success and stamina: the candy-striped stamina fill, delivered stamps, confirm, toggles when on. Mocha text 7.9:1. |
| `tomato-jam` | `#F0845C` | Active and selected fills: the Play pill, the current tab, treats. Mocha large text 4.7:1. |
| `cherry` | `#E8473F` | The wagon's red paint and other small accents. No text on it. |
| `brick` | `#B8322B` | Headline red for wanted posters and warnings on parchment (5.3:1), always 24px or larger. |
| `berry` | `#CF4F86` | Gamepad and keyboard selection ring: 3.9:1 on cream, 4.1:1 on frosting. On tropical-rain the ring is pure-sun instead (3.3:1). |
| `bubble-gum` | `#FF8EC4` | The player's dog: the paw, collar, map marker, player name tag and the cosmetics shop. Mocha large text 5.7:1. |
| `autumn-lavender` | `#C3B6F2` | Rare and secret things: hidden shortcuts, collectible recipe cards, nap and dream moments. Mocha large text 6.5:1. |
| `monet-ponds` | `#B5BA62` | Flea infestation: the ITCHY tag, flea timers and scratch prompts. Mocha large text 5.8:1. |
| `tropical-rain` | `#008471` | The dark ground: the pound screen and night levels. White text 4.6:1, large text only. Smaller text goes on a frosting card. |
| `ink` | alias of `mocha` | Semantic alias. All text. |
| `ink-muted` | alias of `cocoa` | Semantic alias. Hints, captions and disabled labels on cream, frosting or parchment. |
| `surface` | alias of `cream` | Semantic alias. The page or screen ground. |
| `surface-raised` | alias of `frosting` | Semantic alias. Paper that sits on top of the surface. |
| `surface-card` | alias of `pure-sun` | Semantic alias. Cards and rows. |
| `surface-well` | alias of `latte` | Semantic alias. Toggle tracks and recessed areas. |
| `meter-track` | alias of `chocolate` | Semantic alias. The empty part of every meter. |
| `line` | alias of `cinnamon` | Semantic alias. Every sticker outline. |
| `rim` | alias of `frosting` | Semantic alias. The white die-cut rim around stickers. |
| `danger` | alias of `peony-bundle` | Semantic alias. Damage, strikes and warnings. |
| `success` | alias of `limeade` | Semantic alias. Stamina and completed deliveries. |
| `tactical` | alias of `airplane-view` | Semantic alias. Water, map and pause. |
| `active` | alias of `tomato-jam` | Semantic alias. Selected and in-progress state. |
| `ring` | alias of `berry` | Semantic alias. Focus and gamepad selection ring on light grounds. On tropical-rain, use pure-sun. |
| `reward` | alias of `pure-sun` | Semantic alias. Stars, ranks and celebration, always with the sparkle icon. |
| `itchy` | alias of `monet-ponds` | Semantic alias. Flea infestation status. |
| `player` | alias of `bubble-gum` | Semantic alias. Anything that marks the player's own dog. |
| `rare` | alias of `autumn-lavender` | Semantic alias. Secrets and collectibles. |
| `surface-deep` | alias of `tropical-rain` | Semantic alias. The dark ground. Large text on it in ink-on-deep. |
| `ink-on-deep` | alias of `frosting` | Semantic alias. Large text and icons on tropical-rain (4.6:1). |
| `scrim` | `#4A302873` | Mocha at 45%. Dims the game behind a pause menu or modal. |

### Typography

**Font files** (static TTFs in `fonts/`, SIL Open Font License, licenses in `licenses/`):

- DynaPuff weight 600: `fonts/DynaPuff-SemiBold.ttf`
- DynaPuff weight 700: `fonts/DynaPuff-Bold.ttf`
- Quicksand weight 500: `fonts/Quicksand-Medium.ttf`
- Quicksand weight 600: `fonts/Quicksand-SemiBold.ttf`
- Quicksand weight 700: `fonts/Quicksand-Bold.ttf`

**Family stacks:**

- `display`: "DynaPuff", "Fredoka", system-ui, sans-serif
- `body`: "Quicksand", "Nunito", system-ui, sans-serif

**Display** (family `display`). DynaPuff, always 600 or 700, tracked tight. Sizes are at the 1920 x 1080 reference resolution.

| Style | Size | Line height | Weight | Letter spacing | Sample | Usage |
| --- | --- | --- | --- | --- | --- | --- |
| `display-xl` | 120px | 108px | 700 | -0.02em | Delivered! | Level clear, title screen and the single biggest moment on screen. |
| `display-lg` | 72px | 72px | 700 | -0.015em | Wanted | Screen titles and the wanted poster header. |
| `display-md` | 48px | 52px | 700 | -0.01em | Maple Street | Panel and dialog headings. |
| `display-sm` | 32px | 36px | 600 | -0.005em | Start delivery | Button labels and card titles. |
| `hud-number` | 44px | 44px | 700 | 0 | 1,280 | Treat count, timers and score on the HUD. |

**Body** (family `body`). Quicksand at 600 or 700 only, so the thin strokes hold up on Lemon Cream. Nothing smaller than caption.

| Style | Size | Line height | Weight | Letter spacing | Sample | Usage |
| --- | --- | --- | --- | --- | --- | --- |
| `body-lg` | 30px | 42px | 700 | 0 | Careful, the cake is wobbling! | Dialogue boxes and tutorial hints. |
| `body` | 26px | 36px | 600 | 0 | Camera shake | Menus, settings rows and lists. |
| `label` | 22px | 28px | 700 | 0.03em | STAMINA | Meter labels, tags and small headings. Uppercase. |
| `caption` | 20px | 26px | 700 | 0 | Hold to scratch | Tooltips and button prompts. The minimum text size. |

### Spacing

An 8px grid with a 4px half step, at the 1920 x 1080 reference.

| Token | Value | Usage |
| --- | --- | --- |
| `space-1` | `4px` | Icon to label inside a tag. |
| `space-2` | `8px` | Between meter segments and inside tags. |
| `space-3` | `12px` | Icon to label inside buttons. |
| `space-4` | `16px` | Between related controls. |
| `space-6` | `24px` | Button side padding and card padding. |
| `space-8` | `32px` | Panel padding and space between HUD clusters. |
| `space-12` | `48px` | Screen-edge safe margin for the HUD. |
| `space-16` | `64px` | Between major menu sections. |

### Corner radius

The squish factor. Big, soft corners and lots of pills.

| Token | Value | Usage |
| --- | --- | --- |
| `radius-sm` | `12px` | Tags, tooltips, checkboxes. |
| `radius-md` | `24px` | Small dialogs, rows and photo frames. |
| `radius-lg` | `40px` | Main menus, level end cards, wanted posters, dialogue boxes. |
| `radius-pill` | `9999px` | Buttons, meters, toggles and counters. |

### Shadows

Die-cut sticker: a white rim hugging the outline, then a soft, warm drop shadow. Sticker faces add their own gloss on top (see the brand book).

| Token | Value | Usage |
| --- | --- | --- |
| `shadow-sticker-sm` | `0 0 0 3px #ffffff, 0 4px 8px #7a54462e` | Tags, tooltips and icons under 48px. |
| `shadow-sticker` | `0 0 0 5px #ffffff, 0 8px 16px #7a544638` | Buttons, cards and meters at rest. |
| `shadow-sticker-lg` | `0 0 0 6px #ffffff, 0 12px 24px #7a544633` | Large panels, posters and level end cards. |
| `shadow-lift` | `0 0 0 5px #ffffff, 0 12px 22px #7a544640` | Hover or gamepad highlight: the sticker lifts a little off the paper. |
| `shadow-pressed` | `0 0 0 5px #ffffff, 0 2px 4px #7a544633` | Pressed state: the sticker lies flat on the paper. |

### Strokes (outline widths and ring)

Soft cinnamon outlines. Thin enough to feel drawn, thick enough to read at TV distance.

| Token | Value | Usage |
| --- | --- | --- |
| `stroke-sm` | `2px` | Tags, tooltips, toggle knobs and anything under 48px tall. |
| `stroke-md` | `3px` | Buttons, cards, meters and toggles. |
| `stroke-lg` | `4px` | Large panels, posters and the dialogue box. |
| `ring-width` | `4px` | Width of the berry selection ring. |
| `ring-offset` | `9px` | Space between a sticker's outline and its selection ring, so the ring clears the white rim. |

### Interaction scales

Transform scales for interaction states.

| Token | Value | Usage |
| --- | --- | --- |
| `scale-hover` | `1.05` | Hover or gamepad highlight, with the sticker lifting 2px. |
| `scale-press` | `0.95` | Pressed into the paper. |
| `scale-pop` | `1.15` | Peak of a reward pop, such as a treat being collected. |

### Motion values (used everywhere)

| Name | Value |
| --- | --- |
| Default spring | stiffness 300, damping 15, mass 1 (damping ratio about 0.43; overshoots once or twice, settles in about 0.4 s) |
| Fallback curve | `cubic-bezier(0.34, 1.56, 0.64, 1)` (USS `ease-out-back`) |
| Sticker transition | 0.32 s on scale, translate and shadow |
| Press snap | about 0.08 s in, springs back on release |
| Hover / selected | lift 2px up, scale 1.05, `shadow-lift` |
| Pressed | sink 2px down, scale 0.95, `shadow-pressed` |
| Flea scratch jitter | 0.35 s of ±3px and ±1.5° shaking, roughly every 3 s (3.2 s loop in the reference CSS) |
| Pound pulse | `frosting` to `peony-bundle` and scale 1.04, 1.4 s loop |
| Cake wobble | ±4° from the base, 0.6 s loop |
| Reward pop | scale to 1.15 and spring back, 0.45 s |
| Candy stripes (stamina fill) | 135° white stripes, 9px on and 9px off, scrolling one period (25.46px) every 1.6 s |
| Confetti drift | float up 8px and rotate 12° and back, 2.0 to 3.2 s per piece, random delays |
| Treat loader | springy quarter turns, 2 s per full turn |
| Loader dots | hop in sequence, 0.9 s, 0.15 s apart |
| Dialogue continue paw | hops 10px, 1 s loop |
| Dialogue type-on | about 40 characters per second |
| Toggle knob | slides with the overshoot curve over 0.38 s |
| Checkbox check | springs from 0.4 to 1 scale over 0.38 s |
| Meter fill change | springs to the new width over 0.5 s |
| Bark burst | scale 0.6 to 1.15 and back to 1 in about 0.25 s, fade out by 0.45 s |
| Panel open and close | open with a spring from 0.9 scale; close by shrinking to 0.95 and fading out over 0.15 s |
| Wanted poster entry | slap on with a spring from 1.3 scale and 6° rotation |

### Contrast reference

| Pair | Ratio |
| --- | --- |
| mocha on cream | 11.4:1 |
| mocha on frosting (white) | 12.0:1 |
| mocha on parchment | 10.8:1 |
| mocha on latte | 9.6:1 |
| mocha on pure-sun | 8.7:1 |
| mocha on limeade | 7.9:1 |
| mocha on autumn-lavender | 6.5:1 (large text) |
| mocha on peony-bundle | 6.0:1 (large text) |
| mocha on monet-ponds | 5.8:1 (large text) |
| mocha on bubble-gum | 5.7:1 (large text) |
| mocha on airplane-view | 5.5:1 (large text) |
| mocha on tomato-jam | 4.7:1 (large text) |
| cocoa on cream, frosting, parchment | 8.2:1, 8.6:1, 7.8:1 |
| brick on parchment | 5.3:1 (24px and up) |
| white on tropical-rain | 4.6:1 (large text) |
| cream on mocha (input key caps) | 11.4:1 |
| limeade fill on chocolate track | 6.5:1 |
| peony-bundle layers on chocolate track | 4.9:1 |
| cinnamon outline against the white rim | 6.6:1 |
| berry ring on cream, frosting | 3.9:1, 4.1:1 |
| pure-sun ring on tropical-rain | 3.3:1 |
| mocha ink icons on any fill | 4.7:1 or better |

---

## 5. Components (every component)

Each component lists its guidelines, then the reference markup from its preview. Class names are from the reference stylesheet in section 7. Groups: Actions, Controls, HUD, Containers, Feedback.

### Actions

#### Button

The main sticker action: a pill with a 3px cinnamon outline, a white die-cut rim, a soft warm shadow and a DynaPuff label that springs on hover and presses flat into the paper.

**Provide:** a verb label of one to three words, an optional 40px sticker icon before it, a variant and an action.

**Variants**

- Primary (`peony-bundle`): one per screen. "Start delivery", "Retry".
- Tactical (`airplane-view`): planning and water. "Sprinkler map".
- Secondary (`pure-sun`): everything else. "Settings", "Back".
- Go (`tomato-jam`, pill, 40px label): the single Play or Continue on the title and level-select screens.

**States:** rest, hover (1.05), pressed (0.95, sinks 2px, shadow almost gone), selected (berry ring 9px outside the outline, clear of the rim), disabled (`cream`, dashed `cocoa` outline, `ink-muted` label, rim with no shadow).

**Do**

- Keep labels at `display-sm` (32px) or larger. On `tomato-jam` that is required for contrast.
- Stack menu buttons at full width with `space-6` between them.

**Don't**

- Put two primary buttons side by side.
- Use a button for navigation inside a list of settings. Use a row with a toggle.

Unity: build it as a sticker container with the `StickerManipulator` (see Unity implementation).
- Icons inside buttons use the mocha ink version (`*-ink.svg`), so the icon never matches the button color.

Reference markup (`components/Button/preview.html`):

```html
<div class="ck-stage">
<div class="cell"><button class="ck-btn ck-sticker ck-press">Start delivery</button><div class="cap">Primary · rest</div></div>
<div class="cell"><button class="ck-btn ck-btn--tactical ck-sticker ck-press"><span class="ck-icon ck-icon--droplet"></span>Sprinkler map</button><div class="cap">Tactical</div></div>
<div class="cell"><button class="ck-btn ck-btn--secondary ck-sticker ck-press">Settings</button><div class="cap">Secondary</div></div>
<div class="cell"><button class="ck-btn ck-btn--go ck-sticker ck-press">Play</button><div class="cap">Go pill</div></div>
</div>
<div class="ck-stage" style="padding-top:0">
<div class="cell"><button class="ck-btn ck-sticker ck-press is-hover">Retry</button><div class="cap">Hover · 1.05</div></div>
<div class="cell"><button class="ck-btn ck-sticker ck-press is-pressed">Retry</button><div class="cap">Pressed · 0.95, flush</div></div>
<div class="cell"><button class="ck-btn ck-sticker ck-press is-selected">Retry</button><div class="cap">Gamepad selected</div></div>
<div class="cell"><button class="ck-btn ck-sticker ck-press is-disabled" disabled>Locked</button><div class="cap">Disabled</div></div>
</div>
```

#### IconButton

A round 80px sticker holding one 48px icon, for pause, the map and quick actions on the HUD.

**Provide:** one icon from `assets/Icons`, an accessible name ("Pause") and an action.

- `frosting` by default, `airplane-view` for tactical actions, `pure-sun` for secondary ones.
- Same hover, press and selected behavior as Button.
- Show a HintBubble with the input prompt the first time the player sees it.
- Do not put text inside. If the action needs words, use a Button.
- The icon is always the mocha ink version (`*-ink.svg`), so it contrasts with every button fill (4.7:1 or better).

Reference markup (`components/IconButton/preview.html`):

```html
<div class="ck-stage">
<div class="cell"><button class="ck-iconbtn ck-sticker ck-press" aria-label="Pause"><span class="ck-icon ck-icon--pause"></span></button><div class="cap">Pause</div></div>
<div class="cell"><button class="ck-iconbtn ck-iconbtn--tactical ck-sticker ck-press" aria-label="Water map"><span class="ck-icon ck-icon--droplet"></span></button><div class="cap">Tactical</div></div>
<div class="cell"><button class="ck-iconbtn ck-iconbtn--secondary ck-sticker ck-press" aria-label="Wagon"><span class="ck-icon ck-icon--wagon"></span></button><div class="cap">Secondary</div></div>
<div class="cell"><button class="ck-iconbtn ck-sticker ck-press is-selected" aria-label="Pause"><span class="ck-icon ck-icon--pause"></span></button><div class="cap">Selected</div></div>
</div>
```

### Controls

#### Tag

A small sticker label for status, objectives and speaker names.

**Provide:** one or two words (set in uppercase `label`), an optional 28px icon and a tone.

- Core tones: `pure-sun` (neutral and rewards, with the sparkle icon for rewards), `peony-bundle` (danger, strikes), `airplane-view` (tactical), `limeade` (success), `frosting` (speaker names, pinned notes).
- Accent tones: `monet-ponds` (itchy), `bubble-gum` (the player's dog), `autumn-lavender` (rare and secret).
- On a `tropical-rain` ground, tags keep their own fills and Mocha text. Loose text beside them is large text in `ink-on-deep`.
- Uses `stroke-sm`, `radius-sm` and `shadow-sticker-sm`.
- Tags always sit straight, including speaker names on dialogue boxes and ribbons on panels. Never rotate a tag.
- Status tags always pair the color with a word and, where possible, an icon.
- Tags are labels. They do not respond to hover or press.
- Icons inside tags use the mocha ink version (`*-ink.svg`), so the icon never matches the tag color.

Reference markup (`components/Tag/preview.html`):

```html
<div class="ck-stage">
<span class="ck-tag">Fragile</span>
<span class="ck-tag ck-tag--danger"><span class="ck-icon ck-icon--strike"></span>Strike 2</span>
<span class="ck-tag ck-tag--tactical"><span class="ck-icon ck-icon--droplet"></span>Sprinkler</span>
<span class="ck-tag ck-tag--success"><span class="ck-icon ck-icon--check"></span>Delivered</span>
<span class="ck-tag ck-tag--paper">Biscuit</span>
</div>
<div class="ck-stage" style="padding-top:0">
<span class="ck-tag ck-tag--reward"><span class="ck-icon ck-icon--sparkle"></span>3 stars</span>
<span class="ck-tag ck-tag--itchy"><span class="ck-icon ck-icon--flea"></span>Itchy</span>
<span class="ck-tag ck-tag--player"><span class="ck-icon ck-icon--paw"></span>You</span>
<span class="ck-tag ck-tag--rare">Secret recipe</span>
</div>
<div class="ck-stage ck-deep">
<span class="ck-tag ck-tag--paper">Night walk</span>
<span class="ck-tag ck-tag--reward"><span class="ck-icon ck-icon--sparkle"></span>New rank</span>
<span class="ck-tag ck-tag--danger"><span class="ck-icon ck-icon--strike"></span>Pound</span>
<span style="font-family:var(--font-display, 'DynaPuff', system-ui, sans-serif);font-size:28px;line-height:32px;font-weight:700">Large text in white</span>
</div>
```

#### Toggle

A pill switch inside a `pure-sun` settings row. The `frosting` knob springs across with a small overshoot.

**Provide:** the row label in `body`, the current state and a change handler.

- Off: `latte` track. On: `limeade` track. The white knob has a cinnamon outline so it reads on both.
- Always print the state as a word ("ON" or "OFF") in `label` style beside the switch, so it never depends on color.
- The whole row is the hit area and takes the selection ring for gamepad navigation.
- Settings apply at once. No Save button.

Reference markup (`components/Toggle/preview.html`):

```html
<div class="ck-stage"><div class="ck-stack" style="row-gap:var(--space-6)">
<div class="ck-row"><span>Camera shake</span><span class="ck-row__end"><span class="ck-row__state">On</span><button class="ck-toggle ck-sticker ck-press" role="switch" aria-checked="true" aria-label="Camera shake"><span class="ck-toggle__knob"></span></button></span></div>
<div class="ck-row"><span>Calm UI</span><span class="ck-row__end"><span class="ck-row__state">Off</span><button class="ck-toggle ck-sticker ck-press" role="switch" aria-checked="false" aria-label="Calm UI"><span class="ck-toggle__knob"></span></button></span></div>
</div></div>
<script>document.querySelectorAll('.ck-toggle').forEach(function(t){t.addEventListener('click',function(){var on=t.getAttribute('aria-checked')!=='true';t.setAttribute('aria-checked',on);t.parentNode.querySelector('.ck-row__state').textContent=on?'On':'Off';});});</script>
```

#### Checkbox

A square sticker for on/off options inside lists, such as accessibility and subtitle settings. The check springs in with a small overshoot.

**Provide:** the row label in `body`, the checked state and a change handler.

- 48px square, `radius-sm` corners, `stroke-md` cinnamon outline, white rim and gloss.
- Unchecked: `frosting`. Checked: `limeade` with a `mocha` check mark (7.9:1).
- Use a Checkbox for several independent options in a list. Use a Toggle for a single setting that applies at once.
- The whole row is the hit area and takes the selection ring for gamepad navigation.

Reference markup (`components/Checkbox/preview.html`):

```html
<div class="ck-stage"><div class="ck-stack" style="row-gap:var(--space-6)"><div class="ck-row"><span>Subtitles</span><button class="ck-check ck-sticker ck-press" role="checkbox" aria-checked="true" aria-label="Subtitles"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5l4.5 4.5L19 7.5" fill="none" stroke="#4a3028" stroke-width="3.6" stroke-linecap="round" stroke-linejoin="round"/></svg></button></div><div class="ck-row"><span>Pattern fills on meters</span><button class="ck-check ck-sticker ck-press" role="checkbox" aria-checked="false" aria-label="Pattern fills on meters"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5l4.5 4.5L19 7.5" fill="none" stroke="#4a3028" stroke-width="3.6" stroke-linecap="round" stroke-linejoin="round"/></svg></button></div><div class="ck-row"><span>Flea jitter</span><button class="ck-check ck-sticker ck-press" role="checkbox" aria-checked="true" aria-label="Flea jitter"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5l4.5 4.5L19 7.5" fill="none" stroke="#4a3028" stroke-width="3.6" stroke-linecap="round" stroke-linejoin="round"/></svg></button></div></div></div>
<script>document.querySelectorAll('.ck-check').forEach(function(c){c.addEventListener('click',function(){c.setAttribute('aria-checked',c.getAttribute('aria-checked')!=='true');});});</script>
```

### HUD

#### StaminaMeter

The dog's stamina as a `limeade` pill fill on a polka-dot `chocolate` track (6.5:1), with a paw icon and the value in DynaPuff. The fill has no gloss highlight; white candy stripes slide slowly along it instead, and stop in Calm UI.

**Provide:** a value from 0 to 100 and whether the dog has fleas.

- The fill springs to new values over about half a second.
- While the dog has fleas, add a `monet-ponds` ITCHY tag with the flea icon beside the label and run the scratch jitter on the whole meter.
- Below 20, switch the fill to `peony-bundle` (`ck-meter--danger`) and keep the number visible.
- Place it top left, `space-12` from the screen edges, above the CakeMeter.

Reference markup (`components/StaminaMeter/preview.html`):

```html
<div class="ck-stage">
<div class="cell"><div class="ck-meter" role="meter" aria-label="Stamina" aria-valuenow="72" aria-valuemin="0" aria-valuemax="100">
<div class="ck-meter__head"><span class="ck-icon ck-icon--paw"></span>Stamina<span class="ck-meter__value">72</span></div>
<div class="ck-meter__track"><div class="ck-meter__fill" style="width:72%"></div></div></div><div class="cap">Rest</div></div>
<div class="cell"><div class="ck-meter is-itchy" role="meter" aria-label="Stamina, fleas" aria-valuenow="38" aria-valuemin="0" aria-valuemax="100">
<div class="ck-meter__head"><span class="ck-icon ck-icon--paw"></span>Stamina<span class="ck-tag ck-tag--itchy"><span class="ck-icon ck-icon--flea"></span>Itchy</span><span class="ck-meter__value">38</span></div>
<div class="ck-meter__track"><div class="ck-meter__fill" style="width:38%"></div></div></div><div class="cap">Flea infestation</div></div>
</div>
```

#### CakeMeter

Cake integrity in five frosted layers. The core tension of the game, so it sits closest to the center of the HUD.

**Provide:** the number of layers left (0 to 5).

- Full layers are `peony-bundle` pills with rainbow sprinkles (4.9:1 on the `chocolate` track). Lost layers become dashed light outlines.
- Print the count ("4/5") beside the label.
- At one layer left, add "WOBBLY" to the label and rock the cake icon (`is-wobbly`).
- When a layer is lost, flash the meter once with the reward pop at 1.15, then settle. Never shake the meter itself, since shaking belongs to fleas.

Reference markup (`components/CakeMeter/preview.html`):

```html
<div class="ck-stage">
<div class="cell"><div class="ck-meter" role="meter" aria-label="Cake" aria-valuenow="4" aria-valuemin="0" aria-valuemax="5">
<div class="ck-meter__head"><span class="ck-icon ck-icon--cake"></span>Cake<span class="ck-meter__value">4/5</span></div>
<div class="ck-meter__track"><div class="ck-segments" style="width:100%"><span class="ck-segment"></span><span class="ck-segment"></span><span class="ck-segment"></span><span class="ck-segment"></span><span class="ck-segment is-empty"></span></div></div></div><div class="cap">Steady</div></div>
<div class="cell"><div class="ck-meter" role="meter" aria-label="Cake, about to fall" aria-valuenow="1" aria-valuemin="0" aria-valuemax="5">
<div class="ck-meter__head"><span class="ck-icon ck-icon--cake is-wobbly"></span>Cake · Wobbly<span class="ck-meter__value">1/5</span></div>
<div class="ck-meter__track"><div class="ck-segments" style="width:100%"><span class="ck-segment"></span><span class="ck-segment is-empty"></span><span class="ck-segment is-empty"></span><span class="ck-segment is-empty"></span><span class="ck-segment is-empty"></span></div></div></div><div class="cap">One layer left</div></div>
</div>
```

#### PoundMeter

The wanted level: three strike badges on a `frosting` card. Three strikes sends the dog to the pound.

**Provide:** the number of strikes (0 to 3) and whether a dog catcher is close.

- Earned strikes use the `strike` icon. Open strikes are dashed `cocoa` circles.
- Always print "Strike N of 3" under the badges.
- When a catcher is close and one more strike would end the run, add `is-close`: the card pulses between `frosting` and `peony-bundle` and the note reads "Catcher nearby!"
- In Calm UI the pulse stops and the card stays `peony-bundle`.

Reference markup (`components/PoundMeter/preview.html`):

```html
<div class="ck-stage">
<div class="cell"><div class="ck-pound" role="status" aria-label="Dog pound: 1 of 3 strikes">
<div class="ck-meter__head" style="margin:0">Dog pound</div>
<div class="ck-pound__strikes"><span class="ck-strike is-on"></span><span class="ck-strike"></span><span class="ck-strike"></span></div>
<div class="ck-pound__note">Strike 1 of 3</div></div><div class="cap">Calm</div></div>
<div class="cell"><div class="ck-pound is-close" role="status" aria-label="Dog pound: 2 of 3 strikes, catcher nearby">
<div class="ck-meter__head" style="margin:0">Dog pound</div>
<div class="ck-pound__strikes"><span class="ck-strike is-on"></span><span class="ck-strike is-on"></span><span class="ck-strike"></span></div>
<div class="ck-pound__note">Catcher nearby!</div></div><div class="cap">Close to a strike</div></div>
</div>
```

#### TreatCounter

The currency pill: a treat icon and the total in `hud-number`, on `pure-sun`.

**Provide:** the current treat total.

- Format with thousands separators and tabular figures so the width stays steady.
- Pop to 1.15 and spring back on every pickup. When many treats arrive at once, count up over 0.4 seconds and pop once at the end.
- Place it top right, `space-12` from the screen edges.

Reference markup (`components/TreatCounter/preview.html`):

```html
<div class="ck-stage">
<div class="cell"><div class="ck-counter" role="status" aria-label="Treats"><span class="ck-icon ck-icon--treat"></span><span id="n">1,280</span></div><div class="cap">Pops at 1.15 on pickup</div></div>
</div>
<script>var c=document.querySelector('.ck-counter'),n=document.getElementById('n'),v=1280;
setInterval(function(){v+=5;n.textContent=v.toLocaleString('en-US');c.classList.remove('is-pop');void c.offsetWidth;c.classList.add('is-pop');},1800);</script>
```

### Containers

#### Panel

The large sticker card for menus, pause screens and level end cards.

**Provide:** a title in `display-md` with an optional icon, the content (usually a stack of Buttons) and an optional ribbon Tag.

- `frosting` face, `stroke-lg` border, `radius-lg` corners, `shadow-sticker-lg`, `space-8` padding.
- Set it on the gingham ground for menus. Over gameplay, put `scrim` behind it.
- The optional ribbon is a straight Tag centered on the top edge, for context such as "DELIVERY PAUSED".
- Open with a spring from 0.9 scale. Close by shrinking to 0.95 and fading out over 0.15 seconds.
- Select the first button on open so gamepad players see the ring at once.

Reference markup (`components/Panel/preview.html`):

```html
<div class="ck-gingham" style="padding:var(--space-16) var(--space-8) var(--space-12);display:flex;justify-content:center">
<div class="ck-panel" style="background-color:var(--frosting);width:560px">
<span class="ck-tag ck-tag--danger ck-panel__ribbon">Delivery paused</span>
<h2 class="ck-panel__title"><span class="ck-icon ck-icon--pause"></span>Paused</h2>
<div class="ck-stack" style="row-gap:var(--space-6)">
<button class="ck-btn ck-sticker ck-press is-selected" style="justify-content:center">Keep walking</button>
<button class="ck-btn ck-btn--tactical ck-sticker ck-press" style="justify-content:center">Neighborhood map</button>
<button class="ck-btn ck-btn--secondary ck-sticker ck-press" style="justify-content:center">Settings</button>
</div></div></div>
```

#### DialogueBox

Speech from neighbors and other characters, with a round portrait, a straight name tag on the top edge and a hopping paw that says "press to continue".

**Provide:** the speaker name, a portrait (sprite or 3D render), the line of dialogue and the continue input.

- Text is `body-lg`, at most three lines. Split longer speech into several boxes.
- Type text on at about 40 characters per second, and let the continue input finish the line at once.
- The portrait sits in a `airplane-view` disc with a sticker border. When the speaker is the dog and it has fleas, the portrait jitters.
- Sits at the bottom of the screen, `space-12` from the edges, at most 960px wide.

Reference markup (`components/DialogueBox/preview.html`):

```html
<div class="ck-scatter" style="padding:var(--space-12) var(--space-8) var(--space-8)">
<div class="ck-dialogue">
<span class="ck-tag ck-tag--paper ck-dialogue__name">Mrs. Pemberton</span>
<div class="ck-dialogue__portrait is-itchy"><span class="ck-icon ck-icon--lg ck-icon--paw"></span></div>
<p class="ck-dialogue__text">Oh, a three-layer lemon cake! Mind the sprinklers on Maple Street, dear. They turn on at noon.</p>
<span class="ck-icon ck-icon--sm ck-icon--paw ck-dialogue__next" aria-hidden="true"></span>
</div></div>
```

#### HintBubble

A small tooltip with a pointer tail for tutorial hints and input prompts.

**Provide:** one short line in `caption` style and either an input cap (`.ck-key`) or a 32px icon.

- Input caps are `mocha` pills with `cream` text (11.4:1). Show the glyph for the player's current device.
- Point the tail at the thing being explained.
- Keep the line under 32 characters. Hints that need more go in a DialogueBox.

Reference markup (`components/HintBubble/preview.html`):

```html
<div class="ck-stage">
<span class="ck-hint"><span class="ck-key">X</span>Hold to scratch</span>
<span class="ck-hint"><span class="ck-key">LB</span>Brace the wagon</span>
<span class="ck-hint"><span class="ck-icon ck-icon--sm ck-icon--droplet"></span>Sprinklers turn on at noon</span>
</div>
```

#### WantedPoster

A torn paper poster taped up at a slight tilt: the word "Wanted", an instant photo of the dog with a caption, and a reward button. Used for the pound screen and the moment a catcher spots the dog.

**Provide:** a photo (a capture of the player's dog), a short caption for the photo, the reward amount in treats and the reward action.

- `parchment` paper with paper grain and a warm age stain, torn top and bottom edges, a `cinnamon` edge and a soft warm shadow. Rotated -2°.
- Two washi tape strips (pink and blue stripes) hold it up at the top corners.
- Title "Wanted" in `display-lg` or larger, set in `brick` (5.3:1 on parchment) with a white rim. No sparkles or other decoration around it.
- The photo is a white instant-photo frame tilted 2.5°, with its caption written on the frame in DynaPuff.
- The reward is a secondary Button with the treat icon, such as "Reward: 500".
- Keep it to these three parts. No description lines or tear-off tabs.
- Slap it onto the screen with a spring from 1.3 scale and 6° rotation.

Reference markup (`components/WantedPoster/preview.html`):

```html
<div class="ck-stage" style="justify-content:center;padding-top:var(--space-12);padding-bottom:var(--space-12)">
<div class="ck-poster">
<span class="ck-poster__tape ck-poster__tape--l"></span><span class="ck-poster__tape ck-poster__tape--r"></span>
<div class="ck-poster__edge"><div class="ck-poster__paper">
<h2 class="ck-poster__title ck-rimtext">Wanted</h2>
<div class="ck-poster__photo"><div class="ck-poster__shot"><span class="ck-icon ck-icon--paw"></span></div><div class="ck-poster__caption">the suspect</div></div>
<button class="ck-btn ck-btn--secondary ck-sticker ck-press ck-poster__reward"><span class="ck-icon ck-icon--treat"></span>Reward: 500</button>
</div></div>
</div></div>
```

#### LevelClearCard

The reward screen after a delivery: a big "Delivered!" with a white rim, one to three star sparkles, a short stat list and the next actions, with confetti floating around the card.

**Provide:** the street name and level, stars earned (0 to 3), cake layers left, treats earned, strikes taken, and the two actions.

- Sits on the gingham ground as a `frosting` Panel with paper grain and a stitched inner border.
- Title in `display-xl` with the white rim treatment (`ck-rimtext`). Swap "Delivered!" for "Splat!" when the cake is lost.
- Stars pop in one by one with `scale-pop` and a sparkle. Unearned stars stay greyed at 45%.
- Stats are `pure-sun` pills with an icon, a label and a DynaPuff value.
- Select "Next delivery" by default so gamepad players can continue at once.
- A thick band of confetti (about 200 pieces) hugs the card border, spilling a little inside and well outside it: outlined rectangles and ribbons, dots, sprinkles, tiny stars and triangles in every palette fill. Pieces drift gently at different speeds. Calm UI stops them.
- Keep confetti off the title, stars and buttons; it lives only near the border.

Reference markup (`components/LevelClearCard/preview.html`):

```html
<div class="ck-gingham" style="padding:var(--space-16) var(--space-12);display:flex;justify-content:center">
<div class="ck-panel ck-clear">
<!-- about 220 confetti spans: random .ck-confetti pieces (rect, is-dot, is-sprinkle, is-mini, is-star, is-tri, is-ribbon) in palette colors, placed in a band around the card border with random rotation, scale 1.0 to 1.35 and animation delay -->
<span class="ck-tag ck-tag--danger ck-panel__ribbon">Maple Street · Level 3</span>
<h2 class="ck-clear__title ck-rimtext">Delivered!</h2>
<div class="ck-clear__stars" role="img" aria-label="2 of 3 stars"><span class="ck-icon ck-icon--sparkle"></span><span class="ck-icon ck-icon--sparkle"></span><span class="ck-icon ck-icon--sparkle is-empty"></span></div>
<div class="ck-clear__stats">
<div class="ck-clear__stat"><span class="ck-icon ck-icon--cake"></span>Cake left<b>4/5</b></div>
<div class="ck-clear__stat"><span class="ck-icon ck-icon--treat"></span>Treats<b>+120</b></div>
<div class="ck-clear__stat"><span class="ck-icon ck-icon--strike"></span>Strikes<b>1</b></div>
</div>
<div class="ck-clear__actions"><button class="ck-btn ck-sticker ck-press is-selected">Next delivery</button><button class="ck-btn ck-btn--secondary ck-sticker ck-press">Retry</button></div>
</div></div>
```

### Feedback

#### TreatLoader

The loading indicator: a dog treat that turns in springy quarter steps above a "Fetching..." tag.

**Provide:** nothing. Optionally a progress value to show under the tag.

- Use on loading screens on the paw scatter ground.
- In Calm UI the treat stays still and only the dots move.
- Rotate hints under it every five seconds while loading takes longer than three.

Reference markup (`components/TreatLoader/preview.html`):

```html
<div class="ck-stage" style="justify-content:center"><div class="ck-loader" role="status" aria-label="Loading">
<span class="ck-icon ck-icon--treat"></span>
<span class="ck-tag ck-tag--paper">Fetching<span class="ck-loader__dots"><span>.</span><span>.</span><span>.</span></span></span>
</div></div>
```

### Cover (system cover art)

The design system cover: the name "Cakewalk" in DynaPuff 88px with the tagline "Cozy chaos, one fragile cake at a time." on the left; on the right, a peony-bundle slab with a tomato-jam disc, an airplane-view pill with three white dots, and a pure-sun gingham cloth bleeding off the top right, all with cinnamon outlines, white rims and soft shadows.

```html
<!-- @dsCard height=288 -->
<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>Cakewalk</title>
<style>
  html, body { margin:0; height:100%; }
  body { background:var(--surface); color:var(--ink); font-family:var(--font-body, "Quicksand", system-ui, sans-serif); overflow:hidden; }
  .cover { position:relative; width:960px; height:288px; overflow:hidden; }
  .art { position:absolute; top:0; left:480px; width:480px; height:288px; overflow:hidden; }
  .art svg { display:block; width:480px; height:288px; overflow:visible; }
  .peony { fill:var(--peony-bundle); }
  .air { fill:var(--airplane-view); }
  .jam { fill:var(--tomato-jam); }
  .sun { fill:var(--pure-sun); }
  .half { fill-opacity:.6; }
  .paper { fill:var(--cream); }
  .milk { fill:var(--frosting); }
  .rim { stroke:var(--rim); stroke-width:13; fill:var(--rim); }
  .edge { stroke:var(--line); stroke-width:var(--stroke-md); }
  .edge-lg { stroke:var(--line); stroke-width:var(--stroke-lg); fill:none; }
  .soft { filter:drop-shadow(0 8px 10px #7a544638); }
  .r-lg { rx:var(--radius-lg); }
  .words { position:absolute; left:var(--space-12); bottom:var(--space-12); max-width:440px; }
  .name { margin:0; font-family:var(--font-display, "DynaPuff", system-ui, sans-serif); font-size:88px; line-height:.92; font-weight:700; letter-spacing:-0.02em; color:var(--ink); }
  .tag { margin:var(--space-3) 0 0 4px; font-size:14px; line-height:20px; font-weight:700; color:var(--ink-muted); }
</style>
</head>
<body>
<div class="cover">
<div class="art" aria-hidden="true">
<svg viewBox="0 0 480 288" width="480" height="288">
<!--
  blocks      gingham field (pure-sun at 60% over cream) 336x248 bled off the top and right · peony-bundle slab 176x200, the largest solid block · airplane-view pill 208x64 · tomato-jam disc r24 · cinnamon outlines with a frosting die-cut rim
  arrangement one tall peony slab with satellites, stacked over a picnic cloth that runs off the corner, like stickers dropped on a tablecloth
  pattern     the gingham check, from "Gingham / Picnic Plaid for the main menu background": 24px bands at a 48px pitch (space-6 and 2 x space-6)
  scales      sides in space-2 multiples; slab and cloth corners radius-lg (40); pill rx 32 (half of 64); edges stroke-md (3) and stroke-lg (4); shadow-sticker rim and soft drop
-->
<defs><clipPath id="cloth"><rect x="200" y="-40" width="336" height="248" rx="40"/></clipPath></defs>
<rect class="paper" x="200" y="-40" width="336" height="248" rx="40"/>
<g clip-path="url(#cloth)"><rect class="sun half" x="200" y="-40" width="24" height="248"/><rect class="sun half" x="248" y="-40" width="24" height="248"/><rect class="sun half" x="296" y="-40" width="24" height="248"/><rect class="sun half" x="344" y="-40" width="24" height="248"/><rect class="sun half" x="392" y="-40" width="24" height="248"/><rect class="sun half" x="440" y="-40" width="24" height="248"/><rect class="sun half" x="488" y="-40" width="24" height="248"/><rect class="sun half" x="536" y="-40" width="24" height="248"/><rect class="sun half" x="200" y="-40" width="336" height="24"/><rect class="sun half" x="200" y="8" width="336" height="24"/><rect class="sun half" x="200" y="56" width="336" height="24"/><rect class="sun half" x="200" y="104" width="336" height="24"/><rect class="sun half" x="200" y="152" width="336" height="24"/><rect class="sun half" x="200" y="200" width="336" height="24"/></g>
<rect class="edge-lg r-lg" x="200" y="-40" width="336" height="248" rx="40"/>
<g class="soft">
<rect class="rim r-lg" x="40" y="64" width="176" height="200" rx="40"/>
<circle class="rim" cx="128" cy="58" r="24"/>
<rect class="rim" x="240" y="196" width="208" height="64" rx="32"/>
</g>
<rect class="peony edge r-lg" x="40" y="64" width="176" height="200" rx="40"/>
<circle class="jam edge" cx="128" cy="58" r="24"/>
<rect class="air edge" x="240" y="196" width="208" height="64" rx="32"/>
<circle class="milk edge" cx="280" cy="228" r="11"/>
<circle class="milk edge" cx="320" cy="228" r="11"/>
<circle class="milk edge" cx="360" cy="228" r="11"/>
</svg>
</div>
<div class="words">
<h1 class="name">Cakewalk</h1>
<p class="tag">Cozy chaos, one fragile cake at a time.</p>
</div>
</div>
</body>
</html>
```

---

## 6. Assets (every file)

### Logos (`assets/Logos/`)

- `cakewalk-wordmark.svg`: the game title in DynaPuff Bold outlines, each letter tilted for bounce. Pink fill, `cinnamon` outline, a thick white sticker rim and a soft warm shadow. Fixed colors: use as provided on `cream`, `pure-sun` or gingham.

| File | Type | Size (bytes) |
| --- | --- | --- |
| `assets/Logos/cakewalk-wordmark.svg` | image/svg+xml | 20323 |

### Icons (`assets/Icons/`)

Original kawaii sticker icons on a 64px grid: one bright fill, a soft `cinnamon` outline, a white die-cut rim, a glossy highlight and a soft warm shadow. Food and water icons have little faces. Colors are fixed in the files and use the brighter reference hues. Show at 38, 56 or 76px.

- `paw.svg`: the dog, "continue". Bubble Gum.
- `sparkle.svg`: rewards and new items. Pure Sun.
- `treat.svg`: currency and loading. Peachy jam, with a face.
- `cake.svg`: cake integrity. Sponge yellow, peony frosting and a jam cherry, with a face.
- `wagon.svg`: the wagon and physics hints. A classic red steel wagon with no branding: cherry body, white pinstripe, black tires with white hubs and a long T-handle.
- `flea.svg`: flea infestation. Soft brown with blush.
- `droplet.svg`: sprinklers, hydrants and water. Airplane View, with a face.
- `strike.svg`: a pound strike. Peony Bundle.
- `check.svg`: delivered and confirm. Limeade.
- `pause.svg`: pause. Airplane View.

Each icon also has an ink version, such as `droplet-ink.svg`: a solid `mocha` silhouette with `cream` details. Use the ink versions inside colored buttons, icon buttons and tags so the icon always contrasts with its fill (4.7:1 or better). Use the full-color versions on cream, frosting and parchment.

| File | Type | Size (bytes) |
| --- | --- | --- |
| `assets/Icons/paw.svg` | image/svg+xml | 2025 |
| `assets/Icons/sparkle.svg` | image/svg+xml | 971 |
| `assets/Icons/treat.svg` | image/svg+xml | 1951 |
| `assets/Icons/cake.svg` | image/svg+xml | 2256 |
| `assets/Icons/wagon.svg` | image/svg+xml | 2438 |
| `assets/Icons/flea.svg` | image/svg+xml | 1419 |
| `assets/Icons/droplet.svg` | image/svg+xml | 1394 |
| `assets/Icons/strike.svg` | image/svg+xml | 906 |
| `assets/Icons/check.svg` | image/svg+xml | 914 |
| `assets/Icons/pause.svg` | image/svg+xml | 966 |
| `assets/Icons/paw-ink.svg` | image/svg+xml | 701 |
| `assets/Icons/sparkle-ink.svg` | image/svg+xml | 361 |
| `assets/Icons/treat-ink.svg` | image/svg+xml | 772 |
| `assets/Icons/cake-ink.svg` | image/svg+xml | 1022 |
| `assets/Icons/wagon-ink.svg` | image/svg+xml | 915 |
| `assets/Icons/flea-ink.svg` | image/svg+xml | 710 |
| `assets/Icons/droplet-ink.svg` | image/svg+xml | 595 |
| `assets/Icons/strike-ink.svg` | image/svg+xml | 304 |
| `assets/Icons/check-ink.svg` | image/svg+xml | 312 |
| `assets/Icons/pause-ink.svg` | image/svg+xml | 332 |

### Motifs (`assets/Motifs/`)

Seamless background tiles and edges. Keep them behind content, never behind small text.

- `gingham-tile.svg`: 48px picnic gingham, `pure-sun` bands at 60% over `cream`. Menu and pause grounds.
- `paw-scatter-tile.svg`: 240px tile of pale pink, yellow and blue paws, sparkles and hearts on `cream`. Empty states, loading, behind dialogue.
- `torn-edge.svg`: a torn white paper strip with a 3px `cinnamon` edge, for wanted posters and notes.

| File | Type | Size (bytes) |
| --- | --- | --- |
| `assets/Motifs/gingham-tile.svg` | image/svg+xml | 302 |
| `assets/Motifs/paw-scatter-tile.svg` | image/svg+xml | 3184 |
| `assets/Motifs/torn-edge.svg` | image/svg+xml | 714 |

### Bark (`assets/Bark/`)

Comic "bark" bursts spawned at the dog's mouth every time it barks. There is one file per direction, so the burst always points the way the dog faces. These are provided art: use them as they are.

- Each file is 256 x 256 with the pivot at the exact center (128, 128). Place the pivot on the dog's mouth.
- Every file is the same drawing rotated in 45° steps (clockwise from right): `bark_right` 0°, `bark_down_right` 45°, `bark_down` 90°, `bark_down_left` 135°, `bark_left` 180°, `bark_up_left` 225°, `bark_up` 270°, `bark_up_right` 315°.
- Drawn as a spiky yellow `#ffd23f` burst with a solid black outline, plus three thin black zigzag sound lines (7px) with sharp corners and flat, square-cut ends. Nothing in the bark is rounded.
- `bark_preview_sheet.svg` lays all eight around the pivot for reference. It is not used in game.
- Spawn, pop and fade: scale from 0.6 to 1.15 and spring back to 1 in about 0.25 seconds, hold briefly, fade out by 0.45 seconds, then return it to the pool. In Calm UI, skip the pop and use a short fade only.

| File | Type | Size (bytes) |
| --- | --- | --- |
| `assets/Bark/bark_right.svg` | image/svg+xml | 1253 |
| `assets/Bark/bark_down_right.svg` | image/svg+xml | 1254 |
| `assets/Bark/bark_down.svg` | image/svg+xml | 1254 |
| `assets/Bark/bark_down_left.svg` | image/svg+xml | 1255 |
| `assets/Bark/bark_left.svg` | image/svg+xml | 1255 |
| `assets/Bark/bark_up_left.svg` | image/svg+xml | 1255 |
| `assets/Bark/bark_up.svg` | image/svg+xml | 1255 |
| `assets/Bark/bark_up_right.svg` | image/svg+xml | 1255 |
| `assets/Bark/bark_preview_sheet.svg` | image/svg+xml | 10573 |

### Cursors (`assets/Cursors/`)

64px PNG cursors for Unity (Texture Type: Cursor). Hotspot (15, 16), the tip of the top-left toe.

- `paw-cursor.png`: default and hover.
- `paw-cursor-pressed.png`: while the mouse button is held. Smaller and without its shadow.

| File | Type | Size (bytes) |
| --- | --- | --- |
| `assets/Cursors/paw-cursor.png` | image/png | 6449 |
| `assets/Cursors/paw-cursor-pressed.png` | image/png | 3225 |

### Unity helpers (`assets/Unity/`)

Helper sprites for building the sticker look in Unity.

- `soft-shadow-9slice.png`: a 128px white blur on transparent. Import as a Sprite with 48px borders on every side, use Image Type *Sliced*, and tint it `cinnamon` at 30% to draw the soft shadow under any sticker.

| File | Type | Size (bytes) |
| --- | --- | --- |
| `assets/Unity/soft-shadow-9slice.png` | image/png | 5977 |

### Fonts and licenses (`fonts/`, `licenses/`)

| File | Use |
| --- | --- |
| `fonts/DynaPuff-SemiBold.ttf` | Display, weight 600 (button labels, card titles) |
| `fonts/DynaPuff-Bold.ttf` | Display, weight 700 (titles, numbers) |
| `fonts/Quicksand-Medium.ttf` | Body, weight 500 (available; the UI uses 600 and 700) |
| `fonts/Quicksand-SemiBold.ttf` | Body, weight 600 |
| `fonts/Quicksand-Bold.ttf` | Body, weight 700 |
| `licenses/OFL-DynaPuff.txt` | SIL Open Font License for DynaPuff |
| `licenses/OFL-Quicksand.txt` | SIL Open Font License for Quicksand |

### Art recipes (to draw new art that matches)

- **Full-color sticker icon:** a 64px grid drawn in an 80 x 80 viewBox (`-8 -8 80 80`) to leave room for the rim. One bright fill; a cinnamon (#7A5446) outline about 2.5px visible (a 5px stroke drawn under the fill); a white die-cut rim about 4px visible (a 13px white stroke under the outline); a soft drop shadow (`feDropShadow dx=0 dy=3 stdDeviation=2.4`, cinnamon at 32%); one glossy white highlight at 80%. Friendly objects (treat, cake, droplet) get a face: two mocha dot eyes (radius 2.2), a tiny "w" smile and pink blush ovals (#FF8FA3 at 75%). Never put faces on warnings.
- **Ink icon:** the same drawing as a solid mocha (#4A3028) silhouette in a 60 x 60 viewBox (`2 2 60 60`), with cream (#FFF8F1) details (highlights, eyes, smile, check mark, pause bars, hubcaps) and 2.4px cream cut lines where two parts overlap. No rim, no shadow.
- **Fixed icon colors:** paw #F29CC3; sparkle #F4D242; treat #E8906C; cake sponge #FFE59A, frosting #FFAFB4, cherry #E8906C; droplet #80B0E8; strike #FFAFB4 with a mocha "!"; check #D6D35F with a mocha check; pause #80B0E8 with mocha bars; flea #9A7262 with a white eye and pink blush; wagon body #E8473F, rim lip #F7706A, lower shade #C2352F, white pinstripe, tires #4A3028, hubs #FFF8F1, hub centers #C9BDB6, handle #4A3028.
- **Wordmark:** "Cakewalk" in DynaPuff Bold at 160px, converted to outlines with overlaps removed. Letters are rotated (-4, 3, -2, 4, -3, 2, -4, 3 degrees) and nudged vertically (0, -6, 2, -8, 0, -4, 4, -6 px). Layers from bottom: soft shadow (dy 8, blur 6, cinnamon at 30%), white rim (30px stroke), cinnamon outline (9px stroke), fill #FFB3BE.
- **Cursor:** the paw icon rotated -28° and rendered as a 64 x 64 PNG; hotspot (15, 16). The pressed version drops the shadow and is drawn at 90% scale.
- **Gingham tile:** 48 x 48; cream ground (#FFF8F1) with a 24px vertical band and a 24px horizontal band of #FFD84A at 40%, so the crossing reads darker.
- **Paw scatter tile:** 240 x 240 cream tile with five paws, four sparkles and two hearts in pale pink #FFE0E3, pale yellow #FFEDB8 and pale blue #E3EEFB.
- **Torn edge strip:** 480 x 52 white paper with a random torn top edge and a 3px cinnamon outline.
- **Soft shadow sprite:** 128 x 128 white rounded rectangle (72px, radius 36) blurred by 10px on transparent; 9-slice borders of 48px.

---

## 7. Reference styling (component CSS)

This is the full component stylesheet the design system previews use (`components/bundle.css`), with embedded binary data replaced by notes. Translate it to USS or uGUI as described in section 8. It also documents exact sizes, paddings and effects for each component.

Before this stylesheet, the previews load the token variables (every token in section 4 becomes a CSS custom property of the same name, for example `--peony-bundle`, `--space-4`, `--shadow-sticker`, `--font-display`).

```css
/* Brand fonts, embedded so every preview renders in DynaPuff and Quicksand (Latin subset of fonts/*.ttf) */
@font-face { font-family: "DynaPuff"; font-weight: 600; font-style: normal; font-display: block; src: url("<embedded woff2: Latin subset of fonts/DynaPuff-SemiBold.ttf>") format("woff2"); }
@font-face { font-family: "DynaPuff"; font-weight: 700; font-style: normal; font-display: block; src: url("<embedded woff2: Latin subset of fonts/DynaPuff-Bold.ttf>") format("woff2"); }
@font-face { font-family: "Quicksand"; font-weight: 500; font-style: normal; font-display: block; src: url("<embedded woff2: Latin subset of fonts/Quicksand-Medium.ttf>") format("woff2"); }
@font-face { font-family: "Quicksand"; font-weight: 600; font-style: normal; font-display: block; src: url("<embedded woff2: Latin subset of fonts/Quicksand-SemiBold.ttf>") format("woff2"); }
@font-face { font-family: "Quicksand"; font-weight: 700; font-style: normal; font-display: block; src: url("<embedded woff2: Latin subset of fonts/Quicksand-Bold.ttf>") format("woff2"); }
/* Cakewalk component styles. Every value comes from tokens.css. */
html, body { margin: 0; }
body { background: var(--surface); color: var(--ink); font-family: var(--font-body, "Quicksand", system-ui, sans-serif); font-weight: 600; -webkit-font-smoothing: antialiased; }
.ck-stage { padding: var(--space-8); display: flex; flex-wrap: wrap; align-items: center; column-gap: var(--space-8); row-gap: var(--space-6); }
.ck-stack { display: flex; flex-direction: column; row-gap: var(--space-4); }
.ck-gingham { background-color: var(--cream); background-image: linear-gradient(90deg, #ffeda899 50%, #ffeda800 50%), linear-gradient(#ffeda899 50%, #ffeda800 50%); background-size: 48px 48px; }
.ck-scatter { background-color: var(--cream); background-image: url("<assets/Motifs/paw-scatter-tile.svg>"); background-size: 240px 240px; }

/* Shared sticker behaviour */
.ck-sticker { --ck-inset: 0 0 0 0 #0000; border: var(--stroke-md) solid var(--line); box-shadow: var(--ck-inset), var(--shadow-sticker); transition: transform .32s cubic-bezier(.34,1.56,.64,1), box-shadow .32s cubic-bezier(.34,1.56,.64,1), background-color .2s ease-out; }
.ck-press { cursor: url("<assets/Cursors/paw-cursor.png>") 15 16, pointer; }
.ck-press:hover, .ck-press.is-hover { transform: translateY(-2px) scale(var(--scale-hover)); box-shadow: var(--ck-inset), var(--shadow-lift); }
.ck-press:active, .ck-press.is-pressed { transform: translateY(2px) scale(var(--scale-press)); box-shadow: var(--ck-inset), var(--shadow-pressed); cursor: url("<assets/Cursors/paw-cursor-pressed.png>") 15 16, pointer; transition-duration: .08s; }
.ck-press:focus-visible, .ck-press.is-selected { outline: var(--ring-width) solid var(--ring); outline-offset: var(--ring-offset); transform: translateY(-2px) scale(var(--scale-hover)); box-shadow: var(--ck-inset), var(--shadow-lift); }
.ck-press:focus { outline-style: none; }
.ck-press:focus-visible { outline-style: solid; }

/* Icons: the sticker SVGs from assets/Icons */
.ck-icon { display: inline-block; width: 56px; height: 56px; background: center / contain no-repeat; flex: none; }
.ck-icon--sm { width: 38px; height: 38px; }
.ck-icon--lg { width: 76px; height: 76px; }
/* .ck-icon--<name> { background-image: url(<assets/Icons/<name>.svg>); } for cake, check, droplet, flea, pause, paw, sparkle, strike, treat, wagon */

/* Button */
.ck-btn { font-family: var(--font-display, "DynaPuff", system-ui, sans-serif); font-size: 30px; line-height: 34px; font-weight: 600; letter-spacing: -0.005em; color: var(--ink); background: var(--peony-bundle); border-radius: var(--radius-pill); height: 76px; padding: 0 var(--space-8); display: inline-flex; align-items: center; column-gap: var(--space-3); white-space: nowrap; }
.ck-btn .ck-icon { width: 48px; height: 48px; margin-left: calc(var(--space-2) * -1); }
.ck-btn--tactical { background: var(--airplane-view); }
.ck-btn--secondary { background: var(--pure-sun); }
.ck-btn--go { background: var(--tomato-jam); border-radius: var(--radius-pill); height: 92px; padding: 0 var(--space-12); font-size: 40px; font-weight: 700; }
.ck-btn.is-disabled, .ck-btn:disabled { background: var(--cream); color: var(--ink-muted); border-style: dashed; border-color: var(--cocoa); box-shadow: 0 0 0 5px var(--frosting); transform: none; cursor: not-allowed; }

/* Icon button */
.ck-iconbtn { width: 80px; height: 80px; border-radius: var(--radius-pill); background: var(--frosting); display: inline-flex; align-items: center; justify-content: center; padding: 0; }
.ck-iconbtn--tactical { background: var(--airplane-view); }
.ck-iconbtn--secondary { background: var(--pure-sun); }

/* Tag */
.ck-tag { display: inline-flex; align-items: center; column-gap: var(--space-1); font-family: var(--font-body, "Quicksand", system-ui, sans-serif); font-size: 22px; line-height: 28px; font-weight: 700; letter-spacing: 0.03em; text-transform: uppercase; color: var(--ink); background: var(--pure-sun); border: var(--stroke-sm) solid var(--line); border-radius: var(--radius-sm); box-shadow: var(--shadow-sticker-sm); padding: var(--space-1) var(--space-3); }
.ck-tag .ck-icon { width: 34px; height: 34px; margin-left: calc(var(--space-1) * -1); }
.ck-tag--danger { background: var(--peony-bundle); }
.ck-tag--tactical { background: var(--airplane-view); }
.ck-tag--success { background: var(--limeade); }
.ck-tag--paper { background: var(--frosting); }

/* Toggle */
.ck-toggle { position: relative; width: 104px; height: 56px; border-radius: var(--radius-pill); background: var(--latte); padding: 0; flex: none; }
.ck-toggle__knob { position: absolute; top: 4px; left: 4px; width: 40px; height: 40px; border-radius: var(--radius-pill); background: var(--frosting); border: var(--stroke-md) solid var(--line); box-shadow: 0 3px 6px #7a544633; box-sizing: border-box; transition: left .38s cubic-bezier(.34,1.56,.64,1), background-color .2s; }
.ck-toggle[aria-checked="true"] { background: var(--limeade); }
.ck-toggle[aria-checked="true"] .ck-toggle__knob { left: 52px; }
.ck-row { display: flex; align-items: center; justify-content: space-between; column-gap: var(--space-8); background: var(--pure-sun); border: var(--stroke-md) solid var(--line); border-radius: var(--radius-md); box-shadow: var(--shadow-sticker); padding: var(--space-4) var(--space-6); font-size: 26px; line-height: 36px; font-weight: 600; min-width: 520px; box-sizing: border-box; }
.ck-row__state { font-size: 22px; line-height: 28px; font-weight: 700; letter-spacing: 0.03em; text-transform: uppercase; color: var(--ink); margin-right: var(--space-4); }
.ck-row__end { display: flex; align-items: center; }

/* Meters */
.ck-meter { width: 400px; }
.ck-meter__head { display: flex; align-items: center; column-gap: var(--space-2); margin-bottom: var(--space-2); font-size: 22px; line-height: 28px; font-weight: 700; letter-spacing: 0.03em; text-transform: uppercase; }
.ck-meter__head .ck-icon { width: 46px; height: 46px; }
.ck-meter__value { margin-left: auto; font-family: var(--font-display, "DynaPuff", system-ui, sans-serif); font-weight: 700; font-size: 28px; letter-spacing: 0; }
.ck-meter__track { height: 44px; border-radius: var(--radius-pill); background: var(--meter-track); border: var(--stroke-md) solid var(--line); box-shadow: var(--shadow-sticker); padding: 5px; box-sizing: border-box; display: flex; }
.ck-meter__fill { height: 100%; border-radius: var(--radius-pill); background: var(--limeade); border: none; box-sizing: border-box; position: relative; transition: width .5s cubic-bezier(.34,1.56,.64,1); min-width: 26px; }
.ck-meter--danger .ck-meter__fill { background: var(--peony-bundle); }
.ck-segments { display: flex; column-gap: var(--space-2); }
.ck-segment { flex: 1; height: 100%; border-radius: var(--radius-pill); background: var(--peony-bundle); border: none; box-sizing: border-box; }
.ck-segment.is-empty { background: transparent; border: var(--stroke-sm) dashed #fff8f18c; }

/* Status effects */
@keyframes ck-scratch { 0%, 86%, 100% { transform: translate(0,0) rotate(0); } 87% { transform: translate(-3px,1px) rotate(-1.5deg); } 89% { transform: translate(3px,-2px) rotate(1.5deg); } 91% { transform: translate(-2px,2px) rotate(-1deg); } 93% { transform: translate(3px,0) rotate(1deg); } 95% { transform: translate(-3px,-1px) rotate(-1.5deg); } 97% { transform: translate(2px,1px) rotate(.5deg); } }
.is-itchy { animation: ck-scratch 3.2s linear infinite; }
@keyframes ck-pulse { 0%, 100% { background-color: var(--frosting); transform: scale(1); } 50% { background-color: var(--peony-bundle); transform: scale(1.04); } }
.is-close { animation: ck-pulse 1.4s ease-in-out infinite; }
@keyframes ck-pop { 0% { transform: scale(1); } 35% { transform: scale(var(--scale-pop)); } 100% { transform: scale(1); } }
.is-pop { animation: ck-pop .45s cubic-bezier(.34,1.56,.64,1); }
@keyframes ck-wobble { 0%, 100% { transform: rotate(0); } 25% { transform: rotate(-4deg); } 75% { transform: rotate(4deg); } }
.is-wobbly { animation: ck-wobble .6s ease-in-out infinite; transform-origin: 50% 90%; }
@keyframes ck-hop { 0%, 100% { transform: translateY(0); } 40% { transform: translateY(-10px); } 60% { transform: translateY(-10px); } }

/* Pound meter */
.ck-pound { display: inline-flex; flex-direction: column; row-gap: var(--space-2); background: var(--frosting); border: var(--stroke-md) solid var(--line); border-radius: var(--radius-lg); box-shadow: var(--shadow-sticker); padding: var(--space-4) var(--space-6); }
.ck-pound__strikes { display: flex; column-gap: var(--space-3); }
.ck-strike { width: 56px; height: 56px; border-radius: var(--radius-pill); border: var(--stroke-md) dashed #7a544680; box-sizing: border-box; background: transparent; }
.ck-strike.is-on { border: none; background: center / contain no-repeat url("<assets/Icons/strike.svg>"); }
.ck-pound__note { font-size: 20px; line-height: 26px; font-weight: 700; color: var(--ink-muted); }

/* Treat counter */
.ck-counter { display: inline-flex; align-items: center; column-gap: var(--space-3); background: var(--pure-sun); border: var(--stroke-md) solid var(--line); border-radius: var(--radius-pill); box-shadow: var(--shadow-sticker); height: 72px; padding: 0 var(--space-6) 0 var(--space-2); box-sizing: border-box; font-family: var(--font-display, "DynaPuff", system-ui, sans-serif); font-size: 44px; line-height: 44px; font-weight: 700; font-variant-numeric: tabular-nums; }
.ck-counter .ck-icon { width: 76px; height: 76px; margin-top: -6px; }

/* Panel */
.ck-panel { border: var(--stroke-lg) solid var(--line); border-radius: var(--radius-lg); box-shadow: var(--shadow-sticker-lg); padding: var(--space-8); box-sizing: border-box; position: relative; }
.ck-panel__title { font-family: var(--font-display, "DynaPuff", system-ui, sans-serif); font-size: 48px; line-height: 52px; font-weight: 700; letter-spacing: -0.01em; margin: 0 0 var(--space-6); display: flex; align-items: center; column-gap: var(--space-3); }
.ck-panel__ribbon { position: absolute; top: -26px; left: 50%; transform: translateX(-50%); }

/* Dialogue box */
.ck-dialogue { display: flex; align-items: flex-start; column-gap: var(--space-6); background: var(--frosting); border: var(--stroke-lg) solid var(--line); border-radius: var(--radius-lg); box-shadow: var(--shadow-sticker-lg); padding: var(--space-8); position: relative; max-width: 960px; box-sizing: border-box; }
.ck-dialogue__portrait { width: 120px; height: 120px; border-radius: var(--radius-pill); background: var(--airplane-view); border: var(--stroke-md) solid var(--line); box-shadow: var(--shadow-sticker); display: flex; align-items: center; justify-content: center; flex: none; }
.ck-dialogue__name { position: absolute; top: -24px; left: 168px; }
.ck-dialogue__text { font-size: 30px; line-height: 42px; font-weight: 700; margin: var(--space-2) 0 0; }
.ck-dialogue__next { position: absolute; right: var(--space-6); bottom: var(--space-4); animation: ck-hop 1s cubic-bezier(.34,1.56,.64,1) infinite; }

/* Hint bubble */
.ck-hint { position: relative; display: inline-flex; align-items: center; column-gap: var(--space-2); background: var(--frosting); border: var(--stroke-sm) solid var(--line); border-radius: var(--radius-sm); box-shadow: var(--shadow-sticker-sm); padding: var(--space-2) var(--space-4); font-size: 20px; line-height: 26px; font-weight: 700; }
.ck-hint::after { content: ""; position: absolute; left: 32px; bottom: -11px; width: 16px; height: 16px; background: var(--frosting); border-right: var(--stroke-sm) solid var(--line); border-bottom: var(--stroke-sm) solid var(--line); transform: rotate(45deg); }
.ck-key { display: inline-flex; align-items: center; justify-content: center; min-width: 34px; height: 34px; padding: 0 var(--space-2); box-sizing: border-box; border-radius: var(--radius-pill); background: var(--ink); color: var(--cream); font-family: var(--font-display, "DynaPuff", system-ui, sans-serif); font-size: 20px; font-weight: 700; line-height: 1; }

/* Wanted poster */
.ck-poster { position: relative; width: 420px; transform: rotate(-2deg); filter: drop-shadow(0 14px 18px #7a544647); margin-top: var(--space-6); }
.ck-poster__edge { background: var(--line); padding: 3px; clip-path: polygon(0.0% 1.49%, 3.9% 1.91%, 8.3% 1.78%, 12.6% 0.07%, 15.9% 2.26%, 19.6% 2.16%, 22.0% 1.13%, 24.8% 1.31%, 28.3% 0.03%, 31.0% 0.67%, 35.3% 1.84%, 37.9% 1.91%, 40.4% 1.48%, 42.9% 0.00%, 47.1% 0.50%, 49.8% 2.36%, 54.0% 0.69%, 58.4% 1.29%, 62.2% 0.49%, 66.5% 1.66%, 71.0% 2.14%, 73.8% 0.87%, 76.4% 0.35%, 78.8% 0.72%, 82.4% 0.01%, 86.1% 0.81%, 89.0% 1.96%, 92.3% 0.76%, 95.6% 1.69%, 98.0% 2.34%, 100% 1.80%, 100.0% 97.97%, 97.8% 98.11%, 94.7% 98.61%, 92.5% 99.89%, 89.9% 97.71%, 87.2% 98.19%, 82.9% 97.74%, 79.9% 99.15%, 76.5% 98.14%, 74.0% 98.20%, 70.0% 97.94%, 67.7% 97.73%, 65.3% 99.18%, 61.7% 97.80%, 58.7% 97.78%, 55.3% 99.25%, 52.3% 99.57%, 50.0% 99.64%, 46.2% 97.61%, 43.6% 99.88%, 39.1% 98.72%, 36.0% 99.43%, 32.4% 98.02%, 29.2% 98.99%, 26.9% 97.80%, 24.6% 98.82%, 20.5% 99.69%, 16.6% 97.72%, 12.9% 98.11%, 10.5% 98.96%, 7.9% 97.97%, 5.1% 98.91%, 0.6% 97.95%, 0% 98.91%); }
.ck-poster__paper { background-color: var(--parchment); background-image: url("<embedded SVG: paper grain noise, 180x180, feTurbulence fractalNoise baseFrequency .85, 2 octaves, mocha at 9% alpha>"), radial-gradient(ellipse at 25% 15%, #ffffffb3, #ffffff00 55%), radial-gradient(ellipse at 85% 85%, #e2b77a59, #e2b77a00 60%); clip-path: polygon(0.0% 1.49%, 3.9% 1.91%, 8.3% 1.78%, 12.6% 0.07%, 15.9% 2.26%, 19.6% 2.16%, 22.0% 1.13%, 24.8% 1.31%, 28.3% 0.03%, 31.0% 0.67%, 35.3% 1.84%, 37.9% 1.91%, 40.4% 1.48%, 42.9% 0.00%, 47.1% 0.50%, 49.8% 2.36%, 54.0% 0.69%, 58.4% 1.29%, 62.2% 0.49%, 66.5% 1.66%, 71.0% 2.14%, 73.8% 0.87%, 76.4% 0.35%, 78.8% 0.72%, 82.4% 0.01%, 86.1% 0.81%, 89.0% 1.96%, 92.3% 0.76%, 95.6% 1.69%, 98.0% 2.34%, 100% 1.80%, 100.0% 97.97%, 97.8% 98.11%, 94.7% 98.61%, 92.5% 99.89%, 89.9% 97.71%, 87.2% 98.19%, 82.9% 97.74%, 79.9% 99.15%, 76.5% 98.14%, 74.0% 98.20%, 70.0% 97.94%, 67.7% 97.73%, 65.3% 99.18%, 61.7% 97.80%, 58.7% 97.78%, 55.3% 99.25%, 52.3% 99.57%, 50.0% 99.64%, 46.2% 97.61%, 43.6% 99.88%, 39.1% 98.72%, 36.0% 99.43%, 32.4% 98.02%, 29.2% 98.99%, 26.9% 97.80%, 24.6% 98.82%, 20.5% 99.69%, 16.6% 97.72%, 12.9% 98.11%, 10.5% 98.96%, 7.9% 97.97%, 5.1% 98.91%, 0.6% 97.95%, 0% 98.91%); padding: 56px 36px 48px; text-align: center; }
.ck-poster__title { font-family: var(--font-display, "DynaPuff", system-ui, sans-serif); font-size: 84px; line-height: 84px; font-weight: 700; letter-spacing: -0.01em; color: var(--brick); margin: 0; display: flex; align-items: center; justify-content: center; column-gap: var(--space-2); }
.ck-poster__title .ck-icon { width: 44px; height: 44px; }
.ck-poster__photo { margin: var(--space-4) auto var(--space-8); width: 268px; padding: 12px 12px 10px; background: var(--frosting); border: var(--stroke-sm) solid var(--line); border-radius: 6px; box-shadow: 0 6px 12px #7a544633; transform: rotate(2.5deg); }
.ck-poster__shot { height: 200px; border-radius: 4px; background: radial-gradient(circle at 70% 25%, #ffffff80 0 10%, #ffffff00 30%), linear-gradient(180deg, #a9cdf6, var(--airplane-view)); display: flex; align-items: center; justify-content: center; position: relative; overflow: hidden; }
.ck-poster__shot::after { content: ""; position: absolute; left: -10%; right: -10%; bottom: -30px; height: 64px; border-radius: 50%; background: var(--limeade); border-top: var(--stroke-sm) solid var(--line); }
.ck-poster__shot .ck-icon { width: 120px; height: 120px; position: relative; z-index: 1; margin-top: -8px; }
.ck-poster__caption { font-family: var(--font-display, "DynaPuff", system-ui, sans-serif); font-size: 24px; line-height: 30px; font-weight: 600; margin-top: 8px; }
.ck-poster__tape { position: absolute; top: -8px; width: 120px; height: 34px; z-index: 2; background: repeating-linear-gradient(135deg, #ff8ec4bf 0 8px, #ffc2dcbf 8px 16px); border-left: 2px dashed #ffffffb3; border-right: 2px dashed #ffffffb3; box-shadow: 0 3px 6px #7a544626; }
.ck-poster__tape--l { left: -26px; transform: rotate(-32deg); }
.ck-poster__tape--r { right: -26px; transform: rotate(30deg); background: repeating-linear-gradient(135deg, #7fb2f0bf 0 8px, #c4defabf 8px 16px); }

/* Loader */
@keyframes ck-spin { 0% { transform: rotate(0); } 25% { transform: rotate(90deg); } 50% { transform: rotate(180deg); } 75% { transform: rotate(270deg); } 100% { transform: rotate(360deg); } }
.ck-loader { display: inline-flex; flex-direction: column; align-items: center; row-gap: var(--space-3); }
.ck-loader .ck-icon { width: 112px; height: 112px; animation: ck-spin 2s cubic-bezier(.34,1.56,.64,1) infinite; }
.ck-loader__dots span { display: inline-block; animation: ck-hop .9s ease-in-out infinite; }
.ck-loader__dots span:nth-child(2) { animation-delay: .15s; }
.ck-loader__dots span:nth-child(3) { animation-delay: .3s; }

/* Reduce motion: the OS setting or the in-game "Calm UI" option */
@media (prefers-reduced-motion: reduce) { .is-itchy, .is-close, .is-pop, .is-wobbly, .ck-dialogue__next, .ck-loader .ck-icon, .ck-loader__dots span { animation-duration: 0s !important; animation-iteration-count: 1 !important; } .ck-sticker { transition-duration: 0s; } }
.ck-calm .is-itchy, .ck-calm .is-close, .ck-calm .is-pop, .ck-calm .is-wobbly { animation: none; }

/* Neighborhood accents */
.ck-tag--reward { background: var(--pure-sun); }
.ck-tag--itchy { background: var(--monet-ponds); }
.ck-tag--player { background: var(--bubble-gum); }
.ck-tag--rare { background: var(--autumn-lavender); }
.ck-meter__head .ck-tag { font-size: 20px; line-height: 24px; padding: 2px var(--space-2); box-shadow: none; }
.ck-meter__head .ck-tag .ck-icon { width: 28px; height: 28px; }

/* The dark ground: large text in ink-on-deep, ring in pure-sun */
.ck-deep { background: var(--tropical-rain); color: var(--ink-on-deep); }
.ck-deep .cap { color: var(--ink-on-deep); font-size: 24px; }
.ck-deep .ck-press:focus-visible, .ck-deep .ck-press.is-selected { outline-color: var(--pure-sun); }

/* Shine and texture */
body { background-image: url("<embedded SVG: paper grain noise, 180x180, feTurbulence fractalNoise baseFrequency .85, 2 octaves, mocha at 9% alpha>"); }
.ck-gingham { background-image: url("<embedded SVG: paper grain noise, 180x180, feTurbulence fractalNoise baseFrequency .85, 2 octaves, mocha at 9% alpha>"), linear-gradient(90deg, #ffd84a66 50%, #ffd84a00 50%), linear-gradient(#ffd84a66 50%, #ffd84a00 50%); background-size: 180px 180px, 48px 48px, 48px 48px; }
.ck-btn, .ck-iconbtn, .ck-counter, .ck-tag, .ck-check { --ck-inset: inset 0 -5px 0 #4a302824, inset 0 3px 0 #ffffffa6; background-image: linear-gradient(180deg, #ffffff80 0%, #ffffff26 46%, #ffffff00 54%, #4a302812 100%); position: relative; }
.ck-tag { --ck-inset: inset 0 -3px 0 #4a302824, inset 0 2px 0 #ffffffa6; box-shadow: var(--ck-inset), var(--shadow-sticker-sm); }
.ck-btn::before, .ck-iconbtn::before, .ck-counter::before { content: ""; position: absolute; top: 7px; left: 20px; width: 28px; height: 9px; border-radius: var(--radius-pill); background: #ffffff; opacity: .85; pointer-events: none; transform: rotate(-6deg); }
.ck-btn::after, .ck-counter::after { content: ""; position: absolute; top: 6px; left: 54px; width: 9px; height: 9px; border-radius: var(--radius-pill); background: #ffffff; opacity: .85; pointer-events: none; }
.ck-iconbtn::before { top: 9px; left: 16px; width: 18px; height: 7px; transform: rotate(-35deg); }
.ck-tag::before { content: ""; position: absolute; top: 4px; left: 8px; width: 14px; height: 5px; border-radius: var(--radius-pill); background: #ffffff; opacity: .8; pointer-events: none; }
.ck-btn { text-shadow: 0 2px 0 #ffffff8c; }
.ck-btn.is-disabled, .ck-btn:disabled { background-image: none; --ck-inset: 0 0 0 0 #0000; text-shadow: none; }
.ck-btn.is-disabled::before, .ck-btn.is-disabled::after, .ck-btn:disabled::before, .ck-btn:disabled::after { display: none; }
.ck-row { background-image: linear-gradient(180deg, #ffffff66 0%, #ffffff00 55%); box-shadow: inset 0 -4px 0 #4a30281f, var(--shadow-sticker); }
.ck-toggle { background-image: linear-gradient(180deg, #4a30281f, #4a302800 60%); }
.ck-toggle__knob { background: radial-gradient(circle at 35% 30%, #ffffff 0 35%, #f3e3d7 100%); }
.ck-meter__track { background-image: radial-gradient(circle, #ffffff24 2px, #ffffff00 2.6px); background-size: 14px 14px; }
.ck-meter__fill { background-image: repeating-linear-gradient(135deg, #ffffff66 0 9px, #ffffff00 9px 18px); background-size: 25.46px 25.46px; animation: ck-candy 1.6s linear infinite; }
@keyframes ck-candy { from { background-position: 0 0; } to { background-position: 25.46px 0; } }
.ck-segment:not(.is-empty) { background-image: radial-gradient(circle at 18% 38%, #ffffff 0 1.8px, #fff0 2.2px), radial-gradient(circle at 34% 68%, #ffd84a 0 1.8px, #fff0 2.2px), radial-gradient(circle at 52% 30%, #7fb2f0 0 1.8px, #fff0 2.2px), radial-gradient(circle at 70% 66%, #ffffff 0 1.8px, #fff0 2.2px), radial-gradient(circle at 84% 36%, #c9db5a 0 1.8px, #fff0 2.2px); }
.ck-panel, .ck-dialogue, .ck-pound, .ck-hint { background-image: url("<embedded SVG: paper grain noise, 180x180, feTurbulence fractalNoise baseFrequency .85, 2 octaves, mocha at 9% alpha>"); }
.ck-panel::after, .ck-dialogue::after { content: ""; position: absolute; inset: 12px; border: 2.5px dashed #7a544659; border-radius: calc(var(--radius-lg) - 12px); pointer-events: none; }
.ck-rimtext { text-shadow: 3px 0 0 #fff, -3px 0 0 #fff, 0 3px 0 #fff, 0 -3px 0 #fff, 2px 2px 0 #fff, -2px 2px 0 #fff, 2px -2px 0 #fff, -2px -2px 0 #fff, 0 7px 10px #7a544666; }

/* Checkbox */
.ck-check { width: 48px; height: 48px; border-radius: var(--radius-sm); background-color: var(--frosting); padding: 0; display: inline-flex; align-items: center; justify-content: center; flex: none; }
.ck-check svg { width: 30px; height: 30px; opacity: 0; transform: scale(.4); transition: transform .38s cubic-bezier(.34,1.56,.64,1), opacity .15s; }
.ck-check[aria-checked="true"] { background-color: var(--limeade); }
.ck-check[aria-checked="true"] svg { opacity: 1; transform: scale(1); }

/* Level clear card */
.ck-clear { position: relative; width: 640px; background-color: var(--frosting); text-align: center; padding: var(--space-12) var(--space-8) var(--space-8); }
.ck-clear__title { font-family: var(--font-display, "DynaPuff", system-ui, sans-serif); font-size: 96px; line-height: 92px; font-weight: 700; letter-spacing: -0.02em; color: var(--ink); margin: 0; }
.ck-clear__stars { display: flex; justify-content: center; align-items: flex-end; column-gap: var(--space-2); margin: var(--space-4) 0 var(--space-6); }
.ck-clear__stars .ck-icon { width: 92px; height: 92px; }
.ck-clear__stars .ck-icon:nth-child(2) { width: 120px; height: 120px; }
.ck-clear__stars .is-empty { filter: grayscale(1) brightness(1.15); opacity: .45; }
.ck-clear__stats { display: flex; flex-direction: column; row-gap: var(--space-3); margin: 0 auto var(--space-8); width: 440px; }
.ck-clear__stat { display: flex; align-items: center; column-gap: var(--space-3); background: var(--pure-sun); background-image: linear-gradient(180deg, #ffffff66, #ffffff00 60%); border: var(--stroke-sm) solid var(--line); border-radius: var(--radius-pill); box-shadow: var(--shadow-sticker-sm); padding: 4px var(--space-6) 4px var(--space-2); font-size: 26px; line-height: 36px; font-weight: 700; }
.ck-clear__stat .ck-icon { width: 46px; height: 46px; }
.ck-clear__stat b { margin-left: auto; font-family: var(--font-display, "DynaPuff", system-ui, sans-serif); font-size: 28px; }
.ck-clear__actions { display: flex; justify-content: center; column-gap: var(--space-6); }
.ck-confetti { position: absolute; width: 14px; height: 22px; border-radius: 4px; border: 2px solid var(--line); }
.ck-confetti.is-dot { width: 16px; height: 16px; border-radius: var(--radius-pill); }
@keyframes ck-float { 0%, 100% { transform: translateY(0) rotate(var(--r, 0deg)); } 50% { transform: translateY(-8px) rotate(calc(var(--r, 0deg) + 12deg)); } }
.ck-confetti { animation: ck-float 2.4s ease-in-out infinite; }
.ck-calm .ck-meter__fill, .ck-calm .ck-confetti { animation: none; }
@media (prefers-reduced-motion: reduce) { .ck-meter__fill, .ck-confetti { animation: none; } }
.ck-panel > .ck-panel__ribbon, .ck-dialogue > .ck-dialogue__name { position: absolute; }

.ck-poster__reward { margin: 0 auto; }

/* Icons on colored buttons and tags switch to the mocha ink set, so the icon never matches the fill (4.7:1 or more on every fill) */
/* .ck-btn .ck-icon--<name>, .ck-iconbtn .ck-icon--<name>, .ck-tag .ck-icon--<name> { background-image: url(<assets/Icons/<name>-ink.svg>); } for every icon */

/* Confetti and sprinkle pieces */
.ck-confetti.is-sprinkle { width: 7px; height: 22px; border-radius: var(--radius-pill); border-width: 1.5px; }
.ck-confetti.is-mini { width: 10px; height: 10px; border-radius: var(--radius-pill); border: none; }
.ck-confetti.is-star { width: 22px; height: 22px; border: none; border-radius: 0; clip-path: polygon(50% 0, 61% 39%, 100% 50%, 61% 61%, 50% 100%, 39% 61%, 0 50%, 39% 39%); }
.ck-confetti.is-tri { width: 18px; height: 16px; border: none; border-radius: 0; clip-path: polygon(50% 0, 100% 100%, 0 100%); }
.ck-confetti.is-ribbon { width: 26px; height: 10px; border-radius: 3px; }
```

---

## 8. Unity implementation

How to carry this system into Unity. Everything here targets **UI Toolkit** (Unity 2022 LTS or Unity 6), with notes for **uGUI and TextMeshPro** where a project uses Canvases. The HTML previews on this page are reference drawings: match them, and use the code below to build them.

### Screen scale

Every pixel value in this system is measured at **1920 x 1080**.

- UI Toolkit: in your Panel Settings asset set Scale Mode to *Scale With Screen Size*, Reference Resolution to 1920 x 1080, Screen Match Mode to *Match Width Or Height* and Match to 0.5.
- uGUI: set the same four values on the Canvas Scaler.

### Tokens as USS variables

Put this block in `Cakewalk.tokens.uss` and add that style sheet to the root of every UI Document. USS reads custom properties through `var()`, so component styles can name tokens directly.

```css
:root {
    --mocha: #4A3028;
    --cinnamon: #7A5446;
    --cocoa: #634539;
    --cream: #FFF8F1;
    --frosting: #FFFFFF;
    --parchment: #FFF1D6;
    --latte: #F3E3D7;
    --chocolate: #5C3B2E;
    --pure-sun: #FFD84A;
    --peony-bundle: #FF9AAA;
    --airplane-view: #7FB2F0;
    --limeade: #C9DB5A;
    --tomato-jam: #F0845C;
    --cherry: #E8473F;
    --brick: #B8322B;
    --berry: #CF4F86;
    --bubble-gum: #FF8EC4;
    --autumn-lavender: #C3B6F2;
    --monet-ponds: #B5BA62;
    --tropical-rain: #008471;
    --ink: var(--mocha);
    --ink-muted: var(--cocoa);
    --surface: var(--cream);
    --surface-raised: var(--frosting);
    --surface-card: var(--pure-sun);
    --surface-well: var(--latte);
    --meter-track: var(--chocolate);
    --line: var(--cinnamon);
    --rim: var(--frosting);
    --danger: var(--peony-bundle);
    --success: var(--limeade);
    --tactical: var(--airplane-view);
    --active: var(--tomato-jam);
    --ring: var(--berry);
    --reward: var(--pure-sun);
    --itchy: var(--monet-ponds);
    --player: var(--bubble-gum);
    --rare: var(--autumn-lavender);
    --surface-deep: var(--tropical-rain);
    --ink-on-deep: var(--frosting);
    --scrim: rgba(74, 48, 40, 0.45);
    --space-1: 4px;
    --space-2: 8px;
    --space-3: 12px;
    --space-4: 16px;
    --space-6: 24px;
    --space-8: 32px;
    --space-12: 48px;
    --space-16: 64px;
    --radius-sm: 12px;
    --radius-md: 24px;
    --radius-lg: 40px;
    --radius-pill: 9999px;
    --stroke-sm: 2px;
    --stroke-md: 3px;
    --stroke-lg: 4px;
    --ring-width: 4px;
    --ring-offset: 9px;
}
```

USS has no `box-shadow` and no `outline`, so the white rim, the soft shadow and the selection ring are built from elements (see Building a sticker). Keep the rim widths (3px, 5px, 6px), shadow drops (4px, 8px, 12px) and scales (1.05, 0.95, 1.15) from the token tables.

### Colors in C#

For materials, particles, world-space labels and anything outside UI Toolkit:

```csharp
using UnityEngine;

public static class CakewalkColors
{
    public static readonly Color Mocha = Hex("#4A3028");
    public static readonly Color Cinnamon = Hex("#7A5446");
    public static readonly Color Cocoa = Hex("#634539");
    public static readonly Color Cream = Hex("#FFF8F1");
    public static readonly Color Frosting = Hex("#FFFFFF");
    public static readonly Color Parchment = Hex("#FFF1D6");
    public static readonly Color Latte = Hex("#F3E3D7");
    public static readonly Color Chocolate = Hex("#5C3B2E");
    public static readonly Color PureSun = Hex("#FFD84A");
    public static readonly Color PeonyBundle = Hex("#FF9AAA");
    public static readonly Color AirplaneView = Hex("#7FB2F0");
    public static readonly Color Limeade = Hex("#C9DB5A");
    public static readonly Color TomatoJam = Hex("#F0845C");
    public static readonly Color Cherry = Hex("#E8473F");
    public static readonly Color Brick = Hex("#B8322B");
    public static readonly Color Berry = Hex("#CF4F86");
    public static readonly Color BubbleGum = Hex("#FF8EC4");
    public static readonly Color AutumnLavender = Hex("#C3B6F2");
    public static readonly Color MonetPonds = Hex("#B5BA62");
    public static readonly Color TropicalRain = Hex("#008471");
    public static readonly Color Scrim = Hex("#4A302873");

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }
}
```

### Fonts

Import the static TTFs from `fonts/` (DynaPuff SemiBold and Bold; Quicksand Medium, SemiBold and Bold). Keep their OFL license files from `licenses/` in the project.

- **UI Toolkit:** create a Font Asset from each TTF (*Assets > Create > Text > Font Asset* in Unity 6) and point styles at it with `-unity-font-definition`.
- **uGUI:** build SDF assets with *Window > TextMeshPro > Font Asset Creator*. Use a 90 point sampling size and 9 padding so outlines and underlays stay clean at `display-xl`.
- Big display text (level clear, "Wanted") takes the sticker treatment. In TextMeshPro, turn on **Outline** in `cinnamon` at about 0.15 thickness, and an **Underlay** in white with Dilate around 0.5 and Softness 0 for the die-cut rim. In UI Toolkit, use `-unity-text-outline-width` and `-unity-text-outline-color` in `cinnamon`. For the soft shadow under a title, place a second copy of the text behind it, tinted `cinnamon` at 25% and offset 0, 8px.
- Body text in Quicksand never takes an outline or a shadow.

### Building a sticker

A sticker is a container with a soft shadow and a body. The body holds the selection ring, the white die-cut rim and the face, and it is the part that lifts, squishes and sinks.

```xml
<ui:VisualElement class="ck-sticker">
    <ui:VisualElement class="ck-sticker__shadow" />
    <ui:VisualElement class="ck-sticker__body">
        <ui:VisualElement class="ck-sticker__ring" />
        <ui:VisualElement class="ck-sticker__rim" />
        <ui:Button class="ck-sticker__face ck-btn" text="Start delivery" />
    </ui:VisualElement>
</ui:VisualElement>
```

```css
.ck-sticker { position: relative; align-self: flex-start; }
.ck-sticker__body { position: relative; }

/* Soft shadow: a blurred, 9-sliced white sprite tinted cinnamon */
.ck-sticker__shadow {
    position: absolute; left: -10px; right: -10px; top: -2px; bottom: -18px;
    background-image: url("Sprites/soft-shadow-9slice.png");
    -unity-slice-left: 48; -unity-slice-right: 48; -unity-slice-top: 48; -unity-slice-bottom: 48;
    -unity-background-image-tint-color: rgba(122, 84, 70, 0.3);
}
/* White die-cut rim, 5px outside the outline */
.ck-sticker__rim {
    position: absolute; left: -5px; right: -5px; top: -5px; bottom: -5px;
    background-color: var(--rim);
    border-radius: var(--radius-pill);
}
.ck-sticker__face {
    margin: 0;
    border-width: var(--stroke-md);
    border-color: var(--line);
    border-radius: var(--radius-pill);
    background-color: var(--peony-bundle);
    color: var(--ink);
}
/* Selection ring, 9px outside the outline so it clears the rim */
.ck-sticker__ring {
    position: absolute; left: -13px; top: -13px; right: -13px; bottom: -13px;
    border-width: var(--ring-width);
    border-color: var(--ring);
    border-radius: var(--radius-pill);
    display: none;
}
.ck-sticker.is-selected .ck-sticker__ring { display: flex; }
.ck-deep .ck-sticker__ring { border-color: var(--pure-sun); }  /* on the tropical-rain ground */

.ck-btn {
    height: 76px; padding: 0 32px;
    -unity-font-definition: url("Fonts/DynaPuff-SemiBold SDF.asset");
    font-size: 30px;
}
.ck-btn--tactical { background-color: var(--airplane-view); }
.ck-btn--secondary { background-color: var(--pure-sun); }
.ck-sticker.is-disabled .ck-sticker__shadow { display: none; }
.ck-sticker.is-disabled .ck-sticker__face {
    background-color: var(--cream);
    border-color: var(--cocoa);
    color: var(--ink-muted);
}
```

The shadow sprite is `assets/Unity/soft-shadow-9slice.png`: a 128px white blur with 48px slices on every side. Import it as a Sprite with those borders set in the Sprite Editor. For cards and panels, swap `radius-pill` for `radius-lg`, `stroke-md` for `stroke-lg`, and widen the rim to 6px. USS cannot draw a dashed border, so the disabled state uses a solid `cocoa` outline in Unity.

**uGUI version:** stack three Images under one parent: the soft-shadow sprite (Image Type *Sliced*, tinted cinnamon at 30%, offset 8px down), a white 9-sliced pill for the rim, and the face pill with its cinnamon outline baked in.

**Gloss and texture in Unity.** Add two children to the face, both ignoring the pointer (`picking-mode: ignore`):

- `ck-sticker__sheen`: absolutely positioned over the top half of the face, with a white-to-clear vertical gradient sprite at 50% opacity.
- `ck-sticker__glint`: a small white pill (28 x 9px, rotated -6°) and a 9px dot near the top-left corner at 85% opacity.

For the stamina fill, tile a diagonal white-stripe sprite with `background-repeat: repeat` and scroll its `background-position-x` in C# for the moving candy stripes. Paper grain is a tiling noise sprite at 9% over panels.

### Springs

Use one damped spring for every bounce: stiffness 300, damping 15, mass 1. This manipulator gives any sticker its hover, press and selected states and runs on unscaled time, so menus still bounce while the game is paused.

```csharp
using UnityEngine;
using UnityEngine.UIElements;

public class StickerManipulator : Manipulator
{
    public float Stiffness = 300f;
    public float Damping = 15f;

    VisualElement body, shadow;
    float scale = 1f, scaleVel, scaleGoal = 1f;
    float lift, liftVel, liftGoal;   // px: -2 lifted, 0 resting, 2 pressed into the paper
    bool hovered, selected, held;
    IVisualElementScheduledItem tick;

    protected override void RegisterCallbacksOnTarget()
    {
        body = target.Q(className: "ck-sticker__body");
        shadow = target.Q(className: "ck-sticker__shadow");
        target.RegisterCallback<PointerEnterEvent>(OnEnter);
        target.RegisterCallback<PointerLeaveEvent>(OnLeave);
        target.RegisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
        target.RegisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
        target.RegisterCallback<FocusInEvent>(OnFocusIn);
        target.RegisterCallback<FocusOutEvent>(OnFocusOut);
        tick = target.schedule.Execute(Step).Every(16);
    }

    protected override void UnregisterCallbacksFromTarget()
    {
        target.UnregisterCallback<PointerEnterEvent>(OnEnter);
        target.UnregisterCallback<PointerLeaveEvent>(OnLeave);
        target.UnregisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
        target.UnregisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
        target.UnregisterCallback<FocusInEvent>(OnFocusIn);
        target.UnregisterCallback<FocusOutEvent>(OnFocusOut);
        tick?.Pause();
    }

    void OnEnter(PointerEnterEvent e) { hovered = true; Refresh(); }
    void OnLeave(PointerLeaveEvent e) { hovered = false; held = false; Refresh(); }
    void OnDown(PointerDownEvent e) { held = true; Refresh(); }
    void OnUp(PointerUpEvent e) { held = false; Refresh(); }
    void OnFocusIn(FocusInEvent e) { selected = true; target.AddToClassList("is-selected"); Refresh(); }
    void OnFocusOut(FocusOutEvent e) { selected = false; target.RemoveFromClassList("is-selected"); Refresh(); }

    void Refresh()
    {
        scaleGoal = held ? 0.95f : (hovered || selected) ? 1.05f : 1f;
        liftGoal = held ? 2f : (hovered || selected) ? -2f : 0f;
        shadow.style.opacity = held ? 0.4f : 1f;
    }

    void Step(TimerState t)
    {
        float dt = Mathf.Min(t.deltaTime / 1000f, 1f / 30f);
        Spring(ref scale, ref scaleVel, scaleGoal, dt);
        Spring(ref lift, ref liftVel, liftGoal, dt);
        var s = new Scale(new Vector3(scale, scale, 1f));
        body.style.scale = s;
        shadow.style.scale = s;
        body.style.translate = new Translate(0, lift);
    }

    void Spring(ref float x, ref float v, float goal, float dt)
    {
        v += (-Stiffness * (x - goal) - Damping * v) * dt;
        x += v * dt;
    }
}
```

Attach it with `stickerElement.AddManipulator(new StickerManipulator());`. On hover the body lifts 2px; on press it sinks 2px and the shadow fades, which reads as a soft sticker pressed flat onto the paper. For one-off tweens (panels opening, a treat counter pop) DOTween or PrimeTween with an `OutBack` ease of about 1.7 overshoot is a close match.

Where only a USS transition is practical, use:

```css
.ck-sticker__body {
    transition-property: scale, translate;
    transition-duration: 0.32s;
    transition-timing-function: ease-out-back;
}
```

### Paw cursor

Import `assets/Cursors/paw-cursor.png` and `paw-cursor-pressed.png` with Texture Type set to *Cursor*. The hotspot is (15, 16).

```csharp
Cursor.SetCursor(pawCursor, new Vector2(15, 16), CursorMode.Auto);
// on mouse down: Cursor.SetCursor(pawCursorPressed, new Vector2(15, 16), CursorMode.Auto);
```

Hide the cursor while a gamepad is the last used device and show the `ring` selection instead.

### Status effects

```csharp
using UnityEngine;
using UnityEngine.UIElements;

public static class StatusFx
{
    public static bool CalmUI;   // the Calm UI setting

    // Flea scratch: 0.35 s of ±3 px, ±1.5° shaking roughly every 3 s.
    public static IVisualElementScheduledItem Scratch(VisualElement el)
    {
        float next = Time.unscaledTime + Random.Range(2.5f, 4f), end = 0f;
        return el.schedule.Execute(() =>
        {
            float now = Time.unscaledTime;
            if (now >= next) { end = now + 0.35f; next = now + Random.Range(2.5f, 4f); }
            bool shaking = now < end && !CalmUI;
            el.style.translate = shaking
                ? new Translate(Random.Range(-3f, 3f), Random.Range(-2f, 2f))
                : new Translate(0, 0);
            el.style.rotate = new Rotate(shaking ? Random.Range(-1.5f, 1.5f) : 0f);
        }).Every(33);
    }

    // Pound pulse: toggles a class every 0.7 s; USS transitions do the easing.
    public static IVisualElementScheduledItem Pulse(VisualElement el)
    {
        return el.schedule.Execute(() =>
        {
            if (CalmUI) { el.RemoveFromClassList("is-pulse-on"); return; }
            el.ToggleInClassList("is-pulse-on");
        }).Every(700);
    }
}
```

```css
.ck-pound { transition: background-color 0.7s ease-in-out, scale 0.7s ease-in-out; background-color: var(--frosting); }
.ck-pound.is-pulse-on { background-color: var(--peony-bundle); scale: 1.04 1.04; }
```

Stop the returned scheduled item with `.Pause()` when the status ends.

### Bark effect

Import the eight `assets/Bark/bark_*.svg` files as sprites with the pivot at Center (export to PNG at 512px if you skip the Vector Graphics package). When the dog barks, pick the sprite that matches its facing on screen, spawn it at the mouth, and pool it.

```csharp
using UnityEngine;

public static class Bark
{
    // Same order as the files, clockwise from screen-right in 45° steps.
    public static readonly string[] Names =
        { "right", "down_right", "down", "down_left", "left", "up_left", "up", "up_right" };

    // screenDir: the dog's facing projected to screen space (x right, y up).
    public static int Index(Vector2 screenDir)
    {
        float clockwise = -Mathf.Atan2(screenDir.y, screenDir.x) * Mathf.Rad2Deg;
        return Mathf.RoundToInt(Mathf.Repeat(clockwise, 360f) / 45f) % 8;
    }
}
```

Get the screen direction from two points, for example `Camera.main.WorldToScreenPoint(mouth.position + dog.forward) - Camera.main.WorldToScreenPoint(mouth.position)`. Show the burst on a world-space canvas or a camera-facing SpriteRenderer at the mouth. Animate it with the spring: scale 0.6 to 1.15 and back to 1 in about 0.25 seconds, then fade out by 0.45 seconds. In Calm UI, skip the scale pop.

### Icons, logo and patterns

- Use the `*-ink.svg` icons inside colored buttons, icon buttons and tags, and the full-color icons everywhere else.
- Export the icons and wordmark to PNG at 4x (256px for icons) and import them as Sprite (2D and UI). Their soft shadows use an SVG blur filter, which the Vector Graphics package does not import, so bitmaps are the reliable route.
- Gingham and paw scatter are seamless tiles. In uGUI use an Image set to *Tiled*. In UI Toolkit use `background-repeat: repeat` with `background-size: 48px 48px` (Unity 2022.2 and later), or render the tile into a RenderTexture.
- For the torn wanted poster, 9-slice a frosting sprite with torn top and bottom edges so the jagged parts stay fixed while the middle stretches.

---

## 9. Design system file map

| Path | Contents |
| --- | --- |
| `README.md` | The brand book (section 3) |
| `unity.md` | Unity implementation (section 8) |
| `tokens.json` | Every token (section 4) |
| `design-system.json` | System index: title, asset groups and records |
| `components/bundle.css` | Reference component stylesheet with embedded fonts, icons, grain and cursors (section 7) |
| `components/<Component>/README.md` | Component guidelines (section 5) |
| `components/<Component>/preview.html` | Live reference preview (section 5) |
| `components/Cover/preview.html` | System cover art |
| `assets/Logos/` | Wordmark |
| `assets/Icons/` | 10 full-color sticker icons and 10 mocha ink icons |
| `assets/Motifs/` | Gingham tile, paw scatter tile, torn edge strip |
| `assets/Bark/` | 8 directional bark bursts and a preview sheet |
| `assets/Cursors/` | Paw cursor PNGs |
| `assets/Unity/` | Soft shadow 9-slice sprite |
| `fonts/` | DynaPuff and Quicksand static TTFs |
| `licenses/` | OFL license texts |

Components (16 including the cover): Button, IconButton, Tag, Toggle, Checkbox, StaminaMeter, CakeMeter, PoundMeter, TreatCounter, Panel, DialogueBox, HintBubble, WantedPoster, LevelClearCard, TreatLoader, Cover.

---

## 10. Open questions to reconcile

These are places where the game plan and the UI samples do not line up yet. Decide them in code and update this file.

1. **Cake integrity scale:** the game plan uses a 0 to 100 score that can knock tiers off; the CakeMeter shows five layers. One option is one layer per 20 points. The cake itself has three tiers, so a three-segment meter that drops a segment when a tier falls may fit better.
2. **Sample copy:** previews use "Maple Street", "Mrs. Pemberton", "Level 3" and "lemon cake" as placeholder copy. The game's own names are Butterhill (town), the four districts (Bakery Row, Market District, Riverside Park, Hilltop Heights), Mrs. Crumb (head baker) and Le Pawtisserie (bakery).
3. **Input prompts:** HintBubble samples show gamepad glyphs ("X Hold to scratch", "LB Brace the wagon"). The keyboard plan uses X = shake off and F = bark. Show the glyph for the player's current device and make prompt text match the bindings.
4. **Stars:** the game plan gives one to three stars from cake integrity; the LevelClearCard shows stars as sparkle icons, with unearned stars greyed at 45%. Define the integrity thresholds for one, two and three stars.
5. **Wanted level:** the PoundMeter shows three strikes (lose at three catches). The plan's wanted level also adds more and faster officers per sighting. Decide whether sightings and catches share the meter.
6. **Bark colors:** the bark bursts keep their provided black outline and yellow #ffd23f, outside the brand palette by choice.
