# ![Impossible Odds Logo][Logo] C# Toolkit - Runnables

All functionality described in this section can be found in the `ImpossibleOdds.Runnables` namespace.

Sometimes, having a script be a `MonoBehaviour` feels like overkill for what it tries to do, or it simply needs the update functionality without any of the Unity call stack behind it. This tool tries to minimize this by letting plain C# objects register with a runner, which passes Unity's update calls on to them.

## Runnables

A runnable, as defined here, is an object that requests to be notified each update of the game or program. In Unity, this is facilitated by the calls to `Update`, `FixedUpdate` or `LateUpdate` methods. For each of these kinds of update calls, an interface is defined that your custom classes can implement to let the Runnables framework know in what kind of update it's interested:

* `IRunnable`: for when Unity performs a call to `Update`,
* `IFixedRunnable`: for when Unity performs a call to `FixedUpdate`, and
* `ILateRunnable`: for when Unity performs a call to, you guessed it, `LateUpdate`.

```cs
// Requires every kind of update.
public class MyObject : IRunnable, IFixedRunnable, ILateRunnable
{
	public void Update()
	{
		// Do update stuff.
	}

	public void FixedUpdate()
	{
		// Do fixed update stuff.
	}

	public void LateUpdate()
	{
		// Do late update stuff.
	}
}
```

## Runners

To have your objects actually receive the kind of update they want, they should be registered with a runner. A runner collects the objects that require update notifications and passes on the kinds of update they asked for.

The following types of runners are predefined for you to use:

* The `GlobalRunner` is available for the duration of the game and can be accessed from anywhere.
* The `SceneRunner` is a per-scene runner that is available as long as the scene remains loaded.

Every runner has `Add` and `Remove` methods for each kind of update, e.g. `AddUpdate` and `RemoveUpdate`. `AddForAllUpdates` and `RemoveFromAllUpdates` register or unregister an object for every kind of update it implements. Adding a runnable that's already registered has no effect. The `UpdateCount`, `FixedUpdateCount` and `LateUpdateCount` properties tell how many runnables are registered for each kind of update, e.g. for a debug display.

Runnables can be added and removed at any time, also from within one of their update calls. A removed runnable isn't called anymore, while an added runnable receives its first call on the next update. When a runnable throws an exception, it is logged and the other runnables are still updated.

Runners are only created in Play Mode, since they don't receive updates outside of it, and not while the application is quitting. Asking for a runner that would have to be created at those moments throws a `RunnablesException`. Adding a runnable to a runner that has been destroyed throws a `RunnablesException` as well, while removing one is always allowed.

**Note**: since these work in the context of Unity, there's no magic trick involved to circumvent the `GameObject` and `MonoBehaviour` concepts entirely. In the end, the runners defined here are still components placed on a game object, who simply delegate each kind of update to the registered runnables.

### Global Runner

The `GlobalRunner` object is a runner that is created on demand and remains available afterwards for the duration of the game or program.

```cs
// Creates a global runner if it wasn't already available,
// and registers the runnable for the Update phase.
IRunnable myRunnable;
GlobalRunner.Get.AddUpdate(myRunnable);
```

You can also place a `GlobalRunner` in a scene yourself. The first one to become active is used as the global runner, and kept alive across scene loads, provided it's on a root game object. Any later `GlobalRunner` component removes itself, while its game object is left alone.

When unregistering during shutdown, for example in `OnDestroy`, check whether the runner still exists, so that none is created while the application quits:

```cs
private void OnDestroy()
{
	if (GlobalRunner.Exists)
	{
		GlobalRunner.Get.RemoveUpdate(myRunnable);
	}
}
```

### Scene Runner

A `SceneRunner` object is a runner that is created on demand as well and remains available for the duration of the scene's lifetime.

```cs
// Creates a scene runner for the current active scene if it wasn't already available
// and registers the runnable for the Update phase.
IRunnable myRunnable;
SceneRunner.Get.AddUpdate(myRunnable);
```

Since it's possible to have multiple scenes loaded and running at the same time, you can get a runner for a loaded scene that is different from the active scene:

```cs
// Creates a scene runner for the requested scene provided that it's loaded.
Scene otherLoadedScene;
IRunnable myRunnable;
SceneRunner.GetRunnerForScene(otherLoadedScene).AddUpdate(myRunnable);
```

You can also query if a runner exists:

```cs
// Check whether a scene runner exists for the active scene.
if (SceneRunner.Exists)
{
	// ...
}

// Check whether a scene runner exists for the given scene.
Scene otherLoadedScene;
if (SceneRunner.ExistsForScene(otherLoadedScene))
{
	// ...
}
```

### Advanced

To create a custom runner object, there are several interfaces available to implement specific update functionality.

* `IRunner` allows a runnable to hook into the runner's `Update` phase.
* `IFixedRunner` allows a runnable to hook into the runner's `FixedUpdate` phase.
* `ILateRunner` allows a runnable to hook into the runner's `LateUpdate` phase.
* `IRoutineRunner` allows starting coroutines on the runner. On the runners defined above this is already possible without this interface (since they are a `MonoBehaviour`), but defining it here makes it explicitly available to use when checking against this interface.

Apart from these interfaces, there's already a `Runner` class available that implements all of these, but lacks a proper lifetime context, so you are free to fill that in for any extra custom derived classes.

## Example

The [Arena Demo][ArenaDemo] that ships with the toolkit runs its gameplay as runnables on a custom runner, `GameplayRunner`. Pausing the game stops that one runner, while the menus keep running on the scene runner.

[Logo]: ./Images/ImpossibleOddsLogo.png
[ArenaDemo]: ./ArenaDemo.md
