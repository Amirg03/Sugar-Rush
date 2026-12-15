# Sugar Rush

**A portrait arcade shooter where a winged bottle of doogh takes on bouncing soda cans and sugar cubes.** Dodge across a kitchen table, collect the coins your shots knock loose, and see how long you can keep up as the pace rises.

<p align="center">
  <a href="docs/images/gameplay-kitchen.png"><img src="https://github.com/Amirg03/Sugar-Rush/raw/cc785f441c5291cf5561467a5545c6a554baea9f/docs/images/gameplay-kitchen.png" width="200" alt="Sugar Rush gameplay in a bright kitchen with the winged milk carton, bouncing soda cans, and a score of 41"></a>
  <a href="docs/images/gameplay-teahouse.png"><img src="https://github.com/Amirg03/Sugar-Rush/raw/cc785f441c5291cf5561467a5545c6a554baea9f/docs/images/gameplay-teahouse.png" width="200" alt="Sugar Rush gameplay in a Persian-style teahouse with a winged doogh bottle, soda cans, and sugar cubes"></a>
  <a href="docs/images/gameplay-yalda.webp"><img src="docs/images/gameplay-yalda.webp" width="186" alt="Sugar Rush gameplay in a snowy Yalda Night setting with pomegranates and stained-glass windows"></a>
</p>
<p align="center"><em>A look at some of the game's backgrounds — an Iranian kitchen, a Persian teahouse, and a snowy Yalda Night.</em></p>

