# Ocean Churn

**Churn the sea. Bank the treasure. Beware the poison.**

A one-thumb, portrait reel game drawn from the Samudra Manthan, the churning of the cosmic ocean of milk. Mount Mandara rests on Kurma the tortoise, Vasuki the serpent is the rope, and every pull spins three reels for the treasures that rose from the sea. Keep churning to grow your combo, or bank your haul before the Halahala poison spills it.

- Genre: hypercasual push-your-luck reel game with a short roguelike run
- Platform: mobile, portrait (Unity 2022.3 LTS, uGUI)
- Session: 30 to 90 seconds per tide, about 8 to 10 minutes for a full run
- Playable web version: `WebPreview/index.html` (open it in a browser)

## How to play

1. Tap **CHURN!** to pull the rope and spin the three reels. Each tide gives you **10 pulls**.
2. Treasures score coins. Matching treasures multiply them: a **pair x2**, a **triple x5**, and three Amrita pots are the **jackpot x12**. Kamadhenu, the wish-granting cow, is **wild** and joins any match.
3. The churn's score goes into your **HAUL**, multiplied by your **COMBO**. Every churn with no poison grows the combo by +0.5.
   `gain = (treasure coins + boon coins) x (match mult + boon mult) x boon multipliers x combo`
4. Tap **BANK** to turn the haul into nectar. Banking resets the combo and clears the poison.
5. Each **Halahala** poison fills one slot. The **third poison before you bank spills the whole haul.**
6. Fill the tide's nectar bar before your pulls run out. If pulls run out, your haul is banked for you.
7. Clearing a tide raises one of the ocean's treasures (your collection) and lets you **choose one of three boons**. Spare pulls add bonus score.
8. Clear all **8 tides** to claim the Amrita. Best score, most tides cleared, treasures raised and jackpots are saved.

### Reel symbols

| Symbol | Coins | How often |
|---|---|---|
| Pearl | 4 | very common |
| Conch | 6 | common |
| Moon | 10 | common |
| Lotus | 14 | uncommon |
| Kaustubha Gem | 20 | uncommon |
| Airavata (white elephant) | 30 | rare |
| Kamadhenu (wild cow) | 15 | rare |
| Amrita pot | 50 | very rare |
| Halahala poison | 0, adds poison | about 1 reel in 9 |

### Tides and treasures

| Tide | Nectar target | Treasure raised |
|---|---|---|
| 1 | 200 | Chandra, the Moon |
| 2 | 400 | Kamadhenu |
| 3 | 700 | Airavata |
| 4 | 1,100 | Uchchaihshravas |
| 5 | 1,650 | Kalpavriksha |
| 6 | 2,400 | Kaustubha |
| 7 | 3,400 | Lakshmi's Lotus |
| 8 | 4,800 | Amrita |

### Boons (14)

Mandara Peak (+2 pulls), Vasuki's Coil (combo grows +0.75), Kurma's Shell (blocks the first poison each tide), Pearl Diver (+8 coins per Pearl), Conch Call (+3 Mult on pairs), Moonlight (x2 when a Moon lands), Lotus Bloom (+2 Mult per Lotus), Airavata's March (+6 Mult on triples), Kamadhenu's Gift (+4 Mult per wild cow), Dhanvantari's Pot (Amrita 2.5x as often), Wish Tree (+25% nectar on bank), Milk Tide (+15 coins every churn), Steady Churn (combo starts at x2), Kaustubha Glow (x1.5 when a Gem lands).

You hold up to 5 boons. A 6th replaces the oldest. Boons fire left to right, and each one wiggles with its bonus when it triggers.

## Mechanic mix

- **Coin Master-style reels**: one big tap target, three spinning reels, staggered stops, jackpots.
- **Push-your-luck banking**: the haul grows with a combo, but three poisons lose it. The real decision on every pull is "bank or risk it?".
- **Balatro-style scoring**: coins x mult, with boon modifiers that stack and fire in order with visible triggers.
- Light meta loop: the 8 treasures of the ocean as a collection, best score, tides cleared, jackpot count.

Name, characters, art, sounds and text are original. No content from those games is used.

## A note on the theme

The game draws on the Samudra Manthan from Hindu tradition and tries to treat it with respect. Deities are not drawn as characters or used as enemies. The treasures appear as symbols (the moon, the cow, the elephant, the lotus, the Amrita pot), Lakshmi and Dhanvantari are named only in the tide text, and the poison is the Halahala of the story. Please keep that spirit in any changes.

## How to open and run

1. Open the folder in **Unity Hub** with **Unity 2022.3 LTS** (any 2022.3.x or newer should work; Unity may offer to upgrade).
2. On first open, `Assets/OceanChurn/Editor/OceanChurnSetup.cs` runs by itself. It imports the art as sprites, creates `Assets/OceanChurn/Resources/OceanChurnAssets.asset`, builds `Assets/OceanChurn/Scenes/OceanChurn.unity` with the full UI, saves a reel and a boon card as prefabs, sets portrait player settings and the app icon, and adds the scene to the build list.
   If it didn't run (for example the art was still importing), use the menu **Ocean Churn > Build Game Scene**.
