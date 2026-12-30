# ![Impossible Odds Logo][Logo] C# Toolkit - State Machines

All functionality described in this section can be found in the `ImpossibleOdds.StateMachines` namespace.

Whether it's a simple `enum` value or a complex graph system, state machines pop up in one form or another in nearly every project. This toolkit lets you build both simple and complex state machines: ones that you move from state to state yourself, and ones that find their own way using transitions.

A state machine is a collection of states, of which at most one is active at a time. The active state performs its duty, while the others do nothing, at least as far as the state machine is concerned. From each state, transitions can lead to other states in the same system. A transition triggers when its condition is met, and moves the state machine on to the next state. Together, the states and transitions form a directed graph that comes to life while the game runs.

State machines are useful at all levels of a project: switching between panels in a user interface, a puzzle with multiple stages, picking an animation based on a character's properties, and so on.

## States

A _state_ represents a status of the system, in which it waits for something to move it into a different state. Take a character with a _health_ value. Depending on that value, the character can be in one of several states:

* Healthy: nothing remarkable about the character. It can jump and move around at full speed.
* Injured: the character struggles to perform certain actions, and calls out that it needs medical attention.
* KO: the character is knocked out and can't do anything anymore. This may trigger a request to restart the level.

To define a state, implement the `IState` interface. It has three methods:

* `Enter` is called when the state machine moves into the state. Use it to set up everything the state needs while it's active.
* `Update` is called each time the state machine is updated, for as long as the state is active. This is where the state's ongoing logic goes.
* `Exit` is called when the state machine moves away from the state. Use it to clean up.

A traffic light is another simple example. Each of its lights is a state, which lights up while it's active and keeps track of how long it has been on:

```cs
public class TrafficLightState : MonoBehaviour, IState
{
	[SerializeField]
	private Image lightImage;
	[SerializeField]
	private Color activeColor;
	[SerializeField]
	private Color inactiveColor;

	private float timeActive = 0f;

	public float TimeActive
	{
		get => timeActive;
	}

	public void Enter()
	{
		timeActive = 0f;
		lightImage.color = activeColor;
	}

	public void Exit()
	{
		lightImage.color = inactiveColor;
	}

	// Implemented explicitly, so that Unity doesn't call it as well.
	void IState.Update()
	{
		timeActive += Time.deltaTime;
	}

	private void Awake()
	{
		lightImage.color = inactiveColor;
	}
}
```

**Note**: when a `MonoBehaviour` implements `IState`, implement `IState.Update` explicitly, as above. A public `Update` method would also be called by Unity every frame, on top of the state machine's call, whether the state is active or not.

## Transitions

A _transition_ defines when the state machine should move from one state to another. In the health example, the transition from 'healthy' to 'injured' could trigger when the character's health drops to 33% or below:

* As long as the character's health is above 33%, it remains in the 'healthy' state.
* When its health drops to 33% or below, the transition from 'healthy' to 'injured' triggers, and the state machine switches states.
* In the same vein, a transition back from 'injured' to 'healthy' can trigger when the character picks up a health pack and gets back above 33%.

To define a transition, implement the `IStateTransition<TStateKey>` interface, where `TStateKey` is the type of key that identifies the states in the state machine. A transition has:

* `From` and `To`: the keys of the state it starts from, and the state it leads to.
* `CanTrigger`: whether its condition is met. The state machine checks this on every update.
* `Trigger` and `onTriggered`: calling `Trigger` raises the `onTriggered` event, to which the state machine listens to make the move.

The non-generic `IStateTransition` interface, which `IStateTransition<TStateKey>` extends, also requires `From` and `To` as `object` values. Implement those explicitly, by returning the typed keys.

The traffic light's transitions trigger once a light has been on for long enough. Since the light itself keeps track of time, the transition takes its condition as a `Func<bool>`:

```cs
public class TrafficLightTransition : IStateTransition<TrafficLightStateKey>
{
	private readonly TrafficLightStateKey from;
	private readonly TrafficLightStateKey to;
	private readonly Func<bool> triggerCheck;

	public event Action<IStateTransition> onTriggered;

	public TrafficLightStateKey From
	{
		get => from;
	}

	public TrafficLightStateKey To
	{
		get => to;
	}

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
		get => triggerCheck();
	}

	public TrafficLightTransition(TrafficLightStateKey from, TrafficLightStateKey to, Func<bool> triggerCheck)
	{
		triggerCheck.ThrowIfNull(nameof(triggerCheck));
		this.from = from;
		this.to = to;
		this.triggerCheck = triggerCheck;
	}

	public void Trigger()
	{
		onTriggered.InvokeIfNotNull(this);
	}
}
```

