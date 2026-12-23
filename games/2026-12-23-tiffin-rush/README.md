# Tiffin Rush

**Pitch:** a one-thumb stacking race about Mumbai's dabbawalas, the lunch-delivery workers known for getting home-cooked meals across the city on time. Lunchboxes roll up on a handcart. Flick each one onto one of three bicycles, match colours and number runs to multiply the tips, and send every bike off before its stack topples and the clock reaches 1 PM.

- Date: 2026-12-23
- Unity: 6000.3.12f1 (portrait, one thumb, built-in render pipeline, uGUI)
- Everything the game owns: `Assets/TiffinRush/` (namespace `TiffinRush`, scene `Assets/TiffinRush/Scenes/TiffinRush.unity`)
- Web version: `WebPreview/index.html` (same rules and art; serve the folder from any web server so the sound loads)

Name, characters, art, sounds and code are original. Art and audio were made with code. Fonts: Yatra One and Mukta, both under the SIL Open Font License, included.

## How to play

1. **Flick** the box in front up onto a bike. A quick flick works; drag first to see where it will land. A red path means the stack would tip.
2. **Match.** A box that shares its colour with the one below, or is one number higher or lower, adds to the multiplier. Matches in a row add more each time: +1, +2, +3.
3. **Balance.** Off-centre boxes make the stack lean, and tall stacks forgive less. Correct a lean by landing the next box on the other side. Tip over and that load pays nothing.
4. **Send.** Tap a bike to send it. Tips are **box values x multiplier**, and more if the load meets the neighbourhood's **order** on the card. The bike is gone for a few seconds, so don't send all three at once.
5. **Beat the clock.** One second is one minute on the station clock. Reach the train's tips goal before 1 PM. Bikes still loaded at the bell leave by themselves. Seconds to spare become bonus score.
6. **Chai break.** Between trains, take one of three helpers for the rest of the day.

Six trains of 45 to 50 seconds make a day, about 5 minutes. The clock waits for the first flick of each train.

**Box values:** the number plus 4. Double tiffins count twice but pull the stack harder. Golden lids count three times.

**Stamps:** meet a neighbourhood's order to earn its stamp, and more orders turn it silver, then gold. Finishing a railway line's four stamps gives a small lasting bonus.

## Mechanic mix

| Part | Where it comes from | Our twist |
|---|---|---|
| Value x multiplier, helpers that bend the rules | Card roguelikes in the vein of Balatro | The "hand" is a physical stack. Order matters, and greed makes it wobble |
| A collection that carries over | Coin Master-style sets | Twelve Mumbai neighbourhoods on the city's three suburban railway lines, earned by skill and not by spins |
| Stacking and balance | Arcade stackers | Three stacks at once, each with its own order |

It is the first game in this portfolio that runs in real time; the others are turn-based.

## Notes from the team

**Art director.** An Indian matchbox label: flat marigold, vermilion, teal and indigo, thick ink lines, halftone shade, and colours printed a touch off the line. Yatra One is modelled on the hand-painted signs of Mumbai's local railway. Each box colour also has its own mark (circle, triangle, square, diamond), so the game works without colour vision.

**The people.** Baban, Sushila and Vithal are drawn as skilled workers at their job, with natural proportions, the white kurta and topi of the trade, and their own faces and scarves. The codes on the lids nod to the colour and number marks real dabbawalas paint on tiffins to route them. The station names are real; the game isn't connected to any dabbawala association or railway.

**Technical artist.** The stack is a damped spring that bends from the carrier up, so a bad throw swings before it settles. Boxes, petals, rings and coins are pooled, with no particle systems and no custom shader. White UI pieces are tinted from one palette in `GameData.cs`.

**Senior developer.** `Rules.cs` is plain C# with a seeded random generator and no Unity calls beyond the data tables, so a day can be replayed and tested. Views only show what the rules return. All tuning is in the tables at the top of `GameData.cs`. All motion runs on `GameTime`, so a pause or a phone call freezes everything at once.

**Sound designer.** Each match rings a steel tiffin one note higher in D major pentatonic (the notes of raga Bhupali), the scale the music uses, so a good stack plays a tune that fits. The music is plucked strings over tabla-style drums and runs a little faster in the last ten seconds.

## Open and run in Unity

