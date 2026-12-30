# ![Impossible Odds Logo][Logo] C# Toolkit - Arena Demo

The Arena Demo is a small top-down arena shooter that ships with the toolkit as its sample. You steer a hover tank around a walled arena, waves of enemies attack, and between waves you pick one of three upgrades. The game is there to show the toolkit at work: its configuration is JSON, its saved data is XML, its screens are a state machine, its gameplay runs on runnables and every service reaches its users through dependency injection.

![Arena Demo][GameplayImg]

The demo uses the [core utilities][CoreUtilities], [dependency injection][DependencyInjection], [runnables][Runnables], [state machines][StateMachines], [JSON][Json] and [XML][Xml] features. Http, Photon WebRPC and Addressables aren't part of it; their own pages have examples.

## Running the Demo

Open the `ArenaDemo` scene in the toolkit's `Samples/ArenaDemo` folder and enter Play Mode. When the toolkit is installed through the Package Manager, the folder is under _Packages > Impossible Odds - C# Toolkit_.

The demo has no setup of its own:

* It works with the Built-in render pipeline, URP and HDRP. Its materials use the Standard shader and are swapped for the pipeline's default shader when the project uses URP or HDRP. See `PipelineMaterialAdapter`.
* It works with both the Input Manager and the Input System package, whichever the project's _Active Input Handling_ uses. See [Input](#input) below.
* Its scripts are in their own assembly, `ImpossibleOdds.Toolkit.Samples.ArenaDemo`, which references only the toolkit modules it uses.
* It uses no global dependency scope installers or `RuntimeInitializeOnLoadMethod` hooks, so importing it doesn't change how your own game starts.

## Controls

| Action | Keys |
|---|---|
| Move | WASD or the arrow keys |
| Aim | Mouse |
| Fire | Left mouse button or Space |
| Pause, back | Esc |
| Pick an upgrade | 1, 2, 3, or click a card |
| Continue | Enter |
| Under the Hood overlay | F1 |
| Reload the configuration | F5 |

## Under the Hood

Press F1 at any time, also while playing, to open the Under the Hood overlay. It shows the toolkit features behind the game, live:

* **Config (JSON)**: the active game configuration, written back to JSON. _Export_ writes it to an override file you can edit.
* **Saved data (XML)**: the settings and high score files as they are on disk.
* **State machines**: the current state of the game flow and of every enemy, with the last transitions of the game flow.
* **Runnables**: the runners and how many runnables each one updates.
* **Dependencies**: the bindings of the scene's container and of the container of the current run, each with the place in the code where it was registered. _Injection Recorder_ opens the [injection recorder][InjectionRecorder] in the editor.

![Under the Hood][UnderTheHoodImg]

## Changing the Game

All game values come from `Config/game-config.json`: the player, the difficulty levels, the enemies and their behaviour, the waves and the upgrades. Edit it while the game runs and press F5 to reload it. A configuration with an error is shown on screen, and the previous one stays active.

In a build, the built-in configuration can't be edited. Use _Export_ in the Config tab of the overlay to write it to an override file next to the saved data, edit that file and press F5. While the override file exists, it's used instead of the built-in configuration.

The demo saves its settings and high scores as XML in an `ArenaDemo` folder in [`Application.persistentDataPath`][PersistentDataPath]. A damaged file is set aside and replaced by defaults.

## Where Each Feature Is Used

The scripts are in `Samples/ArenaDemo/Scripts`, and their comments link the relevant documentation. A good place to start is `Bootstrap/ArenaInstaller.cs`, where every service is bound.

### Dependency Injection

| Feature | Where |
|---|---|
| Scene scope and installer | `ArenaInstaller` binds every service of the scene. |
| Binding by interface | `RegisterWithInterfaces` for the configuration, settings and high score services. |
| Generator bindings | `ConfigHotReload`, a new instance for each injection. |
| Composite containers | `GameplayScope` stacks a container for a single run on top of the scene's container, and disposes it when the run ends. |
| Injecting plain C# objects | `GameFlow` creates and injects its states with `DependencyInjector.CreateAndInject`, `EnemyDirector` its enemy brains. |
| Injecting pooled objects | `ComponentPool` injects each pooled prefab instance once, when it's created, with the `Inject` extension method on its GameObject. |
| Injection Recorder | The _Injection Recorder_ button in the Dependencies tab of the overlay. |

