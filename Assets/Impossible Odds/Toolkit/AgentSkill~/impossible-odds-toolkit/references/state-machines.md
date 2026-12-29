# State Machines

Namespace and assembly: `ImpossibleOdds.StateMachines`.

`StateMachine<TStateKey>` holds states identified by a key (usually an `enum`, or a `string`), the transitions between them, and the active state. It isn't a `MonoBehaviour`: something has to call its `Update`.

## States

Implement `IState`: `Enter()`, `Update()`, `Exit()`.

```cs
public class PatrolState : IState
{
	private readonly Guard guard;

	public PatrolState(Guard guard)
	{
		this.guard = guard.ThrowIfNull(nameof(guard));
	}

	public void Enter()
	{
		guard.Agent.isStopped = false;
	}

	public void Update()
	{
		guard.MoveToNextWaypoint();
	}

	public void Exit()
	{
		guard.Agent.isStopped = true;
	}
}
```

**A `MonoBehaviour` state must implement `IState.Update` explicitly** (`void IState.Update()`). With a public `Update`, Unity calls it every frame as well, active or not, so the state runs twice per frame or while inactive.

## Transitions

Implement `IStateTransition<TStateKey>`. It extends the non-generic `IStateTransition`, whose `From` and `To` are `object`: implement those explicitly. A reusable transition with a condition delegate:

```cs
public class ConditionTransition<TStateKey> : IStateTransition<TStateKey>
{
	private readonly Func<bool> condition;

	public event Action<IStateTransition> onTriggered;

	public TStateKey From { get; }
	public TStateKey To { get; }

	object IStateTransition.From
	{
		get => From;
	}

	object IStateTransition.To
	{
		get => To;
	}

	public bool CanTrigger
	{
		get => condition();
	}

	public ConditionTransition(TStateKey from, TStateKey to, Func<bool> condition)
	{
		this.condition = condition.ThrowIfNull(nameof(condition));
		From = from;
		To = to;
	}

	public void Trigger()
	{
		onTriggered.InvokeIfNotNull(this);
	}
}
```

Calling `Trigger()` yourself (a button press, an event) moves the machine to `To`, but only if it's in `From` at that moment. Otherwise the trigger is ignored and a warning is logged.

## Building and running

```cs
public enum GuardState
{
	Patrol,
	Chase,
	Search
}

public class Guard : MonoBehaviour
{
	private StateMachine<GuardState> stateMachine;

	private void Start()
	{
		stateMachine = new StateMachine<GuardState>();
		stateMachine.AddState(GuardState.Patrol, new PatrolState(this));
		stateMachine.AddState(GuardState.Chase, new ChaseState(this));
		stateMachine.AddState(GuardState.Search, new SearchState(this));

		// States must exist before transitions that use them are added.
		stateMachine.AddTransition(new ConditionTransition<GuardState>(GuardState.Patrol, GuardState.Chase, CanSeePlayer));
		stateMachine.AddTransition(new ConditionTransition<GuardState>(GuardState.Chase, GuardState.Search, () => !CanSeePlayer()));

		stateMachine.onStateChanged += (GuardState state) => Log.Info(this, $"Guard is now {state}");

		// Not started until the first move: this only enters Patrol.
		stateMachine.MoveToState(GuardState.Patrol);
	}

	private void Update()
	{
		stateMachine.Update();
	}
}
```

Instead of the `Update` method, `SceneRunner.Get.AddUpdate(stateMachine)` works too, since a state machine is an `IRunnable` (see the Runnables reference). Remove it again when the owner is destroyed.

## Rules to rely on

- **Not started until the first `MoveToState`.** Before that, `IsStarted` is `false`, `Update` does nothing and `CurrentState` means nothing. The first move enters the state without exiting anything.
- A move: exit the current state, set `CurrentState` and enter the new one, then raise `onStateChanged`. Moving to the current state does nothing. Moving to an unknown key throws a `KeyNotFoundException`.
- **Moves requested during a move** (from `Enter`, `Exit` or an `onStateChanged` listener) are queued and run after the current move, in the order requested. A state may call `MoveToState` from its own `Enter`.
- `Update()` updates the current state, then checks its outgoing transitions in the order they were added. The first transition whose `CanTrigger` is true fires. At most one fires per update. If the state moved the machine during its own update, the transitions are skipped for that update.
- On a transition, `onTransitionTriggered` is raised first, then the move happens.
- `AddTransition` throws a `StateMachineException` when `From == To` or either state is missing. Adding the same transition twice does nothing.
- `AddState` with an existing key replaces the state. If that's the active state, the old one is exited and the new one entered.
- `RemoveState` also removes the transitions from and to it. Removing the active state exits it and resets the machine (`IsStarted == false`), until the next `MoveToState`.
- `StateExists(key)`, and `GetState(key)` returns `null` for an unknown key.
- The machine isn't thread-safe. Use it from the main thread.

## Non-generic access

`IStateMachine` works with `object` keys, for tools that handle machines of any key type. Keys must still be of the machine's key type, otherwise an `ArgumentException` is thrown. Typed and untyped event listeners can be mixed.

## Moving from 1.x

`RunnableStateMachine` was removed: use `StateMachine<TStateKey>` and register it with a runner.
