# Spice Caravan

**Roll spices. Cook dishes. Cross the Silk Road.**

A one-thumb, portrait dice game. You lead a camel caravan from Chang'an to Constantinople, cooking dishes from dice rolls to feed each town. Caravan cards bought in the bazaars multiply your dishes, and bandits spin a raid wheel at you unless guard camels chase them off.

- Genre: hypercasual roguelike dice game
- Platform: mobile, portrait (Unity 2022.3 LTS, uGUI)
- Session: 30 to 90 seconds per town, about 8 to 12 minutes for a full run
- Playable web version: `WebPreview/index.html` (open it in a browser)

## How to play

1. Each cook, you roll **five spice dice** (Cardamom 1, Cumin 2, Cinnamon 3, Pepper 4, Chili 5, Saffron 6).
2. **Tap dice to hold them**, then **reroll** the rest. You get 2 rerolls per cook.
3. Tap **COOK!** The best dish your dice make is scored:
   `(dish coins + value of the scoring dice + card coins) x (dish mult + card mult) x card multipliers`
4. Reach the town's coin target before your **3 cooks** run out, or the run ends.
5. After each town: earn gold (more for unused cooks and big overkill), maybe meet **bandits** (raid wheel), then visit the **bazaar** to buy caravan cards (max 5) and guard camels (max 3).
6. Feed all 8 towns to win. Your best score, furthest town and recipe book are saved.

### Dishes

| Dish | Rule | Coins x Mult |
|---|---|---|
| Flatbread | No match: best die | 5 x 1 |
| Spiced Chai | A pair | 10 x 2 |
| Twin Kebabs | Two pairs | 20 x 2 |
| Pilaf | Three of a spice | 30 x 3 |
| Caravan Medley | Five different spices | 35 x 4 |
| Royal Biryani | Three + a pair | 40 x 4 |
| Saffron Feast | Four of a spice | 60 x 7 |
| Sultan's Banquet | Five of a spice | 100 x 12 |

### Caravan cards (14)

Clay Oven (+4 Mult), Copper Pot (+25 Coins), Pepper Trader (+12 Coins per Pepper), Saffron Guild (x2 if a Saffron scores), Twin Flutes (+8 Mult on pairs), Feast Drum (x2 on big dishes), Old Road Map (+10 Mult on Medley), Patient Cook (+3 Mult per reroll left), Last Lamp (x2 on the last cook), Oasis Well (+1 reroll), Night Market (+1 cook), Silk Purse (+4 gold per town), Chili Fire (+3 Mult per Chili), Cardamom Charm (x1.5 if all 5 dice score).

### Raid wheel

After a town there is a 30% to 72% chance of bandits (rising each town). A guard camel blocks the raid. Otherwise the wheel decides: lose half your gold, lose 3 gold, lose a card, 1 fewer cook next town, or they miss (2 of 6 segments).

## Mechanic mix

- **Balatro-style** scoring: poker-like hands (dishes) with coins x mult, and modifier cards that fire in order with visible triggers.
- **Dice roller**: hold and reroll, Yahtzee-like push-your-luck.
- **Coin Master-style** raids: a spin wheel that steals from you, with guard camels as shields.
- Light meta loop: recipe book collection (8 dishes), best score, furthest town.

Name, theme, characters, art, sounds and text are original. No content from those games is used.

## How to open and run

1. Open the folder in **Unity Hub** with **Unity 2022.3 LTS** (any 2022.3.x or newer should work; Unity may offer to upgrade).
2. On first open, `Assets/SpiceCaravan/Editor/SpiceCaravanSetup.cs` runs by itself. It imports the art as sprites, creates `Assets/SpiceCaravan/Resources/SpiceCaravanAssets.asset`, builds `Assets/SpiceCaravan/Scenes/SpiceCaravan.unity` with the full UI, saves the die and card prefabs, sets portrait player settings and the app icon, and adds the scene to the build list.
   If it didn't run (for example the art was still importing), use the menu **Spice Caravan > Build Game Scene**.
3. Open `Assets/SpiceCaravan/Scenes/SpiceCaravan.unity`, set the Game view to a portrait size such as 1080x1920, and press **Play**.
4. To build: File > Build Settings > Android or iOS > Build.

Input: the setup adds `StandaloneInputModule`, or `InputSystemUIInputModule` if the project uses only the new Input System.