**On its own:** open the `2026-12-23-tiffin-rush` folder in Unity Hub with Unity 6000.3.12f1. On first import, `Assets/TiffinRush/Editor/TiffinRushSetup.cs` runs once and builds the scene, UI, prefab and `TiffinRushAssets`. Open `Assets/TiffinRush/Scenes/TiffinRush.unity` and press Play. To rebuild later: **Tiffin Rush > Build Game Scene**.

**In a shared project with other games:** copy `Assets/TiffinRush` into the project's `Assets/` folder and use **Tiffin Rush > Build Game Scene**. The scene is added to the build list without removing others. Player settings (name, icon, bundle id) are only set when the build list was empty; use **Tiffin Rush > Use This Game's Player Settings** to apply them.

Set the Game view to a portrait size such as 1080 x 1920. The mouse acts as touch in the editor.

## Files

| Path | What it is |
|---|---|
| `Scripts/Rules.cs` | All rules: boxes, stacks, leaning, orders, tips, trains, helpers |
| `Scripts/GameData.cs` | Trains, neighbourhoods, helpers, stamp levels, layout, palette |
| `Scripts/GameController.cs` | Screens and flow: title, trains, deliveries, chai break, stamp book, end |
| `Scripts/PlatformView.cs` | The flick: input, aim path, the box in hand and the next two |
| `Scripts/BikeView.cs`, `TagView.cs`, `BoxView.cs` | A bike with its stack, its order card, one lunchbox |
| `Scripts/Juice.cs` | Game clock, tweens, shake, flash, floating text, petals, coins |
| `Scripts/UIBuilder.cs`, `UIRefs.cs` | Builds the uGUI hierarchy from code (1080 x 1920 frame) |
| `Scripts/AudioManager.cs`, `SaveData.cs`, `GameAssets.cs` | Sound, PlayerPrefs (keys start with `tr_`), asset list |
| `Editor/TiffinRushSetup.cs` | One-click scene builder |
| `Art/`, `Audio/`, `Fonts/` | Code-made sprites and sounds, the two fonts with their licences |
| `Marketing/` | Icon and three store screenshots (made from the web version) |

## Test checklist

- [ ] Project opens in 6000.3.12f1 with no console errors; the setup runs and creates `TiffinRush.unity`.
- [ ] The first run shows "How to deliver lunch" once, and the clock waits for the first flick.
- [ ] A quick flick and a slow drag both land where they point. Does the flick feel fair on a phone?
- [ ] Text sits centred in its cards and buttons (font metrics are the likeliest thing to need a nudge).
- [ ] Off-centre boxes lean the stack, the level turns red near the limit, and tipping spills the load.
- [ ] Tapping a bike or its card sends it, and it comes back with a new order.
- [ ] A met order gives a stamp, and the stamp book shows it after a restart.
- [ ] Pausing, a phone call or leaving the app stops the clock.
- [ ] Losing, winning, a new best score and a finished railway line each show correctly.
- [ ] Layout fits portrait phones (16:9 to 20:9) and tablets.

## What was and wasn't tested

- **Not opened in a Unity editor.** There is none in the cloud workspace, so the project has never been imported, compiled or played in real Unity. Expect at most a small fix on first open.
- **C# scripts:** compiled with Mono and run against a small hand-written stand-in for Unity's API. The setup script built the scene, and a scripted player flicked and pressed the real buttons through more than 40 days with no errors; before every move, the boxes and tips on screen matched the rules. The layout was drawn from that scene at phone, tall-phone and tablet sizes and checked by eye.
- **Rules match in both versions:** 1,500 days from the same seeds gave identical results in C# and JavaScript, action by action.
- **Web version:** a scripted player finished more than 20 days through real pointer events, drawn in Node on a Skia canvas, with no script errors. It has not been opened in a real browser or on a phone, and nobody has listened to the sound.
- **Difficulty** was tuned with scripted players, not people. A careful one finishes about six days in ten, a casual one about one in thirty, and a clumsy one usually stops at train 2 or 3.

## Ideas to extend

- Daily train: one shared seed a day, with a leaderboard.
- More neighbourhoods and orders, a festival week with special boxes.
- New bikes and scarves to unlock with gold stamps.
- A rewarded ad to pick up one spilled load, once per day.
- An AudioMixer with separate music and effects sliders.