[Game AI experiment](#game-ai-procedural-encounters) · Utility-based enemy formations and trajectory forecasting.

## How to play

Slide left and right to line up shots and dodge enemies. Destroy soda cans and sugar cubes, then catch the coins they drop. A collision can end the run unless a shield is active. Every run starts fresh, while coins in your wallet carry over to future runs and unlock skins and backgrounds.

| Input | Control |
| --- | --- |
| Desktop | Move the mouse horizontally and hold the left mouse button to fire. |
| Touch | Press and drag horizontally to move and fire. |
| Pause | Use the on-screen pause button or press Esc in the Unity editor. |

**Easy, Medium, Hard, and Tahma** each start at a different speed and enemy spawn rate. Three pickups can change how you play:

| Pickup | Effect |
| --- | --- |
| **Mint** | Slows enemies temporarily, giving you extra time to dodge. |
| **CO₂** | Temporarily makes shots faster and sends them in three directions. |
| **Ghost** | Grants a temporary shield against collisions. |

## Game AI: Procedural encounters

The [experimental Encounter Director branch](https://github.com/Amirg03/Sugar-Rush/tree/feat/encounter-director) changes how enemies enter the playfield. The same three enemies can arrive in a staggered staircase, a two-sided pincer, or a red-can escort with two sugar cubes. The director varies authored formations by mirroring them, shifting their anchor, or leaving a slot open.

- **Utility-based selection.** The director scores eligible formations by how well they fit the current pacing phase, how recently they appeared, and how much room they leave to dodge.
- **Split-aware threat budget.** A red can breaks into two black cans, and each black can breaks into two sugar cubes. The director counts a discounted share of those future enemies when budgeting a spawn.
- **Kinematic escape-gap forecast.** The director projects bounces over five seconds and rejects a formation if it closes the last gap wide enough for the player in a time slice that previously had one. The approximation omits enemy-to-enemy collisions and player travel time.
- **Repeatable comparisons.** Seeded selection and CSV logs support comparing formation repetition, spawn rate, and estimated gap availability against the original random spawners. Replay reproduces logged arrivals. Subsequent movement depends on Unity physics and player input.

See [EncounterDirector.cs](https://github.com/Amirg03/Sugar-Rush/blob/feat/encounter-director/New%20Unity%20Project%20%282%29/Assets/AmirScripts/Encounters/EncounterDirector.cs), [EncounterLibrary.cs](https://github.com/Amirg03/Sugar-Rush/blob/feat/encounter-director/New%20Unity%20Project%20%282%29/Assets/AmirScripts/Encounters/EncounterLibrary.cs), and [ThreatForecast.cs](https://github.com/Amirg03/Sugar-Rush/blob/feat/encounter-director/New%20Unity%20Project%20%282%29/Assets/AmirScripts/Encounters/ThreatForecast.cs).

To try it, open the experimental branch in Unity and use **Tools → Sugar Rush Encounters** to switch between the director and the legacy spawners. Settings apply when the next run loads. The director is enabled by default on that branch. Unity playtesting and an Android build are pending.

## Design and implementation

- **Difficulty that preserves jump arcs.** Over the first three minutes, each difficulty gradually increases enemy speed and shortens spawn intervals. Gravity scales with the square of the speed factor, helping preserve the shape of the bounce while enemies traverse it faster. The bounce controller also uses the visible playfield to limit jump height. See [GameDifficulty.cs](New%20Unity%20Project%20%282%29/Assets/FatemehScripts/LevelsScripts/GameDifficulty.cs) and [Enemy_Bounce.cs](New%20Unity%20Project%20%282%29/Assets/FatemehScripts/LevelsScripts/Enemy_Bounce.cs).
- **Reusable projectiles.** Standard bullets are taken from a pool and returned on impact or expiry, reducing how often the firing loop creates new objects. Some skins have their own projectile patterns or abilities. See [Shooter.cs](New%20Unity%20Project%20%282%29/Assets/AmirScripts/Shooter.cs) and [SkinAbility.cs](New%20Unity%20Project%20%282%29/Assets/AmirScripts/SkinAbility.cs).
- **Separate score and progression.** Run scores and the spendable wallet serve different purposes: the score records how well a run went, and the wallet funds permanent unlocks. Best scores are stored locally for each difficulty. See [Coin_Counter.cs](New%20Unity%20Project%20%282%29/Assets/FatemehScripts/LevelsScripts/Coin_Counter.cs), [CosmeticInventory.cs](New%20Unity%20Project%20%282%29/Assets/UI/Scripts/CosmeticInventory.cs), and [ScoreBoard.cs](New%20Unity%20Project%20%282%29/Assets/FatemehScripts/LevelsScripts/ScoreBoard.cs).

## Run the project

1. Clone or download this repository.
2. In Unity Hub, add the **`New Unity Project (2)`** folder. On `compat/unity-6`, select an installed Unity 6 editor and follow the migration instructions below. The original source was authored in Unity 2022.3.62f3.
3. Open [`Assets/Scenes/Menu.unity`](New%20Unity%20Project%20%282%29/Assets/Scenes/Menu.unity) and press **Play**. The menu loads [`Level_1.unity`](New%20Unity%20Project%20%282%29/Assets/Scenes/Level_1.unity).
4. For Android builds, install Unity's Android Build Support modules and use **Tools → Build Android APK** in the editor. The source also includes a [custom WebGL template](New%20Unity%20Project%20%282%29/Assets/WebGLTemplates/SugarRush).

The Unity project directory is the source for the current game. The root `Server.java` is from an earlier version. The current leaderboard runs locally and requires no server.

## Unity 6 compatibility branch

This branch is based on the original main branch and prepares package dependencies for Unity 6.0 (6000.0) and later Unity 6 editors. Unity 6.4 (6000.4.10f1) and 6.6 (6000.6.12f1) are priority validation targets, not verified builds. Gameplay and serialized assets have not been intentionally changed.

- Unity UI 2.0 includes TextMesh Pro; the separate legacy TMP dependency has been removed. The existing TMP assets and GUIDs are retained.
- The 2D Animation, PSD Importer, SpriteShape, AI Navigation, Timeline and Test Framework dependencies are updated to Unity 6.0-compatible releases.
- The old package lock was removed so the selected editor can resolve the dependency graph on first import. Commit the regenerated lock file only after validation on the chosen baseline.
- ProjectVersion.txt intentionally retains the original editor version until a real Unity import performs the migration. Merely changing the version string is not a valid migration.

### First import and verification

1. Close Unity before changing branches. Use a clean clone/worktree for each editor version to keep imported Library caches and serialized upgrades separate.
2. Open the project folder using your installed 6000.4.10f1 or 6000.6.12f1 editor (or a recent 6000.0 LTS editor for a broad baseline). Accept the project upgrade and API updater if prompted; allow package resolution and asset import to finish.
3. Check the Console for compilation/package errors. Open Assets/Scenes/Menu.unity, enter Play Mode and start a run. Verify movement, shooting, enemy bouncing and splitting, pickups, pause, score, wallet, and skin/background selection. Check the Web build if Web Build Support is installed.
4. For broad compatibility, perform and commit the actual serialization/API migration on the oldest supported Unity 6 editor, then test newer editors in separate clean worktrees. Do not commit higher-editor serialization changes back to the shared baseline without testing the older editor. Do not merge this branch into main until validated.

Official reference: [Upgrade to Unity 6.0](https://docs.unity3d.com/6000.0/Documentation/Manual/UpgradeGuideUnity6.html).

## Contributors

Sugar Rush was developed as a collaborative project. See the [contributor history](https://github.com/Amirg03/Sugar-Rush/graphs/contributors) for repository contributions.
