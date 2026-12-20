# Game Studio

A home for games built with Claude, using a shared development branch and separate branches per game.

## Branch workflow

- `main` is the stable, release-ready branch.
- `dev` is the shared integration branch.
- Create a branch such as `game/my-game` from `dev` for each game. When it is ready, open a pull request back to `dev`; promote tested changes from `dev` to `main` when ready to release.

## Connect Claude

- **Claude Code:** Clone this repository, check out `dev` or a game branch, then open the cloned folder in Claude Code. Authenticate Git using your normal GitHub credentials before pushing changes.
- **Claude.ai:** In Claude's settings, open **Integrations** (or **Connectors**), connect GitHub, authorize access to this private repository, and select it for the project.

Never paste GitHub passwords or access tokens into a Claude prompt.

## Games

| Date | Game | Pitch | Folder |
|---|---|---|---|
| 2026-12-19 | Spice Caravan | Silk Road dice game: hold and reroll five spice dice to cook dishes, multiply them with caravan cards, and survive bandit raid wheels. | [games/2026-12-19-spice-caravan](games/2026-12-19-spice-caravan) |
| 2026-12-20 | Ocean Churn | Samudra Manthan reel game: pull the serpent rope to spin three reels of ocean treasures, build a combo, and bank your haul before a third Halahala poison spills it. | [games/2026-12-20-ocean-churn](games/2026-12-20-ocean-churn) |
