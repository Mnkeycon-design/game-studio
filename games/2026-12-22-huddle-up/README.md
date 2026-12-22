# Huddle Up

**Pitch:** a turn-based penguin puzzle. Nineteen emperor penguins stand in a blizzard, each with an egg on its feet. An arrow shows where the next gust will hit. You tap one penguin to bring it into the warm middle, and that pushes another out into the cold. Survive 12 gusts, build a warm group for a big multiplier, and hatch the special eggs into chicks for your album.

- Date: 2026-12-22
- Unity: 6000.3.12f1 (portrait, one thumb, built-in render pipeline, uGUI)
- Everything the game owns: `Assets/HuddleUp/` (namespace `HuddleUp`, scene `Assets/HuddleUp/Scenes/HuddleUp.unity`)
- Web version: `WebPreview/index.html` (same rules and art; serve the folder from any web server so the sound loads)

All names, characters, art, sounds and code are original. The art and audio were made with code.

## How to play

1. **Read the wind.** The arrow shows the side the gust comes from, and blue marks show which penguins it chills. A red mark means that egg would freeze. The next gust is shown too, so you can plan one ahead.
2. **Hold a penguin** to see what the move would do, slide to compare, and let go to choose. It hops into the middle, and the penguins in line step one place out. The warmer neighbour takes the cold spot.
3. **The gust hits:** front of the wind -2 warmth, out of the wind +1, the middle +2. A **howling** gust is -3 at the front and -1 on the second row.
4. **At 0 warmth an egg freezes.** Drop below the number to save and the winter is lost.
5. **Every gust scores** the biggest group of touching penguins with 4 or more warmth: total warmth x group size.
6. After gusts 4 and 8 the wind drops and you **pick 1 of 3 perks**.
7. Survive gust 12 and the speckled and golden eggs you saved **hatch into chicks** for the album. Then comes a harder winter.

## The choice each turn

You can rescue the coldest egg, protect the golden one, or keep the warm group together for points, and one tap rarely does all three. Always chasing the best score loses eggs, and always rescuing the coldest gives up points and rare chicks.

## Mechanic mix

- **Turn-based puzzle:** one tap a turn, everything that will happen is on screen, no hidden dice after the storm is set.
- **Balatro-style scoring:** warmth x group size x perk multipliers, with 12 perks (for example Golden Glow: x2 while a golden egg is in the warm group; Final Push: the last gust of each storm scores x3).
- **Coin Master-style collection:** 12 chicks. Speckled eggs hatch nine of them, golden eggs hatch the three rarest (Ember, Aurora, Starlight).
- **Meta loop:** winters that get harder up to winter 8, best score, and the album.

## Difficulty, checked by simulation

Share of winters survived, 250 simulated runs per row (62 for the careful player):

| Winter | Eggs to save | Howling gusts | Random taps | Always the coldest | Always the best score | Careful, plans one gust ahead |
|---|---|---|---|---|---|---|
| 1 | 12 | 1 | 60% | 100% | 88% | 100% |
| 3 | 13 | 2 | 25% | 95% | 48% | 100% |
| 5 | 14 | 3 | 2% | 66% | 17% | 92% |
| 7 | 14 | 5 | 0% | 26% | 4% | 68% |
| 8 and later | 15 | 5 | 0% | 8% | 0% | 30% |

To tune it, change `Quotas` and `Howls` in `GameData.cs` (and `winter()` in `WebPreview/logic.js`).

## Open and run in Unity

**On its own:** open the `2026-12-22-huddle-up` folder in Unity Hub with Unity 6000.3.12f1. On first import, `Assets/HuddleUp/Editor/HuddleUpSetup.cs` runs once and builds the scene, UI, prefab and `HuddleUpAssets`. Open `Assets/HuddleUp/Scenes/HuddleUp.unity` and press Play. To rebuild later: **Huddle Up > Build Game Scene**.

