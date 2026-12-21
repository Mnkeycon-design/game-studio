# Game ideas: match-3, connect, slot and turn-based

Dec 21, 2026 · @Sarthak palvekar

## Recommendation

Build **Manthan Match**: a match-3 where every cascade churns the ocean, with the restored garden of Indra as the long-term hook. It reuses the story, palette, art direction and mockups already made, and sits on the genre that still earns the most.

- Match-3 earned about $2.5B in H1 2026, but revenue was flat (-0.4% year on year) while downloads grew 10% ([AppMagic](https://appmagic.rocks/blog/casual-report-H12026)). Decorate-your-world match-3 like Gardenscapes and Homescapes stays in the top 10 ([Gamigion](https://www.gamigion.com/?p=34777)).
- The fastest growth is in neighbouring styles: merge games grew 74% year on year in H1 2026 ([Outlook Respawn](https://respawn.outlookindia.com/gaming/gaming-news/top-mobile-puzzle-games-ruling-the-global-grossing-charts-in-2026)) and sort puzzles grew 116% in 2025 ([AppMagic via GameDevReports](https://gamedevreports.substack.com/p/appmagic-mobile-market-landscape)). Manthan Match borrows a sorting-style collection layer to stand out.
- Puzzle games are content-hungry, so the jam build targets about 15 hand-made levels and treats more as post-jam work ([PocketGamer.biz](https://www.pocketgamer.biz/puzzle-games-rise-as-mobile-genres-compete-for-attention-in-2026/)).

If you want the most novel option instead, pick Setu Builders (idea 3). The slot-style idea (idea 6) is the riskiest, for store-policy reasons explained in its section.

## Ranking

Scores are my judgement for a four-week jam with about 3 hours of work a week.

| Idea | Genre | Look fit | Hook | Build risk | Cultural care |
| --- | --- | --- | --- | --- | --- |
| 1. Manthan Match | Match-3 + meta | Very high | Strong | Medium | Medium |
| 2. Rangoli Bloom | Match-3 | Very high | Medium | Medium | Low |
| 3. Setu Builders | Turn-based puzzle | High | Strong | Medium | Medium |
| 4. Puja Thali Triple | Triple-match sort | High | Medium | Low | Low |
| 5. Naga Link | Connect tiles | Medium | Medium | Low | Medium |
| 6. Kalpavriksha Reels | Slot-style spin | High | Medium | High | Medium |

## Idea 1: Manthan Match

Swap gems and lotuses on a board to churn the Ocean of Milk; the bigger the cascade, the higher the mountain turns and the more treasures rise.

- **Core loop:** swap two neighbouring tiles to match 3 or more. Matches fill a Churn meter, and each level asks for a goal such as clearing mist tiles or raising 3 Ratnas.
- **Special pieces:** 4 in a row makes a Mandara spinner that clears a line; 5 makes a Vasuki coil that clears a colour. Poison drops are blockers you clear by matching beside them.
- **Rewards:** each cleared level raises one of the 13 Ratnas from the sea as a collectible card.
- **Meta:** Ratnas and Nectar restore the garden of Indra, the same garden screen already mocked up.
- **Art:** the existing indigo, saffron and gold miniature-painting look; gems are painted lotus petals, shells and jewels.
- **Risk:** needs a solid cascade engine and 15 levels. Ratnas stay as blessings, never as enemies.

## Idea 2: Rangoli Bloom

Match coloured flower petals and powders to complete a festival rangoli, then decorate a courtyard for Diwali.

- **Core loop:** match 3 or more petals on a board. Each level shows a target rangoli outline that fills in as you clear colours.
- **Special pieces:** a matched diya lights up a whole row; a matched lotus recolours nearby tiles.
- **Meta:** each level paints one section of a large courtyard rangoli, and finished rangolis go into a gallery you can share.
- **Art:** very bright and symmetrical, which makes striking screenshots and store art.
- **Risk:** low cultural risk because no deity appears. The hook is weaker than a story-led game, so the courtyard reveal must feel rewarding.

## Idea 3: Setu Builders

A turn-based puzzle from the Ramayana: place stones in limited moves to build the bridge across the sea, with the squirrel and the vanara builders helping.

- **Core loop:** each level is a grid of water. You have a fixed number of turns to place stone shapes, like Tetris pieces, so they link the shore to the far bank.
- **Turn hook:** every move the tide shifts one row, so you plan two or three moves ahead.
- **Helpers:** the squirrel can fix one gap per level, and some stones float or sink, which adds variety.
- **Meta:** each finished bridge unlocks a painted panel of the story, shown as a comic-style strip.
- **Art:** calm sea blues, gold sunrise and warm stone, very readable on a phone.
- **Risk:** needs a level editor and about 20 solvable levels. This is the most original idea here and the easiest to explain in a demo.

## Idea 4: Puja Thali Triple

A triple-match sorting game: tap items from a heaped pile into a tray, and any 3 of a kind vanish, to prepare puja thalis for a temple festival.

- **Core loop:** the pile holds painted items such as diyas, marigolds, bells, coconuts and sweets. A 7-slot tray fills as you pick; 3 matching items clear, and a full tray ends the level.
- **Boosters:** shuffle the pile, undo a pick, or freeze the tray for a few seconds.
- **Meta:** finished thalis fill a festival stall and unlock new festival boards, each with its own item set.
- **Art:** chunky, shiny 3D-style objects in the same gold and jewel palette.
- **Risk:** the lowest build risk here, because levels are mostly data. It is a crowded genre, so the festival theme is the main difference.

## Idea 5: Naga Link

A connect-the-tiles game: join matching tiles with a line that bends at most twice, and watch a river serpent of light wind through the board.

- **Core loop:** pairs of matching painted tiles sit on a board. Link two with a path of at most two turns and no blocked tiles, and they clear.
- **Twist:** each clear extends the serpent across the background, so a finished board draws one full painting.
- **Meta:** collect 12 serpent paintings from regional folk-art styles.
- **Art:** folk-art patterns on tiles, with a flowing river background.
- **Risk:** low build risk and quick to learn. Naga imagery is sacred to many people, so it needs the same cultural review as the deity-based ideas.

## Idea 6: Kalpavriksha Reels

A slot-style spin game where matching reels grow the wish-fulfilling tree, with no prizes and no cash value.

- **Core loop:** spin a 3 by 3 grid of fruits, flowers and jewels, then tap each reel to stop it on the beat. Matching lines feed water, light and fruit to the tree.
- **Skill layer:** stopping reels with good timing decides the bonus, which makes it more of a rhythm game than pure chance.
- **Meta:** the tree grows through 5 stages, and each stage opens a new reel set and a new garden backdrop.
- **Art:** a glowing tree with gold coin-like fruit, in the shared palette.
- **Risk:** highest of the six. Simulated gambling-style games face extra rules: Google treats them as social casino games, which need certification to advertise, and sweepstake-style prize models are excluded ([Google Ads policy](https://support.google.com/adspolicy/answer/15132179?hl=en-AU)). The age rating also rises. For a company jam it is safe as an internal demo, but I would not ship it publicly without a policy check.

## Mobile mockups

Manthan Match, the recommended game, gets four screens from left to right: the journey map, a first-board view with a hint, a cascade combo that creates a Vasuki coil, and the level-complete screen where a Ratna rises.

&#91;image: Manthan Match screens: journey map, gameplay, cascade combo, level complete\]

The other five ideas each get their main gameplay screen: Rangoli Bloom, Setu Builders, Puja Thali Triple, Naga Link and Kalpavriksha Reels.

&#91;image: Gameplay screens for Rangoli Bloom, Setu Builders, Puja Thali Triple, Naga Link and Kalpavriksha Reels\]

These are clean vector mockups in one shared palette, so they show layout, UI and mood rather than final painted art. Tiles, boards and levels in them are examples, not final designs.

## Art pipeline

Three tools make the art, each for a different job.

| Tool | Use it for | Status |
| --- | --- | --- |
| Canva | Concept images and quick mockups | Connected and working |
| Gemini (your laptop) | Hero key art and tile sets, in your own signed-in account | Opened in the laptop browser; one Manthan Match mockup requested |
| Claude vector mockups | Screens that match the UI exactly and can be edited | Done for Manthan and Sanjeevani Dash |

AI images are good for mood and exploration, but their text and small UI details are unreliable. The plan is to use them as references and paint the final tiles, cards and UI as clean vector or hand-finished art so they stay consistent across screens.

ChatGPT is not set up yet. It needs the same one-time site approval on your laptop, and I would ask before sending it anything.

## Decisions

- [ ] Pick the jam game: Manthan Match (recommended), or another of the six.
- [ ] Keep the Hindu-story theme for the jam, or open it to other festival and folk themes such as Rangoli Bloom.
- [ ] Allow AI-generated art at your company, or limit it to reference images only.
- [ ] Approve saving Gemini images from your laptop into the project, which needs a download from the browser.
- [ ] Approve a ChatGPT session on your laptop for extra tile and card art.
- [ ] Confirm the cultural reviewer for the week 2 and final demos.