A transition doesn't have to wait for the state machine to check it: you can also call `Trigger` yourself, for example when the player presses a button. The state machine then moves to the transition's destination, provided it's in the transition's origin state at that moment. Otherwise, the trigger is ignored and a warning is logged.

## State Machines

The `StateMachine<TStateKey>` class connects states and transitions into one system. Each state is identified by a key of type `TStateKey`, such as an `enum` value or a `string`. The state machine keeps track of the states, the transitions between them, and which state is currently active.

### Adding States

Add states with `AddState`, which takes a key and the state that goes with it, much like adding an entry to a `Dictionary<TKey, TValue>`. `AddStates` adds several at once.

```cs
public enum TrafficLightStateKey
{
	Green,
	Yellow,
	Red
}
```

```cs
StateMachine<TrafficLightStateKey> stateMachine = new StateMachine<TrafficLightStateKey>();
stateMachine.AddState(TrafficLightStateKey.Green, green);
stateMachine.AddState(TrafficLightStateKey.Yellow, yellow);
stateMachine.AddState(TrafficLightStateKey.Red, red);
```

Adding a state with a key that's already in use replaces the state that was there. If the replaced state is the active one, it's exited first, and the new state is entered immediately.

`StateExists` checks whether a state is present for a key, and `GetState` returns the state for a key, or `null` if there is none.

### Starting the State Machine

After you add the states, the state machine isn't in any state yet: its `IsStarted` property is `false`, updating it does nothing, and its `CurrentState` doesn't mean anything yet. Start it by moving it to its first state with `MoveToState`:

```cs
stateMachine.MoveToState(TrafficLightStateKey.Green);
```

This only enters the first state: no state is exited, since none was active.

### Moving Between States

From then on, `MoveToState` moves the state machine to another state, regardless of its transitions. A move always happens in this order:

1. The current state is exited, with `Exit`.
2. The new state becomes the `CurrentState`, and is entered with `Enter`.
3. The `onStateChanged` event is raised, with the key of the new state.

Moving to the state the state machine is already in does nothing. Moving to a key that has no state throws a `KeyNotFoundException`.

A move can be requested while another move is still going on: from a state's `Enter` or `Exit` method, or from an `onStateChanged` listener. Such a move is queued, and happens right after the current move is complete. Each state is still exited and entered exactly once, and `onStateChanged` is raised in the order the states were entered. For example, a state can pass control on as soon as it's entered:

```cs
public void Enter()
{
	// Nothing to do here: move on to the next state right away.
	// The move happens after this state's move is complete, and this state is exited normally.
	stateMachine.MoveToState(MenuStateKey.MainMenu);
}
```

### Transitions and Updating

Transitions let the state machine move by itself. Add them with `AddTransition` or `AddTransitions`:

```cs
stateMachine.AddTransition(new TrafficLightTransition(TrafficLightStateKey.Green, TrafficLightStateKey.Yellow, () => green.TimeActive >= 30f));
stateMachine.AddTransition(new TrafficLightTransition(TrafficLightStateKey.Yellow, TrafficLightStateKey.Red, () => yellow.TimeActive >= 5f));
stateMachine.AddTransition(new TrafficLightTransition(TrafficLightStateKey.Red, TrafficLightStateKey.Green, () => red.TimeActive >= 20f));
```

A transition must lead from one state to a different one, and both states must already be present in the state machine. Otherwise, `AddTransition` throws a `StateMachineException`. Adding the same transition twice has no effect. `RemoveTransition` removes a transition again.

The state machine doesn't update itself, since it isn't a `MonoBehaviour`, so that it can be used outside of Unity's context as well. Call its `Update` method regularly, from your own `Update` method:

```cs
private void Update()
{
	stateMachine.Update();
}
```

Or let the [Runnables][Runnables] system do it, as every state machine is an `IRunnable`:

```cs
GlobalRunner.Get.AddUpdate(stateMachine);
```

Each call to `Update`:

1. Updates the current state, by calling its `Update` method.
2. Checks the current state's outgoing transitions, in the order they were added, and triggers the first one whose `CanTrigger` is `true`. At most one transition triggers per update.

If the current state moves the state machine elsewhere during its own update, the transitions are skipped for that update, as they belong to a state that's no longer active.

When a transition triggers, the `onTransitionTriggered` event is raised first, after which the state machine moves to the transition's destination, as described in [Moving Between States](#moving-between-states).

**Note**: multiple transitions can lead from the same state. When several of them can trigger at the same time, the one that was added first wins.

### Removing States

`RemoveState` and `RemoveStates` remove states from the state machine, along with every transition that leads from or to them.

When you remove the active state, it's exited, and the state machine is no longer started: `IsStarted` becomes `false`, and it does nothing until you move it to a state again with `MoveToState`.

### Events

