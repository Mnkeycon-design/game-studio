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

Every game lives in its own folder, `games/YYYY-MM-DD-<name>/`, and nothing outside that folder changes when a game is added, so game branches don't conflict with each other.

Each game folder is a complete Unity project and holds:

- `game.json`: date, name, pitch, scene and namespace (the portfolio index is built from these).
- `README.md`: how to play, how to open it, and what was tested.
- `Assets/<GameName>/`: all of the game's code, art, sound and its own scene, in its own namespace and assembly definitions. You can open the folder as its own project, or copy `Assets/<GameName>/` into one shared Unity project next to other games and play each one in its own scene.
- `WebPreview/index.html`: a playable HTML5 version.

To list every game as a table, run `python3 tools/list_games.py` from the repository root.