**In a shared project with other games:** copy `Assets/HuddleUp` into the project's `Assets/` folder and use **Huddle Up > Build Game Scene**. The scene is added to the build list without removing others. Player settings (name, icon, bundle id) are only set when the build list was empty; use **Huddle Up > Use This Game's Player Settings** to apply them.

Set the Game view to a portrait size such as 1080 x 1920. The mouse acts as touch in the editor.

**Input:** the huddle uses EventSystem pointer events, so it works with the old Input Manager or the Input System package.

## Files

| Path | What it is |
|---|---|
| `Scripts/Rules.cs` | All rules: huddle, shuffle, gusts, warmth, scoring, perks, hatching, hint (no Unity drawing code) |
| `Scripts/GameData.cs` | Winters, perks, chicks, layout numbers, palette |
| `Scripts/GameController.cs` | Screens and flow: title, turns, perk pick, end, hatching, album |
| `Scripts/HuddleBoard.cs` | Press, preview and release; warm-group glow, chill marks, arrows |
| `Scripts/PenguinView.cs` | One penguin: mood, egg, warmth, bob, shiver |
| `Scripts/SnowField.cs` | Drifting snow that follows the wind |
| `Scripts/Juice.cs` | Tweens, shake, pops, floating text, particles, gust streaks |
| `Scripts/UIBuilder.cs`, `UIRefs.cs` | Builds the uGUI hierarchy from code (1080 x 1920 frame) |
| `Scripts/AudioManager.cs`, `SaveData.cs`, `GameAssets.cs` | Sound, PlayerPrefs (keys start with `hu_`), asset list |
| `Editor/HuddleUpSetup.cs` | One-click scene builder |
| `Art/`, `Audio/`, `Fonts/` | Code-made sprites and sounds, DejaVu Sans Bold (license included) |
| `Marketing/` | Icon and three store screenshots (captured from the web version) |

## Test checklist

- [ ] Project opens in 6000.3.12f1 with no console errors; the setup runs and creates `HuddleUp.unity`.
- [ ] Title shows the logo, winter, album count and best score; sound toggles and stays off after a restart.
- [ ] The first run shows "Keep the eggs warm" once.
- [ ] Holding a penguin shows the ring, move arrows and the forecast; sliding changes it; letting go off the huddle cancels.
- [ ] The forecast matches what then happens (eggs frozen, group size, score).
- [ ] A turn plays in order: hop, gust, chill, body heat, score. A howling gust shakes the screen.
- [ ] Perk pick appears after gusts 4 and 8; tapping a perk later shows its text.
- [ ] Losing too many eggs shows Too many eggs froze; surviving shows the bonus, then hatching, then the next winter.
- [ ] New chicks show NEW and appear in the album.
- [ ] After 6 idle seconds a soft ring suggests a penguin.
- [ ] Layout fits portrait phones (16:9 to 20:9) and tablets.

## What was and wasn't tested

- **Not opened in a Unity editor.** There is none in the cloud workspace, so the project has never been imported, compiled or played in real Unity. Expect at most a small fix on first open.
- **C# scripts:** compiled with Mono and run against a small hand-written stand-in for Unity's API. The setup script built the scene, and a scripted player pressed the real buttons through 24 winters with no errors, and what was on screen matched the rules every turn. That checks the logic and layout, not Unity's own rendering, import or audio.
- **Rules match in both versions:** 300 full winters from the same seeds gave identical results in C# and JavaScript, turn by turn.
- **Web version:** a scripted player finished full winters in headless Chromium with no script errors. No person has played it on a phone yet, and nobody has listened to the sound.

## Ideas to extend

- Daily blizzard: one shared seed a day with a leaderboard.
- Album rewards: a hat or scarf for the huddle when a row is complete.
- New weather: a whiteout that hides the next gust, or a sunny break that warms one side.
- Rewarded ad to thaw one frozen egg, once per winter.
- A pick of older winters to replay for a better score.
