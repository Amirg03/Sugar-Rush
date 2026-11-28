# Sugar Rush

**A portrait arcade shooter where a winged bottle of doogh takes on bouncing soda cans and sugar cubes.** Dodge across a kitchen table, collect the coins your shots knock loose, and see how long you can keep up as the pace rises.

<p align="center">
  <a href="docs/images/gameplay-kitchen.png"><img src="https://github.com/Amirg03/Sugar-Rush/raw/cc785f441c5291cf5561467a5545c6a554baea9f/docs/images/gameplay-kitchen.png" width="245" alt="Sugar Rush gameplay in a bright kitchen with the winged milk carton, bouncing soda cans, and a score of 41"></a>
  <a href="docs/images/gameplay-teahouse.png"><img src="https://github.com/Amirg03/Sugar-Rush/raw/cc785f441c5291cf5561467a5545c6a554baea9f/docs/images/gameplay-teahouse.png" width="245" alt="Sugar Rush gameplay in a Persian-style teahouse with a winged doogh bottle, soda cans, and sugar cubes"></a>
</p>
<p align="center"><em>Actual in-game screenshots showing two backgrounds and playable skins.</em></p>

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

## Design and implementation

- **Difficulty that preserves jump arcs.** Over the first three minutes, each difficulty gradually increases enemy speed and shortens spawn intervals. Gravity scales with the square of the speed factor, helping preserve the shape of the bounce while enemies traverse it faster. The bounce controller also uses the visible playfield to limit jump height. See [GameDifficulty.cs](New%20Unity%20Project%20%282%29/Assets/FatemehScripts/LevelsScripts/GameDifficulty.cs) and [Enemy_Bounce.cs](New%20Unity%20Project%20%282%29/Assets/FatemehScripts/LevelsScripts/Enemy_Bounce.cs).
- **Reusable projectiles.** Standard bullets are taken from a pool and returned on impact or expiry, reducing how often the firing loop creates new objects. Some skins have their own projectile patterns or abilities. See [Shooter.cs](New%20Unity%20Project%20%282%29/Assets/AmirScripts/Shooter.cs) and [SkinAbility.cs](New%20Unity%20Project%20%282%29/Assets/AmirScripts/SkinAbility.cs).
- **Separate score and progression.** Run scores and the spendable wallet serve different purposes: the score records how well a run went, and the wallet funds permanent unlocks. Best scores are stored locally for each difficulty. See [Coin_Counter.cs](New%20Unity%20Project%20%282%29/Assets/FatemehScripts/LevelsScripts/Coin_Counter.cs), [CosmeticInventory.cs](New%20Unity%20Project%20%282%29/Assets/UI/Scripts/CosmeticInventory.cs), and [ScoreBoard.cs](New%20Unity%20Project%20%282%29/Assets/FatemehScripts/LevelsScripts/ScoreBoard.cs).

## Run the project

1. Clone or download this repository.
2. In Unity Hub, add the **`New Unity Project (2)`** folder. The project uses **Unity 2022.3.62f3**.
3. Open [`Assets/Scenes/Menu.unity`](New%20Unity%20Project%20%282%29/Assets/Scenes/Menu.unity) and press **Play**. The menu loads [`Level_1.unity`](New%20Unity%20Project%20%282%29/Assets/Scenes/Level_1.unity).
4. For Android builds, install Unity's Android Build Support modules and use **Tools → Build Android APK** in the editor. The source also includes a [custom WebGL template](New%20Unity%20Project%20%282%29/Assets/WebGLTemplates/SugarRush).

The Unity project directory is the source for the current game. The root `Server.java` is from an earlier version. The current leaderboard runs locally and requires no server.

## Contributors

Sugar Rush was developed as a collaborative project. See the [contributor history](https://github.com/Amirg03/Sugar-Rush/graphs/contributors) for repository contributions.
