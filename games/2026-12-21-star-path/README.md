# Star Path

**Pitch:** a star-navigation chain game. You steer a double-hulled voyaging canoe across eight islands by reading the night sky. Drag one thumb through glowing stars to link them into constellations, and each chain sails the canoe one night closer to the next island. Long chains and same-colour runs raise your multiplier, and between islands you pick charms that change how chains score.

The game honours the spirit of Pacific wayfinding (reading stars, swells and birds) without using real sacred names, figures or chants. Island names are plain descriptions (Reef Atoll, Turtle Bay, Dawn Harbour), and all art, text, sound and code are original.

- Date: 2026-12-21
- Unity: 6000.3.12f1 (portrait, one thumb, built-in render pipeline, uGUI)
- Everything the game owns: `Assets/StarPath/` (namespace `StarPath`, scene `Assets/StarPath/Scenes/StarPath.unity`)
- Web version: `WebPreview/index.html` (same rules and art, plays in any browser)

## How to play

1. Drag one thumb across **3 to 8 touching stars** (sideways and diagonals count). Drag back to undo the last link. Let go to sail.
2. **Points x Mult = miles.**
   - Points: dim star 5, bright star 10, blazing star (with a halo) 20.
   - Mult: 1, +1 for each star after the third, +1 for each link between two stars of the same colour.
   - A **pure constellation** (4+ stars, all one colour) scores **x2**.
3. Each chain is one **night**. You get 6 nights per island. Reach the island's target miles before they run out, or you're lost at sea.
4. From the second island, **clouds** hide a few stars each night. **Fresh sky** (once per island) rerolls the whole sky without spending a night.
5. After each island, **pick 1 of 3 charms** (hold up to 5; a sixth replaces your oldest). Tap a charm to read it.
6. Reach **Dawn Harbour**, the eighth island, to finish the voyage. Spare nights at each landing add bonus score.

Each colour has its own star shape (gold 5 points, teal 4, coral 6, violet 8), so colours are readable without relying on hue alone.

## Mechanic mix

- **Chain drawing** (one-thumb drag through neighbours) as the core verb.
- **Balatro-style scoring:** Points x Mult, with x-multipliers for pure constellations and charms, and a live preview while you drag.
- **Run modifiers:** 14 charms picked between islands (for example Frigatebird: chains of 6+ get +3 Mult; Star Compass: pure constellations x3; Morning Star: last night x3; Clear Sky: fewer clouds and an extra fresh sky).
- **Push-your-luck pacing:** a fixed number of nights per island, rising targets and more clouds.
- **Meta loop:** best score, furthest island, and a **Logbook** of islands your canoe has reached.

Islands and targets: Reef Atoll 600, Palm Isle 1,000, Turtle Bay 1,600, Fire Mountain 2,400, Whale Pass 3,400, Bird Rock 4,800, Misty Peaks 7,000, Dawn Harbour 10,000.

## Open and run in Unity

**On its own:** open the `2026-12-21-star-path` folder in Unity Hub with Unity 6000.3.12f1. On first import, `Assets/StarPath/Editor/StarPathSetup.cs` runs once and builds the scene, UI, prefab and `StarPathAssets`. Open `Assets/StarPath/Scenes/StarPath.unity` and press Play. To rebuild later: **Star Path > Build Game Scene**.

**In a shared project with other games:** copy `Assets/StarPath` into the project's `Assets/` folder and use **Star Path > Build Game Scene**. The scene is added to the build list without removing others. Player settings (name, icon, bundle id) are only set when the build list was empty; use **Star Path > Use This Game's Player Settings** to apply them.

Set the Game view to a portrait size such as 1080 x 1920. Mouse drags act as touch in the editor.

**Input:** the board uses the EventSystem pointer events, so it works with the old Input Manager or the Input System package. The setup script adds `InputSystemUIInputModule` when only the Input System is active, otherwise `StandaloneInputModule`.

## Files

| Path | What it is |
|---|---|
| `Scripts/Rules.cs` | All game rules: the sky, chain checks, scoring, nights, islands, charms (no Unity drawing code) |
| `Scripts/GameData.cs` | Islands, charms, star values, palette |
| `Scripts/GameController.cs` | Screens and flow: title, voyage, chain animation, landing, charm pick, game over, logbook |
| `Scripts/StarBoard.cs` | Drag input and glowing link lines |
| `Scripts/StarView.cs` | One star cell (twinkle, pop, halo, selection ring, cloud) |
| `Scripts/CharmSlot.cs`, `CharmCard.cs` | Charm bar slot and charm-pick card |
| `Scripts/UIBuilder.cs`, `UIRefs.cs` | Builds the uGUI hierarchy from code (1080 x 1920 frame) |
| `Scripts/Juice.cs` | Tweens, screen shake, pops, floating text, particles, flash |
| `Scripts/AudioManager.cs` | Sound effects, music loop, mute, haptics hook |
| `Scripts/SaveData.cs` | PlayerPrefs (keys start with `sp_`) |
| `Editor/StarPathSetup.cs` | One-click scene builder |
| `Art/`, `Audio/` | Code-made sprites (PNG) and sounds (WAV), including the 1024 icon |
| `Marketing/` | Icon and three store screenshots (captured from the web version) |

## Test checklist

- [ ] Project opens in 6000.3.12f1 with no console errors; the setup runs and creates `StarPath.unity`.
- [ ] Title shows the logo, best score and logbook count; Set Sail starts a voyage; Logbook opens and closes.
- [ ] First voyage shows the How to sail card once.
- [ ] Dragging links neighbours only (including diagonals), can't pass clouds, stops at 8, and drag-back undoes.
- [ ] Live preview shows Points x Mult = miles and the x2 badge for pure constellations.
- [ ] Releasing with fewer than 3 stars gives a soft "link at least 3" with a small shake.
- [ ] Playing a chain: stars pop, charms that helped wiggle, starlight flies to the canoe, the canoe sails, new stars grow in.
- [ ] Landing shows Land ho, the bonus and "New in your logbook!" the first time; charm pick offers 3 cards and Skip.
- [ ] Running out of nights shows Lost at sea; reaching Dawn Harbour shows Home at Dawn; best score saves.
- [ ] Fresh sky rerolls the sky once per island; tapping a charm shows its tooltip; mute persists.
- [ ] After 6 idle seconds a soft dotted hint shows a good chain.
- [ ] Layout fits portrait phones (16:9 to 20:9) and tablets.

## What wasn't tested

- **Not opened in a Unity editor.** There is no Unity editor in the cloud workspace, so the project has never been imported, compiled or played in Unity. The C# was type-checked with the Mono compiler against hand-written stand-ins for Unity's API, so the names and types line up, but Unity itself may still flag something (expect at most a small fix on first open).
- `Packages/manifest.json` uses `com.unity.ugui` 2.0.0, the version that ships with Unity 6. Unity may adjust package versions when it opens the project.
- **Scoring matches between C# and the web version:** 400 sample chains scored the same in both, and a C# test played 30 full voyages with no errors.
- **Web version:** an automated player ran full voyages in a headless browser stand-in (jsdom with a canvas library), dragging through stars with pointer events, with no script errors. It has not been checked by a person in a real browser or on a phone yet. Sound in the web version starts after the first tap.

## Ideas to extend

- Daily sky: a fixed seed per day with a shared leaderboard.
- More charm types: wind (shift every star one column), swell (same-shape bonus), seabird (reveal a cloud).
- Unlockable canoe sails and star skins from logbook milestones.
- Rewarded ad for one extra night when lost at sea.
- A short animated landing scene for each island.
