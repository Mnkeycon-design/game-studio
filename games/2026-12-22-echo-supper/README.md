# Echo Supper

**Pitch:** a turn-based ricochet game about a hungry bat. Drag to aim a call and let go. A direct call only startles moths, so it has to bounce off a cave wall first, and every bounce raises the multiplier. Fill the belly before the calls run out, seven nights in a row. After each night you take one of two trait cards, and the moths get the other one.

- Date: 2026-12-22
- Unity: 6000.3.12f1 (portrait, one thumb, built-in render pipeline, uGUI)
- Everything the game owns: `Assets/EchoSupper/` (namespace `EchoSupper`, scene `Assets/EchoSupper/Scenes/EchoSupper.unity`)
- Web version: `WebPreview/index.html` (same rules and art; serve the folder from any web server so the sound loads)

Name, characters, art, sounds and code are original. Art and audio were made with code. The font is Baloo 2 (Ek Type, SIL Open Font License, included).

## How to play

1. **Aim.** Drag anywhere in the cave. The dotted part is the direct call, the mint part is the echo. The bat hears only the first two echoes, so later bounces take judgement.
2. **Let go to call.** Slide up out of the cave to cancel.
3. **Bounce first.** Moths met by the direct call are startled and climb an extra row. Moths met by an echo are eaten.
4. **Stack bounces.** A moth is worth its food times the number of bounces so far. Small moths are 2, plump ones 4, golden ones 8.
5. **Fill the belly.** Reach the night's food goal within your calls. Spare calls become bonus score. Moths climb one row after every call and slip away at the top.
6. **Take one card.** Each card has a bat side and a moth side. You get the bat side of yours, and the moths get the moth side of the other.

A night takes about 30 seconds and a full run about 4 minutes. Three more bats unlock by reaching night 3, night 5 and full moon.

## Where the ideas came from

The starting point was a page of 50 game ideas (manus.im/blog/game-ideas). Four of them fed this game:

| Idea on the page | What we took | Our twist |
|---|---|---|
| A shooter where shots only count after a bounce | The rule that a direct hit is useless | It is a sound, not a bullet. It passes through everything, one call can feed you many times, and a direct hit makes things worse |
| A swarm game where the upgrades you reject go to the enemy | Giving away what you don't pick | Every card is written with two different sides, so you choose between two pairs, not two bonuses |
| Finding your way by sound, where each pulse gives you away | Sound as a risk | Moths hear a call coming straight at them, and climb |
| Turning mirrors to aim a laser | Planning a path off surfaces | Crystals are round, so a small change of aim sends the echo somewhere new |

Real bats and moths tie it together: moths do hear bats, some do jam their calls, fuzzy scales do soak up sound and long tails do work as decoys. The cards are that arms race.

### Concepts we didn't build

- **Harbour of One Lamp:** land boats one at a time with a single lighthouse beam, choosing the order while fuel runs down. Good tension, but the waiting made it a weak turn-based game.
- **Monsoon Post:** deliver letters by changing the weather each turn. Lovely to look at, but every level would need building by hand, which is too much for a one-day game.
- **Séance Solitaire:** card runs that trigger spells. Closest to Balatro, and too close: it would have read as a copy.

## Notes from the team

**Art director.** Cut-paper cave at dusk: wine, plum, clay and apricot in layers that lighten towards the moon. Mint belongs to sound alone, so the echo can always be found. Everything the echo can hit or catch has a dark ink outline. The bat hangs upside down but turns its head the right way up, so its mood stays readable. The moon grows one phase a night and doubles as the progress bar.

**Technical artist.** `CaveRipple.shader` bends and warms the paper layers as each bounce passes, in one pass with one texture read, and the game falls back to a still picture if a device can't run it. `EchoRibbon.cs` draws the whole call, however many bounces, as one mesh and one draw call. Rings and wing dust are pooled. The aim path is traced only when the finger moves. White UI pieces are tinted from one palette in `GameData.cs`.

**Senior developer.** `Rules.cs` is plain C# with a seeded random number generator and no Unity calls beyond the data tables, so runs can be replayed and tested. Screens only play back what the rules return. Tuning lives in tables: `Goals`, `Traits`, `Bats`.

**Sound designer.** The echo is the instrument. Bounces climb A minor pentatonic one note at a time, and the music sits in the same key, so a good call plays a tune that always fits. The call is a falling chirp with its own echo. The music ducks under the big stings. Bringing in an AudioMixer is the first upgrade: volumes already go through two gains in `AudioManager.cs`.