3. Open `Assets/OceanChurn/Scenes/OceanChurn.unity`, set the Game view to a portrait size such as 1080x1920, and press **Play**.
4. To build: File > Build Settings > Android or iOS > Build.

Input: the setup adds `StandaloneInputModule`, or `InputSystemUIInputModule` if the project uses only the new Input System.

## Playing it next to other games

Everything the game owns is inside `Assets/OceanChurn`: scripts in the `OceanChurn` namespace with their own assembly definitions (`OceanChurn.asmdef`, `OceanChurn.Editor.asmdef`), its own scene `OceanChurn.unity`, its own `OceanChurnAssets` resource, and its own save keys. So you can copy `Assets/OceanChurn` into any Unity project that holds other games from this repo, run **Ocean Churn > Build Game Scene**, and play it in its own scene with no clashes. The setup adds its scene to the build list without removing other games' scenes. Player settings (app name, icon, bundle id) are project-wide, so they are only set when this is the first game in the project; use **Ocean Churn > Use This Game's Player Settings** to switch.

## Project layout

```
Assets/OceanChurn/        everything the game owns (own namespace OceanChurn and assembly definitions)
  Scripts/      GameController (loop), ChurnScorer (pure scoring rules), GameData (all tuning),
                ReelView (spinning reel), BoonView, Juice (tweens, shake, particles, floating text),
                AudioManager (sfx, music, haptics), SaveData (PlayerPrefs), UIBuilder, UIRefs, GameAssets
  Editor/       OceanChurnSetup.cs (one-click scene, UI, prefabs, references, player settings)
  Art/          34 code-made sprites (PIL), 1024 app icon
  Audio/        17 synthesized sounds + a music loop with a tanpura-like drone (numpy)
  Fonts/        DejaVu Sans Bold and Serif Bold (free license included)
Marketing/      3 store screenshot mockups (1242x2688) + icon
WebPreview/     HTML5 version of the same game (index.html + assets)
```

All tuning numbers (symbol values and odds, pulls, tide targets, boons) are in `Assets/OceanChurn/Scripts/GameData.cs`.

## Test checklist

- [ ] First open builds the scene with no console errors; Play shows the title screen with the logo breathing.
- [ ] Play: the tutorial card appears once, then never again.
- [ ] CHURN: the rope slides, Mount Mandara twists, the reels spin and stop left to right with a bounce and a thunk.
- [ ] Each scoring reel pops with "+coins"; matches glow gold and the label reads "Pair of Moons", "Triple Lotus!" and so on.
- [ ] Owned boons wiggle and show their bonus when they fire; Mult shows "x2" style multipliers.
- [ ] The gain slams in, shakes the screen and adds to the haul; the combo badge pops and grows after a clean churn.
- [ ] A poison glows green, fills a poison slot and shakes the screen. A Kurma's Shell boon blocks the first one with a shell mark.
- [ ] The third poison shows the HALAHALA banner, drains the haul to 0 and resets the combo.
- [ ] BANK: nectar drops fly to the bar, the bar fills, and the BANK button shows the value it would bank.
- [ ] When the haul would fill the bar, the hint says to bank and the BANK button pulses.
- [ ] Running out of pulls banks the haul automatically; missing the target shows "The sea grew still".
- [ ] Clearing a tide shows the treasure rising with a burst; the boon pick offers 3 boons you don't own; Skip works.
- [ ] Three Amrita pots trigger the jackpot flash and count in the Treasures screen.
- [ ] Clearing tide 8 shows "The Amrita is yours!"; NEW BEST appears when the score beats the saved best.
- [ ] Treasures screen shows silhouettes for treasures not yet raised.
- [ ] Mute persists between sessions. Layout fits tall phones (19.5:9) and tablets (4:3) thanks to CanvasScaler Expand.

## What wasn't tested

- **The Unity project was never opened or compiled in Unity.** There is no Unity editor on the cloud machine that made it. The C# was read carefully and type-checked with the Mono compiler against hand-written stubs of the Unity API, which catches typos and type errors but not every Unity API detail. Expect possibly a small fix or two on first open.
- The scene, prefabs and `OceanChurnAssets.asset` don't exist in the repo; `OceanChurnSetup.cs` creates them on first open.
- Haptics use `Handheld.Vibrate()` for strong hits only; light taps need a native haptics plugin.
- The **web version** was played automatically by a scripted bot in a headless DOM (full runs, no script errors), but not looked at in a real browser by the maker. Its rules mirror the C# code.
- The store screenshots are mockups composed from the game's own sprites in the game's layout, not captures from a running build.
- Balance was checked with a 4,000-run simulation: a bot that banks at 2 poisons and picks random boons clears about 5 of 8 tides and wins about 4% of runs, so good boon picks and timing matter.

## Extension ideas

- Hold a reel (one hold per tide) for more control.
- Devas and asuras as two rope teams, alternating bonuses each pull.
- Daily seeded ocean with a shared leaderboard.
- Boon rarity tiers and a reroll of the boon offer.
- Golden reel skins and churning-rope cosmetics as the long-term meta unlock.
- Rewarded ad to shrug off one Halahala per run.