### Input

The tank depends on `IPlayerInput`, the screens on `IGameCommands`. `ArenaInstaller` binds one object for both: `InputManagerControls` or `InputSystemControls`, depending on what the project uses. Nothing else in the demo knows which input system reads the keys. To add other controls, implement these interfaces and bind your class instead.

The demo's assembly references the Input System package only when it's installed, through a version define, so the demo also compiles without it.

### Runnables

| Feature | Where |
|---|---|
| `IRunnable` | `WaveSpawner`, `Weapon`, `ProjectileSystem`, `ScoreService` and the enemy brains: plain C# objects that update without a `MonoBehaviour`. |
| `ILateRunnable` | `CameraFollow` follows the tank after it moved. |
| A custom `Runner` | `GameplayRunner` updates everything of a run. Pausing the game stops this one runner, while the menus and the overlay keep running on the scene runner. |

### State Machines

| Feature | Where |
|---|---|
| `StateMachine<TStateKey>` with transitions | `GameFlow`: the screens of the game, from the main menu to entering a high score. Some transitions trigger themselves, e.g. when the player dies, others on a button press. |
| Many small state machines | `EnemyBrain`: every enemy has one, with states in `EnemyStates`. |
| The non-generic `IStateMachine` | The State machines tab of the overlay lists all of them without knowing their key types. |

### JSON

| Feature | Where |
|---|---|
| `JsonObject`, `JsonField` and `JsonRequired` | `GameConfig` and its parts. A missing required value gives a clear error. |
| Type information with a readable key | `EnemyBehaviourConfig` and `UpgradeConfig`: the `"type"` value picks the subclass. |
| `JsonArray` and `JsonIndex` | `WaveDefinition`: compact spawn rows like `["chaser", 6, 0.4]`. |
| `JsonEnumString` | `Difficulty` and `PlayerStat`. |
| `OnJsonDeserialized` | `GameConfig` validates itself and builds its lookups after loading. |
| Formatted output | `ConfigService` writes the configuration back as indented JSON. |

### XML

| Feature | Where |
|---|---|
| `XmlObject` and `XmlAttribute` | `GameSettings`: one element with the settings as attributes. |
| `XmlListElement` and `XmlElement` | `HighScoreTable`: the entries as a list of elements, with dates and enum values. |
| Error handling | `XmlFileStore` sets a damaged file aside and falls back to defaults. |

### Core Utilities

| Feature | Where |
|---|---|
| `DisplayName` on enums | Difficulty, upgrade and stat names in the UI. |
| `PurgeDelegatesOf` | `EnemyDirector` and `EnemyBrain`: an enemy that's removed unsubscribes from every event in one line. |
| `ExecuteAfter` | `ArenaBootstrapper` starts after the scene scope injected the scene. |
| `Log` | Info and warning messages throughout. |
| `InvokeIfNotNull`, `ThrowIfNull` and `Shuffle` | Events, constructors and the upgrade choices. |

## Credits

The demo's UI uses the [Inter][Inter] font, licensed under the SIL Open Font License 1.1. The licence is in `Samples/ArenaDemo/Fonts/Inter-LICENSE.txt`. The models were made for the demo, and its sound effects are generated when the scene starts.

[Logo]: ./Images/ImpossibleOddsLogo.png
[GameplayImg]: ./Images/ArenaDemoGameplay.png
[UnderTheHoodImg]: ./Images/ArenaDemoUnderTheHood.png
[CoreUtilities]: ./CoreUtilities.md
[DependencyInjection]: ./DependencyInjection.md
[InjectionRecorder]: ./DependencyInjection.md#injection-recorder
[Runnables]: ./Runnables.md
[StateMachines]: ./StateMachines.md
[Json]: ./Json.md
[Xml]: ./Xml.md
[Inter]: https://rsms.me/inter/
[PersistentDataPath]: https://docs.unity3d.com/ScriptReference/Application-persistentDataPath.html