## Open and run in Unity

**On its own:** open the `2026-12-22-echo-supper` folder in Unity Hub with Unity 6000.3.12f1. On first import, `Assets/EchoSupper/Editor/EchoSupperSetup.cs` runs once and builds the scene, UI, prefab and `EchoSupperAssets`. Open `Assets/EchoSupper/Scenes/EchoSupper.unity` and press Play. To rebuild later: **Echo Supper > Build Game Scene**.

**In a shared project with other games:** copy `Assets/EchoSupper` into the project's `Assets/` folder and use **Echo Supper > Build Game Scene**. The scene is added to the build list without removing others. Player settings (name, icon, bundle id) are only set when the build list was empty; use **Echo Supper > Use This Game's Player Settings** to apply them.

Set the Game view to a portrait size such as 1080 x 1920. The mouse acts as touch in the editor.

## Files

| Path | What it is |
|---|---|
| `Scripts/Rules.cs` | All rules: the call and its bounces, scoring, climbing, nights, cards |
| `Scripts/GameData.cs` | Goals, trait cards, bats, field layout, palette |
| `Scripts/GameController.cs` | Screens and flow: title, call playback, nights, card pick, end |
| `Scripts/CaveView.cs` | Aiming, the aim line, the call, moths and crystals |
| `Scripts/EchoRibbon.cs` | Lines, dashes and arcs as one uGUI mesh |
| `Scripts/BatView.cs`, `MothView.cs` | Moods, leaning, breathing, flutter |
| `Scripts/Juice.cs` | Tweens, shake, flash, ripples, rings, floating text, particles |
| `Scripts/UIBuilder.cs`, `UIRefs.cs` | Builds the uGUI hierarchy from code (1080 x 1920 frame) |
| `Scripts/AudioManager.cs`, `SaveData.cs`, `GameAssets.cs` | Sound, PlayerPrefs (keys start with `es_`), asset list |
| `Shaders/CaveRipple.shader` | Echo ripples on the cave wall |
| `Editor/EchoSupperSetup.cs` | One-click scene builder |
| `Art/`, `Audio/`, `Fonts/` | Code-made sprites and sounds, Baloo 2 with its license |
| `Marketing/` | Icon and three store screenshots (captured from the web version) |

## Test checklist

- [ ] Project opens in 6000.3.12f1 with no console errors; the setup runs and creates `EchoSupper.unity`.
- [ ] Title: arrows change the bat, locked bats show how to unlock them, sound stays off after a restart.
- [ ] The first run shows "How to catch supper" once.
- [ ] Dragging shows the aim line; sliding above the cave cancels.
- [ ] What the aim line promises is what gets eaten.
- [ ] Bounces ripple through the cave wall (the shader), and each plays a higher note.
- [ ] A direct hit startles the moth and it climbs two rows.
- [ ] The card screen lights your bat side and the moths' side; the taken cards show at the bottom and explain themselves when tapped.
- [ ] Losing, winning, a new best score and a new bat each show correctly.
- [ ] Layout fits portrait phones (16:9 to 20:9) and tablets.

## What was and wasn't tested

- **Not opened in a Unity editor.** There is none in the cloud workspace, so the project has never been imported, compiled or played in real Unity. Expect at most a small fix on first open. The shader is the least checked part, because nothing here can compile it.
- **C# scripts:** compiled with Mono and run against a small hand-written stand-in for Unity's API. The setup script built the scene, and a scripted player pressed the real buttons through 24 runs with no errors; before every call, the moths, meter and score on screen matched the rules. The layout was drawn from that scene and checked by eye.
- **Rules match in both versions:** 1,500 full runs from the same seeds gave identical results in C# and JavaScript, call by call.
- **Web version:** a scripted player finished full runs with all four bats in headless Chromium with no script errors. No person has played it on a phone yet, and nobody has listened to the sound.
- **Difficulty** was tuned with scripted players, not people. One that aims using only what the bat can hear finishes roughly a quarter to two fifths of runs, depending on the bat; one that calls at random almost never does.

## Ideas to extend

- Daily cave: one shared seed a day, with a leaderboard.
- More two-sided cards, so no run ever deals the whole deck.
- Cave shapes: slanted walls, a stalactite that swings, a second chamber.
- A rewarded ad for one extra call, once per run.
- An AudioMixer with separate music and effects sliders.