## Playing it next to other games

Everything the game owns is inside `Assets/SpiceCaravan`: scripts in the `SpiceCaravan` namespace with their own assembly definitions (`SpiceCaravan.asmdef`, `SpiceCaravan.Editor.asmdef`), its own scene `SpiceCaravan.unity`, its own `SpiceCaravanAssets` resource and its own save keys. So you can copy `Assets/SpiceCaravan` into any Unity project that holds other games from this repo, run **Spice Caravan > Build Game Scene**, and play it in its own scene with no clashes. The setup adds its scene to the build list without removing other games' scenes. Player settings (app name, icon, bundle id) are project-wide, so they are only set when this is the first game in the project; use **Spice Caravan > Use This Game's Player Settings** to switch.

## Project layout

```
Assets/SpiceCaravan/        everything the game owns (own namespace and assembly definitions)
  Scripts/      GameController (loop), ScoreCalculator (pure scoring), GameData (all tuning),
                DieView, CardView, RaidWheel, Juice (tweens, shake, particles, floating text),
                AudioManager (sfx, music, haptics), SaveData (PlayerPrefs), UIBuilder, UIRefs, GameAssets
  Editor/       SpiceCaravanSetup.cs (one-click scene, UI, prefabs, references, player settings)
  Art/          45 code-made sprites (PIL), 1024 app icon
  Audio/        14 synthesized sounds + music loop (numpy)
  Fonts/        DejaVu Sans Bold and Serif Bold (free license included)
Marketing/      3 store screenshot mockups (1242x2688) + icon
WebPreview/     HTML5 version of the same game (index.html + assets)
```

All tuning numbers (targets, prices, raid odds, dish values) are in `Assets/SpiceCaravan/Scripts/GameData.cs`.

## Test checklist

- [ ] First open builds the scene with no console errors; Play shows the title screen.
- [ ] Play -> tutorial card appears once, then never again.
- [ ] Dice tumble, land with a squash, and the dish name updates. Non-scoring dice dim.
- [ ] Tap a die: it lifts with a turquoise ring and "HELD". Reroll only rolls free dice; reroll count drops.
- [ ] With 0 rerolls the Cook button pulses; tapping a die says to cook.
- [ ] Cook: each scoring die pops with "+value", cards wiggle with their bonus, the total slams in, shakes the screen, coins fly to the bar.
- [ ] First time a dish is cooked: gold flash and "New recipe" text; it shows in the Recipe Book.
- [ ] Reaching the target opens "Town is fed!" with the gold breakdown.
- [ ] Raids: with a guard camel the camel chases the bandit off and guards drop by 1. Without, the wheel spins, ticks and applies the result shown at the top pointer.
- [ ] Bazaar: buying needs gold, max 5 cards, max 3 guards; bought cards appear in the card row and tooltips open on tap.
- [ ] Losing shows the stop screen; beating the best score shows NEW BEST; Retry and Menu work.
- [ ] Mute button persists between sessions.
- [ ] Layout fits on tall phones (19.5:9) and tablets (4:3) thanks to CanvasScaler Expand.

## What wasn't tested

- **The Unity project was never opened or compiled in Unity.** There is no Unity editor in the cloud machine that made it. The C# was read carefully and type-checked with the Mono compiler against hand-written stubs of the Unity API, which catches typos and type errors but not every Unity API detail. Expect possibly a small fix or two on first open.
- The scene, prefabs and `SpiceCaravanAssets.asset` don't exist in the repo; `SpiceCaravanSetup.cs` creates them on first open.
- Haptics use `Handheld.Vibrate()` for strong hits only; light taps need a native haptics plugin.
- The **web version** was played automatically (8 full runs, scripted bot, no script errors) in a headless DOM, but not looked at in a real browser by the maker. Its scoring and flow mirror the C# code.
- Balance was checked with a quick simulation and the bot runs: a simple "hold the most common spice" bot reaches towns 4 to 8; good card picks are needed to win.

## Extension ideas

- Sell or reorder cards (order matters for x Mult cards).
- Town specialties: each town doubles one spice's value.
- Daily seeded run with a shared leaderboard.
- More dice faces (golden die, cursed die) bought in the bazaar.
- Card rarity tiers and a "reroll the bazaar" button.
- Caravan cosmetics (camel saddles) as the long-term meta unlock.
- Rewarded ad to re-spin a bad raid result.
