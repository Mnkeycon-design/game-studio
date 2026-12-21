# Manthan: game jam design doc and 4-week plan

Dec 21, 2026 · @Sarthak palvekar

## The pitch

**Manthan** is a one-thumb mobile game where you churn the Ocean of Milk with the Devas and Asuras, dive deeper on every run, and use the treasures you bring up to restore Indra’s heavenly garden.

- **Genre:** casual rhythm-arcade run (60 to 120 seconds) with a roguelite card pick, and a Gardenscapes-style restoration meta.
- **Platform:** portrait phone, one thumb, Unity 6, Android APK first.
- **Story hook:** gods and demons, normally enemies, must pull the same rope. Your job is to keep them in rhythm, so the mountain stays level.
- **Why it fits a 1-month jam:** one core mechanic, a fixed and well-known content list (the Ratnas), and art built from painted layers rather than animated characters.
- **Why it is a good idea:** the story already contains the loop (churn, danger, treasure, reward), so every game system has a reason to exist and a character to carry it.

## Concepts considered

Samudra Manthan won because it is the only option with a built-in loop, a bounded content list and a natural garden to restore.

| Concept | Story | Core mechanic | 1-month risk | Verdict |
| --- | --- | --- | --- | --- |
| Manthan | Churning of the Ocean of Milk | Two-lane rhythm tap, balance, card pick | Low: one mechanic, 13 fixed rewards | **Build this** |
| Vrindavan Blooms | Krishna’s groves and the Yamuna | Match-3 with garden restoration | High: a match-3 needs dozens of levels and boosters | Too much content |
| Sanjeevani Dash | Hanuman carries the Dronagiri hill | Endless flyer, herb pickups | Low, but little meta and a crowded genre | Safe fallback |
| Modak Merge | Ganesha and the modaks | Merge-2 board | Medium: needs an item economy to feel good | Later portfolio game |

A quick web search found no mobile rhythm-churn game with this mechanic. It did find a Jio puzzle game called Samudra, a 3D open-world title called Astra-Loka: Samudra Manthan, and a Play Store app called Manthan by Team-11 whose content I could not verify. Check the Play Store for the name “Manthan” before you present, and keep a backup title such as Amrit Churn.

## Story and content map

The Vishnu Purana tells how Sage Durvasa cursed the gods to lose their wealth, so they turned to Vishnu, who told them to churn the ocean for Amrit with the Asuras. Mount Mandara became the churning rod, the serpent Vasuki the rope, and Vishnu as Kurma the tortoise carried the mountain on his back. The poison Halahala rose first and Shiva drank it. Treasures followed, and Dhanvantari appeared last with the pot of Amrit.

