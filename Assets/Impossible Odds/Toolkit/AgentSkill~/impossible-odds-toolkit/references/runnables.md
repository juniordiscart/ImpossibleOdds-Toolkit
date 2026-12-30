# Runnables

Namespace and assembly: `ImpossibleOdds.Runnables`.

Runnables let plain C# objects receive Unity's update calls without being a `MonoBehaviour`. A runner component forwards its `Update`, `FixedUpdate` and `LateUpdate` to the objects registered with it.

## Runnables

Implement one or more of:

- `IRunnable`: `void Update()`
- `IFixedRunnable`: `void FixedUpdate()`
- `ILateRunnable`: `void LateUpdate()`

```cs
public class Cooldown : IRunnable
{
	private float remaining;

	public bool IsReady
	{
		get => remaining <= 0f;
	}

	public void Start(float duration)
	{
		remaining = duration;
	}

	public void Update()
	{
		remaining -= Time.deltaTime;
	}
}
```

## Runners

- `GlobalRunner.Get`: lives for the whole game, created on first use.
- `SceneRunner.Get`: per scene, for the active scene. `SceneRunner.GetRunnerForScene(scene)` for another loaded scene. Destroyed when its scene unloads, so its runnables stop with the scene.

Pick the scene runner for anything that belongs to a level, so it stops with the level. Pick the global runner for services that outlive scenes.

Each update kind has its own add and remove methods: `AddUpdate`/`RemoveUpdate`, `AddFixedUpdate`/`RemoveFixedUpdate`, `AddLateUpdate`/`RemoveLateUpdate`. `AddForAllUpdates(obj)` and `RemoveFromAllUpdates(obj)` register for every kind the object implements. Adding an object that's already registered does nothing. `UpdateCount`, `FixedUpdateCount` and `LateUpdateCount` give the number of registered runnables per update kind.

```cs
public class Turret : MonoBehaviour
{
	private readonly Cooldown cooldown = new Cooldown();

	private void OnEnable()
	{
		SceneRunner.GetRunnerForScene(gameObject.scene).AddUpdate(cooldown);
	}

	private void OnDisable()
	{
		// Don't create a runner during teardown just to remove something from it.
		if (SceneRunner.ExistsForScene(gameObject.scene))
		{
			SceneRunner.GetRunnerForScene(gameObject.scene).RemoveUpdate(cooldown);
		}
	}
}
```

## Behaviour to rely on

- Adding and removing from within an update call is allowed. A removed runnable isn't called anymore. An added runnable is first called on the next update.
- A runnable that throws is logged, and the other runnables still run.
- **Runners are only created in Play Mode, and not while the application is quitting.** `GlobalRunner.Get`, `SceneRunner.Get` and `GetRunnerForScene` throw a `RunnablesException` if they'd have to create a runner at those moments. They still return a runner that already exists.
- So in `OnDestroy`/`OnDisable`, guard with `GlobalRunner.Exists`, `SceneRunner.Exists` or `SceneRunner.ExistsForScene(scene)` before calling `Get`.
- Adding to a destroyed runner throws a `RunnablesException`. Removing is always allowed.
- Edit Mode tests can't use the runners. Call the runnable's `Update()` directly in such tests, or write a Play Mode test.
- A `GlobalRunner` can also be placed in a scene by hand. The first one that wakes becomes the global runner and is kept across scene loads if it's on a root GameObject. Later ones remove their own component.

## Coroutines

The predefined runners are `MonoBehaviour`s, so `GlobalRunner.Get.StartCoroutine(routine)` works for plain objects that need a coroutine. `IRoutineRunner` exposes this on custom runners.

## Custom runners

`IRunner`, `IFixedRunner`, `ILateRunner` and `IRoutineRunner` describe the runner side. The `Runner` base class implements all of them, without a lifetime of its own. Derive from it to tie a runner to some other lifetime.

## Related

`StateMachine<TStateKey>` is an `IRunnable`: `SceneRunner.Get.AddUpdate(stateMachine)` updates it each frame.
