# Dependency Injection

Namespace and assembly: `ImpossibleOdds.DependencyInjection`.

## Contents

- Marking targets
- Bindings and containers
- Scopes and installers (global, scene, hierarchy)
- Injecting by hand (spawned objects, plain C# objects, constructors, statics)
- Named injections
- Tracing
- Pitfalls

## Marking targets

A type is only injected when it carries `[Injectable]`. The injector skips every other type without looking at its members, so `[Inject]` on a member of a type without `[Injectable]` silently does nothing. The attribute is inherited: subclasses of an injectable type are injectable too.

```cs
[Injectable]
public class Character : MonoBehaviour
{
	[Inject]
	private IInputManager inputManager = null;

	[Inject]
	public ICameraRig CameraRig
	{
		get;
		set;	// A property needs a setter.
	}

	[Inject]
	private void Init(IScoreService scores, IAudioService audio = null)
	{
		// Called after fields and properties are injected.
	}
}
```

- Order: fields, then properties, then methods.
- A field or property without a binding is left untouched.
- A method is always invoked. A parameter without a binding gets its declared default value, or `default` of its type.
- Static members are skipped when injecting an instance. See [Statics](#statics).

## Bindings and containers

A binding says how to produce a value. A container maps a type to a binding.

```cs
DependencyContainer container = new DependencyContainer("Gameplay");	// The name shows up in traces.

// Same instance every time.
container.Register<IScoreService>(new InstanceBinding<ScoreService>(scoreService));

// A new value each time something is injected.
container.Register<Bullet>(new GeneratorBinding<Bullet>(() => Object.Instantiate(bulletPrefab)));

// Register one binding under its concrete type and every interface it implements.
container.RegisterWithInterfaces<InputManager>(new InstanceBinding<InputManager>(inputManager));
```

**Lookups are by exact type.** A member of type `IInputManager` is only filled by a binding registered under `IInputManager`. Registering under `InputManager` alone doesn't satisfy it. Use `RegisterWithInterfaces`, or register the binding under each type that members ask for. This is the most common cause of "my member stays null".

- Registering a type that already has a binding replaces it.
- `Register` throws a `DependencyInjectionException` when the binding's value type isn't assignable to the key type.
- `Register` and `RegisterWithInterfaces` have `[CallerFilePath]`/`[CallerLineNumber]` parameters that record where a binding was registered, for tracing. Don't pass them, unless you write a helper that registers on behalf of its caller and forwards the caller's location.
- Custom bindings implement `IDependencyBinding`. Custom containers implement `IDependencyContainer`, including `Name` and `TryGetBindingOrigin` (new in 2.0).

### Combining containers

`CompositeDependencyContainer` is a read-only stack of containers. The first container that has a binding for a type wins, so put the most specific one first:

```cs
CompositeDependencyContainer playerResources = new CompositeDependencyContainer(perPlayer, sceneResources, globalResources);
```

## Scopes and installers

A scope owns one container, has installers fill it, and then injects its targets.

### Global scope

`GlobalDependencyScope` is created automatically before the first scene loads. Fill its container from static methods marked `[GlobalScopeInstaller]`, anywhere in the project:

```cs
public static class GameInstaller
{
	[GlobalScopeInstaller]	// Optional priority: [GlobalScopeInstaller(10)], invoked from low to high.
	private static void Install(IDependencyContainer container)
	{
		container.RegisterWithInterfaces<SaveSystem>(new InstanceBinding<SaveSystem>(new SaveSystem()));
	}
}
```

- By default, the global scope injects every scene that's loaded (after `Awake`, before `Start`). This can be turned off in _Project Settings > Impossible Odds_, or at runtime with `GlobalDependencyScope.AutoInjectLoadedScenes`, which goes back to its default at the start of every Play Mode session.
- The global container: `GlobalDependencyScope.GlobalScope.DependencyContainer`.
- Its automatic creation can be turned off in _Project Settings > Impossible Odds_ (`IMPOSSIBLE_ODDS_DEPENDENCY_INJECTION_DISABLE_GLOBAL_SCOPE_INITIALIZATION`). It's then created by `GlobalDependencyScope.Initialize()` or the first access to `GlobalScope`. `GlobalDependencyScope.Exists` checks without creating it. Scenes loaded before it exists aren't injected by it.
- A custom global container comes from a static method marked `[GlobalContainerProvider]` that returns an `IDependencyContainer`. The highest priority wins.

### Scene and hierarchy scopes

`SceneDependencyScope` (the whole scene) and `HierarchyDependencyScope` (its GameObject and children) are components. They have an option to inject in `Start`, or call `Inject()` yourself. Installers are components on the scope's GameObject or its children that implement `IDependencyScopeInstaller`. They run in the scope's `Awake`:

```cs
public class LevelInstaller : MonoBehaviour, IDependencyScopeInstaller
{
	[SerializeField]
	private LevelSettings settings = null;

	void IDependencyScopeInstaller.Install(IDependencyContainer container)
	{
		container.Register<LevelSettings>(new InstanceBinding<LevelSettings>(settings));
		// Let spawners inject what they create later on.
		container.Register<IDependencyContainer>(new InstanceBinding<IDependencyContainer>(container));
	}
}
```

The scopes have a very early script execution order (scene before hierarchy). Injection runs from global to local, so a binding in a more local scope overrides a global one for the same member. A custom container for these scopes comes from a component that implements `IDependencyContainerProvider` on the same GameObject.

## Injecting by hand

Objects created after their scope injected aren't injected automatically: prefabs instantiated at runtime, components added later, plain C# objects. Inject them yourself:

```cs
[Injectable]
public class EnemySpawner : MonoBehaviour
{
	[SerializeField]
	private GameObject enemyPrefab = null;

	[Inject]
	private IDependencyContainer container = null;	// Bound to itself by an installer, as shown above.

	public void Spawn()
	{
		GameObject enemy = Instantiate(enemyPrefab);
		enemy.Inject(container, true);	// true: include the children.
	}
}
```

Extension methods exist for `GameObject`, `MonoBehaviour` and collections of both. `gameObject.AddComponentAndInject<T>(container)` adds a component and injects it.

For plain objects, use the static `DependencyInjector`:

```cs
DependencyInjector.Inject(container, target);				// Injects target itself, even when it's a collection.
DependencyInjector.InjectAll(container, targets);			// Injects each element.
DependencyInjector.InjectAll(container, first, second);
```

### Constructor injection

`CreateAndInject<T>(container)` creates an instance through the constructor marked `[Inject]`, then injects its members. Without an `[Inject]` constructor it uses a public parameterless one, and throws a `DependencyInjectionException` if there's neither. Unbound constructor parameters get their default value.

```cs
[Injectable]
public class Analytics
{
	private readonly IInputManager input;

	[Inject]
	public Analytics(IInputManager input)
	{
		this.input = input;
	}
}

Analytics analytics = DependencyInjector.CreateAndInject<Analytics>(container);
```

### Statics

Static `[Inject]` members are only injected by `DependencyInjector.InjectStatic(container, typeof(MyType))` (the type needs `[Injectable]`) or `DependencyInjector.InjectStaticAll(container)` for every injectable type.

## Named injections

A name on `[Inject]` restricts a member to injections that pass that name. Unnamed injections skip named members, and named injections skip unnamed members.

```cs
[Injectable]
public class NetworkClient
{
	[Inject("secure")]
	private ITokenProvider tokens = null;

	[Inject("secure", "offline")]	// Several names: any of them.
	private ILogger logger = null;

	[Inject]
	[Inject("secure")]	// Also include unnamed injections.
	private IClock clock = null;
}

DependencyInjector.Inject(container, "secure", client);
```

All injection methods (`Inject`, `InjectAll`, `CreateAndInject`, `InjectStatic`, `InjectStaticAll`, the extensions) accept a name. For `CreateAndInject`, only a constructor with that name is considered. `SceneDependencyScope` and `HierarchyDependencyScope` have an injection name field too. The names on an attribute are exposed as `InjectionNames` (renamed from `InjectionIds` in 1.x).

## Tracing

To find out why a member was or wasn't injected, assign a tracer. Tracing is off (`null`) by default and costs next to nothing then.

```cs
public static class InjectionDebugging
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void EnableTracing()
	{
		LogInjectionTracer tracer = new LogInjectionTracer();
		tracer.TargetFilter = (target) => target is Character;	// Optional.
		DependencyInjector.Tracer = tracer;
	}
}
```

It logs lines like `[DI] Character on 'Player'.inputManager ← KeyboardInputManager 'Input' from 'Global' (GameInstaller.cs:12)` and `... skipped: no binding for CharacterSettings in 'Global'.` Set `LogInjected = false` to see only the problems.

- `RecordingInjectionTracer` keeps recent events in memory (`GetRecords`, `GetRecordsFor`), with weak references. Useful in tests.
- `CompositeInjectionTracer` forwards to several tracers.
- A custom `IInjectionTracer` must be thread-safe.
- In the editor, _Window > Impossible Odds > Injection Recorder_ records injections without any code, also across entering Play Mode.

Suggest the tracer or the recorder when a user asks why something is null, instead of guessing.

## Pitfalls

- Missing `[Injectable]` on the class: nothing is injected and nothing is reported for its members.
- Binding registered under the concrete type, member typed as the interface.
- Expecting members to be set in `Awake`: scene injection happens after `Awake` and before `Start`. Use the injected values from `Start` on, or in an `[Inject]` method.
- Objects instantiated at runtime need a manual `Inject`.
- Passing a list to `Inject` injects the list object. Use `InjectAll`.