The state machine raises two events:

* `onStateChanged`, after each move to a new state, with the key of that state.
* `onTransitionTriggered`, when a transition triggers, before the state machine moves to the transition's destination.

```cs
stateMachine.onStateChanged += (TrafficLightStateKey state) => Debug.Log($"The traffic light turned {state}");
```

### The Non-Generic Interface

`StateMachine<TStateKey>` implements `IStateMachine<TStateKey>`, which extends the non-generic `IStateMachine` interface. That interface works with keys of type `object`, so you can deal with state machines without knowing their key type, for example in a debugging tool that lists the current state of every state machine.

The keys you pass through the non-generic interface must still be of the state machine's key type. Any other key, or a transition for another key type, throws an `ArgumentException`. Its events pass keys as `object` values, and listeners of the typed and non-generic events can be combined freely.

```cs
IStateMachine anyStateMachine = stateMachine;
anyStateMachine.onStateChanged += (object state) => Debug.Log($"Moved to state {state}");
anyStateMachine.MoveToState(TrafficLightStateKey.Red);
```

## Example

Below is the traffic light example in full. For a larger example, the [Arena Demo][ArenaDemo] that ships with the toolkit runs its screens as a state machine, and gives every enemy a small state machine of its own.

```cs
public enum TrafficLightStateKey
{
	Green,
	Yellow,
	Red
}
```

```cs
public class TrafficLightState : MonoBehaviour, IState
{
	[SerializeField]
	private Image lightImage;
	[SerializeField]
	private Color activeColor;
	[SerializeField]
	private Color inactiveColor;

	private float timeActive = 0f;

	public float TimeActive
	{
		get => timeActive;
	}

	public void Enter()
	{
		timeActive = 0f;
		lightImage.color = activeColor;
	}

	public void Exit()
	{
		lightImage.color = inactiveColor;
	}

	// Implemented explicitly, so that Unity doesn't call it as well.
	void IState.Update()
	{
		timeActive += Time.deltaTime;
	}

	private void Awake()
	{
		lightImage.color = inactiveColor;
	}
}
```

```cs
public class TrafficLightTransition : IStateTransition<TrafficLightStateKey>
{
	private readonly TrafficLightStateKey from;
	private readonly TrafficLightStateKey to;
	private readonly Func<bool> triggerCheck;

	public event Action<IStateTransition> onTriggered;

	public TrafficLightStateKey From
	{
		get => from;
	}

	public TrafficLightStateKey To
	{
		get => to;
	}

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
		get => triggerCheck();
	}

	public TrafficLightTransition(TrafficLightStateKey from, TrafficLightStateKey to, Func<bool> triggerCheck)
	{
		triggerCheck.ThrowIfNull(nameof(triggerCheck));
		this.from = from;
		this.to = to;
		this.triggerCheck = triggerCheck;
	}

	public void Trigger()
	{
		onTriggered.InvokeIfNotNull(this);
	}
}
```

```cs
public class TrafficLight : MonoBehaviour
{
	[SerializeField]
	private TrafficLightState green;
	[SerializeField]
	private TrafficLightState yellow;
	[SerializeField]
	private TrafficLightState red;

	[SerializeField, Min(0f)]
	private float greenDuration = 30f;
	[SerializeField, Min(0f)]
	private float yellowDuration = 5f;
	[SerializeField, Min(0f)]
	private float redDuration = 20f;

	private StateMachine<TrafficLightStateKey> stateMachine = null;

	private void Start()
	{
		// Add the states.
		stateMachine = new StateMachine<TrafficLightStateKey>();
		stateMachine.AddState(TrafficLightStateKey.Green, green);
		stateMachine.AddState(TrafficLightStateKey.Yellow, yellow);
		stateMachine.AddState(TrafficLightStateKey.Red, red);

		// Each light moves on to the next one after it has been on for its duration.
		stateMachine.AddTransition(new TrafficLightTransition(TrafficLightStateKey.Green, TrafficLightStateKey.Yellow, () => green.TimeActive >= greenDuration));
		stateMachine.AddTransition(new TrafficLightTransition(TrafficLightStateKey.Yellow, TrafficLightStateKey.Red, () => yellow.TimeActive >= yellowDuration));
		stateMachine.AddTransition(new TrafficLightTransition(TrafficLightStateKey.Red, TrafficLightStateKey.Green, () => red.TimeActive >= redDuration));

		// Start the state machine in its first state.
		stateMachine.MoveToState(TrafficLightStateKey.Green);
	}

	private void Update()
	{
		stateMachine.Update();
	}
}
```

[Logo]: ./Images/ImpossibleOddsLogo.png
[ArenaDemo]: ./ArenaDemo.md
[Runnables]: ./Runnables.md
