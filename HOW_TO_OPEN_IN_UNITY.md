# How to open the games in Unity

Follow the steps in order. Each step is one action.

> **Not tried in Unity yet.** None of these games has been opened in a real Unity editor. The steps come from each game's own setup code and from Unity's documentation. If something doesn't match what you see, go to [If something goes wrong](#if-something-goes-wrong).

**You need:** Unity Hub, Unity **6000.3.12f1**, and this repository on your computer.

1. [Get the code](#part-1-get-the-code)
2. Pick one way to open it:
   - [Way A: several games in one project](#way-a-several-games-in-one-project) (best for trying them all)
   - [Way B: one game as its own project](#way-b-one-game-as-its-own-project)
3. [Play and switch games](#part-3-play-and-switch-games)

## The names you need

| Game | Folder in `games/` | Game folder to copy | Menu in Unity | Scene |
|---|---|---|---|---|
| Spice Caravan | `2026-12-19-spice-caravan` | `Assets/SpiceCaravan` | **Spice Caravan** | `Assets/SpiceCaravan/Scenes/SpiceCaravan.unity` |
| Ocean Churn | `2026-12-20-ocean-churn` | `Assets/OceanChurn` | **Ocean Churn** | `Assets/OceanChurn/Scenes/OceanChurn.unity` |
| Star Path | `2026-12-21-star-path` | `Assets/StarPath` | **Star Path** | `Assets/StarPath/Scenes/StarPath.unity` |
| Huddle Up | `2026-12-22-huddle-up` | `Assets/HuddleUp` | **Huddle Up** | `Assets/HuddleUp/Scenes/HuddleUp.unity` |

Each game's menu has the same two items: **Build Game Scene** and **Use This Game's Player Settings**.

The scene files are not in the repository. Each game builds its own scene the first time Unity imports it.

**Where each game is (December 22, 2026):**

- On `dev` now: Spice Caravan and Ocean Churn.
- On `dev` after pull request #5 is merged: Star Path. The same pull request also fixes the package lists of Spice Caravan and Ocean Churn.
- On `dev` after pull request #6 is merged: Huddle Up.

## Part 1: Get the code

### With GitHub Desktop

1. Open GitHub Desktop and choose this repository. If it isn't there, [clone it](https://docs.github.com/en/desktop/adding-and-cloning-repositories/cloning-and-forking-repositories-from-github-desktop) first.
2. Click **Current Branch**.
3. Click **dev**.
4. Click **Fetch origin**.
5. If the button changes to **Pull origin**, click it.
6. Open the repository's `games` folder in Finder and check that the game you want is there.

To try Star Path or Huddle Up before its pull request is merged: click **Current Branch**, click **Pull Requests**, then click that pull request.

### With Terminal

1. Go to your copy of the repository: `cd path/to/game-studio`. If you don't have one, copy the address from the green **Code** button on GitHub and run `git clone` with it first.
2. Get the latest: `git fetch origin`
3. Switch to `dev`: `git switch dev`
4. Update it: `git pull`
5. Check which games you have: `ls games`

To try a game before its pull request is merged, use its branch in step 3:

- Star Path (#5): `git switch claude/project-thread-fxwbmq`
- Huddle Up (#6): `git switch claude/huddle-up-uxnkf9`

### Get the right Unity version

1. Open Unity Hub.
2. Click **Installs**.
3. If **6000.3.12f1** is listed, go to Part 2.
4. If not, click **Install Editor**.
5. Open the **Archive** tab.
6. Search for `6000.3.12f1`.
7. Click **Install** beside it, then **Install** again on the modules window.

## Part 2: Open the games

### Way A: several games in one project

These steps use a project called `MyProject`. Use your own project's name if it's different.

Add **one game at a time**. An error in one game stops Unity from playing any of them, so this shows you which game caused it.

1. In Unity Hub, click **Projects**.
2. Check that the **Editor version** beside `MyProject` is 6000.3.12f1.
3. Click `MyProject` to open it, and wait until it finishes loading.
4. Save the scene you have open with **File > Save Scene**. A game's setup replaces the open scene with its own.
5. In Finder, open the game's folder, for example `game-studio/games/2026-12-20-ocean-churn/Assets`.
6. Copy the game folder inside it, for example `OceanChurn`. Copy only this folder, not `Packages` or `ProjectSettings`.
7. Paste it into `MyProject/Assets`. You should now have `MyProject/Assets/OceanChurn`.
8. Click back into Unity and wait for the import to finish. The game's setup should run by itself and build the scene.
9. Open the Console with **Window > General > Console**.
10. Look for a line like `Ocean Churn: scene built at Assets/OceanChurn/Scenes/OceanChurn.unity. Press Play!`
11. If that line isn't there and there are no red errors, click the game's menu at the top of Unity, then **Build Game Scene**.
12. Play this game once ([Part 3](#part-3-play-and-switch-games)).
13. Repeat steps 4 to 12 for the next game.

The app name, icon and portrait setting belong to the whole project, so only one game can use them at a time. To choose which, click that game's menu, then **Use This Game's Player Settings**. You don't need this to press Play.

### Way B: one game as its own project

1. In Finder, copy the whole game folder, for example `game-studio/games/2026-12-20-ocean-churn`, to the place where you keep your Unity projects. Working on a copy keeps Unity's generated files out of the repository and leaves you a backup.
2. **Only for Spice Caravan and Ocean Churn, and only if #5 isn't merged yet:** fix the package list in your copy, as shown in [The vibration package](#the-vibration-package).
3. In Unity Hub, click **Projects**.
4. Click **Add**.
5. Click **Add project from disk**.
6. Select your copy of the game folder. It's the one that has `Assets`, `Packages` and `ProjectSettings` inside.
7. Check the **Editor version** beside the project:
   - **Star Path and Huddle Up** say 6000.3.12f1. Click the project to open it.
   - **Spice Caravan and Ocean Churn** say 2022.3.50f1. Click that version number, choose 6000.3.12f1, click **Open with 6000.3.12f1**, then **Change version**. If Unity also shows **Opening Project in Non-Matching Editor Installation**, click **Continue**.
8. Wait for the import to finish. The first time can take several minutes. The game's setup should run by itself and build the scene.
9. Open the Console with **Window > General > Console**.
10. Look for a line like `Ocean Churn: scene built at Assets/OceanChurn/Scenes/OceanChurn.unity. Press Play!`
11. If that line isn't there and there are no red errors, click the game's menu at the top of Unity, then **Build Game Scene**.

## Part 3: Play and switch games

### Play

1. In the **Project** window, open the game's `Scenes` folder, for example `Assets/OceanChurn/Scenes`.
2. Double-click the scene, for example `OceanChurn`.
3. Click the **Game** tab.
4. Open the size menu at the top of the Game view. It says **Free Aspect** at first.
5. Click **+** at the bottom of that menu.
6. Set **Type** to **Fixed Resolution**, width to `1080` and height to `1920`, then click **OK**. You only do this once.
7. Press the **Play** button at the top of Unity.
8. Use the mouse as your thumb: click to tap, hold and move to drag.
9. Press **Play** again to stop.

### Switch to another game

1. Press **Play** to stop the game that's running.
2. In the **Project** window, open the other game's `Scenes` folder.
3. Double-click its scene.
4. Press **Play**.

Each game keeps its own scores, so switching doesn't reset anything.

## If something goes wrong

### The scene is missing

1. Look at the Console. If there are red errors, go to [Red errors in the Console](#red-errors-in-the-console).
2. If there are none, click the game's menu, then **Build Game Scene**.
3. Open the scene from the game's `Scenes` folder.

**Build Game Scene** makes the scene again from the start, so it overwrites anything you changed in that scene by hand.

### The game's menu is missing

1. Check that the game folder is directly inside `Assets`, for example `Assets/OceanChurn/Editor/OceanChurnSetup.cs`, and not one folder deeper.
2. Look at the Console. The menu only appears when the code has no red errors.

### Unity asks to upgrade or change the version

This is expected for Spice Caravan and Ocean Churn, which are saved as Unity 2022.3.50f1. Check that you're working on a copy, then click **Change version** or **Continue**.

Star Path, Huddle Up and `MyProject` should not ask. If they do, check that you picked 6000.3.12f1.

### Unity asks to enter Safe Mode

This means there are red errors in the code. Click **Enter Safe Mode**, then follow [Red errors in the Console](#red-errors-in-the-console).

### The vibration package

Until #5 is merged, the package lists of Spice Caravan and Ocean Churn name `com.unity.modules.vibration`. Unity 6.3 doesn't include that package, so opening either game as its own project will probably show a package error. Way A isn't affected, because you don't copy the package list.

1. In your copy of the game, open `Packages/manifest.json` in a text editor.
2. Delete the line `"com.unity.modules.vibration": "1.0.0"`.
3. Delete the comma at the end of the line above it, so the end of the file looks like this:

```json
    "com.unity.modules.ui": "1.0.0",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```

4. Save the file and open the project again.

### The game shows but taps do nothing, or errors mention Input

1. Open **Edit > Project Settings > Player > Other Settings**.
2. Find **Active Input Handling**.
3. In Way B, choose **Input Manager (Old)**. In Way A, leave it as it is, because your project may need it.
4. If you changed it, let Unity restart.
5. Click the game's menu, then **Build Game Scene**, so the scene uses the right input.
6. If it still doesn't work, send Claude the errors as described below.

### Red errors in the Console

Yellow warnings are fine to ignore. Spice Caravan and Ocean Churn may show some about older Unity commands. Red errors are the ones that matter.

1. Click the **first** red error in the Console. Later ones are often caused by it.
2. Take a screenshot of the Unity window with the full error text showing at the bottom of the Console.
3. Send Claude:
   - the screenshot, or the error text
   - the name of the game
   - whether you used Way A or Way B
   - your Unity version, from Unity Hub
4. If Claude asks for the full log, open the Console's **⋮** menu and click **Open Editor Log**. On a Mac the file is `~/Library/Logs/Unity/Editor.log`. Look through it before you share it, because it can contain your name and folder names.

To keep playing the other games in Way A meanwhile, stop Unity, move the broken game's folder and its `.meta` file (for example `OceanChurn` and `OceanChurn.meta`) out of `Assets`, then open Unity again.

## What was checked, and what wasn't

**Checked in the games' code:** every folder, scene and menu name above, the Console message, and that setup runs by itself only when the scene doesn't exist yet.

**Checked in the official documentation:**

- [Add a project and change its Editor version](https://docs.unity.com/en-us/hub/project-manage)
- [Install an Editor version from the archive](https://docs.unity.com/en-us/hub/add-editor)
- [Upgrade a project](https://docs.unity.com/en-us/engine/6000.3/manual/upgrade-guides/upgrade-project)
- [Safe Mode](https://docs.unity3d.com/6000.3/Documentation/Manual/SafeMode.html)
- [Copy files into Assets](https://docs.unity.com/en-us/engine/6000.3/manual/assets-and-media/import-assets/importing-assets)
- [Open and save scenes](https://docs.unity3d.com/6000.3/Documentation/Manual/scenes-working-with.html)
- [The Console](https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/editor-windows-views-reference/console-window/console) and [log files](https://docs.unity.com/en-us/engine/6000.3/manual/get-started/project-configuration/log-files)
- [Active Input Handling](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.19/manual/Installation.html)
- [Switch branches](https://docs.github.com/en/desktop/making-changes-in-a-branch/managing-branches-in-github-desktop) and [fetch and pull](https://docs.github.com/en/desktop/working-with-your-remote-repository-on-github-or-github-enterprise/syncing-your-branch-in-github-desktop) in GitHub Desktop

**Not checked:**

- Any of these steps in a real Unity editor, including whether the games compile and whether setup runs by itself.
- The exact words Unity shows for the vibration package error.
- The **+** button in the Game view's size menu. It comes from a [Unity Learn tutorial](https://learn.unity.com/tutorial/set-up-your-project), because the 6000.3 manual page doesn't describe it.
- Which **Active Input Handling** setting Unity picks for a game opened as its own project.

This guide covers playing in the editor. For phone builds, see each game's `README.md`. In Unity 6 the menu is **File > Build Profiles**, where the Spice Caravan and Ocean Churn READMEs say Build Settings.