The scriptures do not agree on the list: it ranges from 9 to 14 Ratnas ([Wikipedia](https://en.wikipedia.org/wiki/Samudra_Manthana)). The game uses 13 and leaves out Varuni, the goddess of wine, to keep it suitable for a workplace audience. Each Ratna is one card in the run and one piece of the garden.

| # | Ratna | What it does in a run | What it restores in the garden |
| --- | --- | --- | --- |
| 1 | Halahala | The first poison wave, a scripted tutorial moment | Neelakantha shrine |
| 2 | Kamadhenu | More Nectar from every golden note | Pasture and cow |
| 3 | Uchchaihshravas | Churn speed boost for 10 seconds | Stable |
| 4 | Airavata | Magnet pulls golden notes toward you | Elephant gate |
| 5 | Kaustubha | A rare jewel worth a large Nectar bonus | Jewelled fountain |
| 6 | Kalpavriksha | Wish: reroll your next card choice | Wish tree, the garden centrepiece |
| 7 | Parijata | Blossoms heal the poison meter | Flower beds |
| 8 | Apsaras | A short bonus round of golden notes | Music pavilion |
| 9 | Lakshmi | Doubles Nectar for a short time | Lotus pond |
| 10 | Chandra | Moonlight slows the notes | Moon gate |
| 11 | Panchajanya | A conch blast clears all poison notes | Conch bell tower |
| 12 | Dhanvantari | Restores one life | Herb garden |
| 13 | Amrit | Reached at the maximum depth, the run’s win moment | Amrit pavilion, the finale |

Sources for the story and the lists: [Samudra Manthana](https://en.wikipedia.org/wiki/Samudra_Manthana), [Kshira Sagara](https://en.wikipedia.org/wiki/Kshira_Sagara), [Amar Chitra Katha](https://www.amarchitrakatha.com/mythologies/the-ratnas-of-samudra-manthan/).

## Core gameplay loop

A run lasts 60 to 120 seconds and uses one input: tap the left (Deva) or right (Asura) lane when a note reaches the line.

- **Balance.** Alternating sides keeps the mountain level. Favouring one side tilts it, so the story’s cooperation is the skill.
- **Notes.** Golden lotus notes give Nectar. Dark-violet Halahala notes must not be tapped.
- **Timing.** Perfect, Good and Miss windows. Perfect chains raise churn power, which sets how fast you descend.
- **Escalation.** Notes speed up with depth. About every 30 seconds a Ratna card pick appears.
- **Ending.** The run ends when the poison meter or the tilt is full. Reaching maximum depth raises Amrit and wins the run.

*Diagram: The player only taps; everything else follows from the beat (one run · 7 steps, 1 decision)*

A tap on the beat feeds churn power and depth; a miss or a poison tap feeds poison and tilt until the run ends and the Nectar is banked.

## Boon cards

Every Ratna you raise during a run is offered as a blessing card, which gives each run a different shape, in the spirit of the roguelite card picks you like in Balatro.

- At each depth milestone (about every 30 seconds) the ocean raises three Ratna cards and you pick one.
- Picking a card you already hold upgrades it to level 2, then level 3, so builds like “Nectar engine” (Kamadhenu plus Lakshmi) or “safe diver” (Parijata plus Dhanvantari) emerge without extra systems.
- Cards are data, not code: one ScriptableObject per Ratna with a name, icon, effect type and three numbers. That makes adding the 13th card a 10-minute job.
- Runs that end early still pay out Nectar, so the garden always moves forward.

## Meta game: restoring the Devaloka garden

The Gardenscapes feeling comes from a single illustrated garden that visibly improves each time you spend Nectar, so it is one scene with 13 slots, not a world map.

- Start state: a faded, grey garden of Indra after Durvasa’s curse.
- Each Ratna you have raised in a run unlocks its slot. Spending Nectar restores it.
- Each slot offers two or three style choices (for example a lotus pond in blue or in pink). Choosing is the Gardenscapes pleasure, and it costs only a swapped sprite.
- Restoring slots makes the whole garden brighter, from desaturated to full colour, and adds ambient life such as birds, petals and drifting diyas.
- Completing the garden shows the Amrit pavilion and a short ending card.

Cut line: if time runs short, ship 6 slots with one style each. The presentation story still works.

## Art direction

The look is Indian miniature painting made warm and readable on a phone: Raji’s flat, ornamental, jewel-toned storytelling, with Gardenscapes’ soft shapes, bright light and clear icons. Take inspiration from the traditions, never from either game’s actual assets or characters.

- **Flat painted layers.** Each scene is 4 to 6 layers (sky, far waves, mid waves, foreground, frame) with gentle parallax. No skeletal animation is needed.
- **Ornamental frames.** UI panels use gold borders shaped like arches (jharokha) and lotus petals, with paisley corners.
- **Readable gameplay.** Notes are large, high-contrast and shaped differently: golden lotus for good, dark-violet drop for poison. A colour-blind player must be able to tell them apart by shape.
- **Garden states.** Each slot has a grey “cursed” sprite and a full-colour “restored” sprite, so restoring is a sprite swap plus a short sparkle.

| Role | Colour | Hex |
| --- | --- | --- |
| Night sea, backgrounds | Deep indigo | #2B2F77 |
| Milk ocean, highlights | Pale turquoise | #BFE8E0 |
| Warm accent, Deva side | Saffron | #F2A33A |
| Danger accent, Asura side | Vermilion | #D9472B |
| Rewards, borders | Gold | #E8B63A |
| Lotus and blessings | Lotus pink | #E78AA5 |
| Garden foliage | Leaf green | #3E8E5A |
| Poison | Dark violet | #4B1D6E |
| Panels and text | Ivory | #FFF6E2 |

**Where the art comes from in one month.**

- Generate and clean layered backgrounds with the Canva connector (image generation, background removal, and splitting an image into layers), then paint over the results in a free tool such as Krita.
- Use free fonts with Devanagari and Latin support (for example Yatra One for titles and Mukta for text) and check each licence.
- Check your company’s policy on AI-generated art before the final build. Keep a hand-redrawn pass of the key characters on the schedule in week 3 as the safe route.
- Sound: a looping tabla and bansuri track from a royalty-free library, plus a few chimes. Keep licence files in the repo.

## Mobile mockups

These five phone screens show how Manthan looks at first launch, from left to right: the title screen, the first-run gameplay, the Ratna blessing pick, the garden and the run summary.

&#91;image: Manthan mobile screens: title, gameplay, blessing pick, garden, run summary\]

The style board below collects the palette, type, buttons, meters, note shapes and scene layers behind those screens.

&#91;image: Manthan art and UI style board\]

The editable version, with each screen as its own board, is the [Manthan mobile mockups canvas](https://claude.ai/artifact/8QwLtYNWHt5DLrpsd3VSMr).

## Respectful handling of sacred figures

A company audience may include people for whom these figures are sacred, so these rules are part of the design, not an afterthought.

- Ratnas appear as blessings and treasures, never as projectiles, enemies or things you hit. Deities are never damaged or defeated.
- The Asuras are partners at the rope, not villains. The tension in the game comes from keeping both sides balanced.
- Shiva’s shield in the Halahala scene is shown as grace. Keep the depiction dignified and traditional, with no jokes.
- Avoid sacred symbols as throwaway decoration, and avoid placing deities on floors, buttons you repeatedly tap, or loading screens that you skip.
- Ask one colleague who knows the stories to review the cards and the garden before the week 2 and the final presentations.
- Add a one-line credit: “Inspired by the Samudra Manthan episode in the Puranas.”

## Tech stack, repo and connectors

**Unity setup**

- Unity 6000.3.12f1 with the 2D URP template, matching your other portfolio games. Android is the first target, iOS only if the company needs it.
- Packages: Input System (touch), TextMeshPro, 2D Sprite, plus a free tween library such as DOTween (check its licence) for juice.
- One scene, `Manthan.unity`, holding two screens, Run and Garden, switched by a small state controller. This keeps the game independent of your other games, as you want.
- Rhythm timing is driven by `AudioSettings.dspTime`, not frame time, with a latency offset in settings. Notes spawn from a BPM value, so no hand-made charts are needed.
- Content as ScriptableObjects (Ratnas, garden slots). Saves as a JSON file in `persistentDataPath`.
- Not in scope for the jam: ads, in-app purchases, online accounts. They can be added later.

**Repo workflow**

- Work only in the `Mnkeycon-design/game-studio` repo. Create the branch `game/manthan` from `origin/dev`.
- Tag each weekly demo build (`week-1` to `week-4`) so you can always return to what you showed.
- Build an APK at the end of every session and test it on a real phone, not only in the Editor.

| Tool | Used for | When |
| --- | --- | --- |
| Claude with Unity guidance, on your desktop | Writing C#, wiring scenes, running builds in your Unity project. Needs the Claude desktop app linked to your computer and access to the Unity project folder | Every session |
| GitHub repo | Branch, weekly tags, pull requests | Every session |
| Canva connector | Background and icon generation, background removal, layer splitting | Weeks 1 to 3 |
| Slides in Claude | The weekly presentation deck | End of each week |
| Google Calendar | Four 3-hour blocks and the presentation dates | Today |
| Docs | Weekly notes and feedback log | Every week |

## 4-week plan

Each week ends with a playable APK you can show. The plan assumes weeks run Monday to Sunday from 21 Dec 2026 and that you present at the end of each week, so move the demo days if yours differ.

*Diagram: Four weekly demos, each one a playable phone build (4-week roadmap · 4 phases, 4 demo gates)*

**Week 1: core churn.** In the session: set up the branch and scene, the BPM-driven note spawner, two lanes with tap windows, the balance tilt, poison meter and depth counter, then the first APK. Between sessions: a mood board of 8 reference images, a tabla loop, and a test on your phone. Present: the pitch, the mood board and the playable build.

**Week 2: cards and first art.** In the session: Ratna ScriptableObjects, the card pick screen, four cards (Kamadhenu, Airavata, Parijata, Panchajanya), the Halahala tutorial moment, the first painted ocean layers and hit feedback. Between sessions: four backgrounds and four card icons, the cultural review, and a playtest with 3 colleagues.

**Week 3: the garden.** In the session: the Garden screen with 13 slots, the Nectar economy, save and load, the run summary, the remaining cards, a 3-tap onboarding and the main menu. Between sessions: grey and restored garden art, and a hand-redrawn pass of key pieces.

**Week 4: polish and ship.** Freeze features at the start of the session. Then balance, petals and ripples, audio, haptics, settings, a performance check on a low-end phone, the trailer clip and the release APK. Between sessions: the final deck.

## The 3-hour session template

Four sessions of 3 hours is about 12 hours of building with Claude, so the sessions are for code and wiring. Art sourcing, sound, playtests and slides prep happen between sessions.

| Minutes | Block | Output |
| --- | --- | --- |
| 0 to 15 | Review last week’s feedback, confirm this week’s goal | A 3-line goal |
| 15 to 75 | Build sprint 1: the week’s main system | Feature works in the Editor |
| 75 to 135 | Build sprint 2: second system and UI | Feature works end to end |
| 135 to 165 | Build the APK, test on a phone, fix the top 3 issues | Phone-tested build |
| 165 to 180 | Tag the build, write the demo script and a 3-item feedback ask | `week-N` tag and demo notes |

**Between sessions (your time, about 1 to 2 hours):** generate and clean art, source audio, let 2 or 3 colleagues play the APK, and note what confused them.

## Risks and what to cut first

| Risk | Fallback |
| --- | --- |
| Tap timing feels off on real phones because of audio latency | A latency offset slider and a wide “Good” window; test on a phone in week 1 |
| Art takes longer than code | Garden shrinks to 6 slots with one style each; backgrounds reuse layers with a palette shift |
| Company policy does not allow AI-generated art | Hand-redrawn key pieces and simple vector shapes in the same palette |
| Only about 12 hours with Claude | Sessions are for code and wiring only; everything else happens between sessions |
| 25 Dec and 1 Jan fall in weeks 1 and 2 | Week 2 has the lightest scope |
| A depiction offends a colleague | A named reviewer checks the cards and garden before week 2 and the final demo |

**Cut in this order if you fall behind:** garden style choices, the Apsaras bonus round, Chandra, extra VFX, then garden slots down to 6. Never cut the core churn loop or the card pick.

## Decisions needed from you

- [ ] Approve Manthan as the concept, or pick Sanjeevani Dash as the fallback.
- [ ] Which weekday do you present each week? The plan assumes the end of each week.
- [ ] Android only, or iOS as well?
- [ ] Is AI-generated art allowed at your company?
- [ ] Use your existing `game-studio` clone and Unity 6000.3.12f1, and grant Claude access to that folder?
- [ ] Who is your cultural reviewer?
