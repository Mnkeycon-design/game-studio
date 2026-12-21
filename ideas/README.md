# Game ideas and concepts

Pre-production material for the company game jam (one month, weekly demos). Nothing here is a Unity project; the playable games live in `games/`.

## Ideas

| # | Idea | Genre | Status | Doc |
|---|---|---|---|---|
| 1 | Manthan (rhythm tap) | Two-lane rhythm, Samudra Manthan | Designed, mocked up | [docs/manthan-design-doc-and-4-week-plan.md](docs/manthan-design-doc-and-4-week-plan.md) |
| 2 | Sanjeevani Dash | One-thumb endless flyer, Ramayana | Fallback, mocked up | [docs/sanjeevani-dash-concept.md](docs/sanjeevani-dash-concept.md) |
| 3 | Manthan Match | Match-3 with churn and garden meta | Recommended | [docs/game-ideas-match3-connect-slot-turnbased.md](docs/game-ideas-match3-connect-slot-turnbased.md) |
| 4 | Rangoli Bloom | Festival pattern match-3 | Idea, mocked up | same doc |
| 5 | Setu Builders | Turn-based bridge puzzle | Idea, mocked up | same doc |
| 6 | Puja Thali Triple | Triple-match sorting | Idea, mocked up | same doc |
| 7 | Naga Link | Connect-the-tiles | Idea, mocked up | same doc |
| 8 | Kalpavriksha Reels | Slot-style spin, no prizes | Idea, mocked up; needs a store-policy check | same doc |

Ocean Churn (`games/2026-12-20-ocean-churn`) is a separate, already-built reel game on the same story.

## Mockups (`mockups/`)

- `manthan-five-screens.png`, `manthan-style-board.png`: Manthan screens and art and UI style board.
- `sanjeevani-dash-four-screens.png`: Sanjeevani Dash screens.
- `manthan-match-four-screens.png`: Manthan Match map, gameplay, combo and level complete.
- `other-ideas-gameplay-screens.png`: gameplay screen for ideas 4 to 8.

They are vector mockups in one shared palette, so they show layout and mood, not final art. The generating code is in `mockup-sources/` (`*.dc.html` for Manthan; `sanjeevani_build.py` and `ideas_build.py` render the others with Mukta and Yatra One fonts).

## Art references

- Canva concept images for Manthan: [gameplay](https://www.canva.com/M/MAHeWnGG1GY), [garden](https://www.canva.com/M/MAHeWrsvpeY), [cards and UI](https://www.canva.com/M/MAHeWiZth7E).
- Canva concept images for Sanjeevani Dash: [gameplay](https://www.canva.com/M/MAHeW4Otfws), [title](https://www.canva.com/M/MAHeW4fZvZg), [garden](https://www.canva.com/M/MAHeWwM9XPk).
- A Manthan Match mockup was also generated in Gemini; it is not stored here.

## Rules for any game made from these ideas

- Deities and Ratnas appear as blessings, never as enemies or projectiles; Asuras are partners at the rope.
- A cultural reviewer checks the art before the week 2 and final demos.
- Check whether AI-generated art is allowed at the company before using it beyond reference.
