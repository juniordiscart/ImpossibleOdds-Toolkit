# ![Impossible Odds Logo][Logo] C# Toolkit - Dependency Injection

The dependency injection tools are accessed by including the `ImpossibleOdds.DependencyInjection` namespace in your scripts.

Dependency injection's intention is to facilitate separation of concerns and responsibilities, which helps in code reusability and readability. The essence is that it removes the need for your objects to go and fetch the resources they need, but rather they state that they depend on them and expect them to be delivered/injected. Sounds too abstract? Let's illustrate with an example. Let's say that, in order for a character to move through a world, it needs an input manager to determine where it's going next. One way is to create an input manager class and assign it through Unity's inspector view, or have it be a singleton and access it whenever needed. However, what if a different kind of input method is required, such as touch controls, or simulated input for an A.I. agent to be trained to interact with the world? The dependency injection framework allows the character to state that it needs _an_ input manager, and it will try its best to deliver it.

```cs
[Injectable]
public class Character : MonoBehaviour
{
	[Inject]
	private IInputManager inputManager = null;
}
```

The advantage of such an approach is that you can easily replace resources or implementations on a much higher level, and adapt the project or game for other means. However, nothing is magical, and having your resources ready for injection requires some setup work, and most likely, a change in project and code structure as well. Further down you'll find the details about the dependency injection process, but here's a quick glance of the setup procedure:

* Define which objects require resources that should be injected.
* Bind your injectable resources to a delivery method and bundle them in a collection of resources.
* Define the scope for this collection of resources to be used.

## Injection

To have your objects have their necessary resources be injected, place the `Injectable` attribute above them. This tells the framework that your object requires resources and allows it to efficiently skip any other objects that don't need anything.

Next, define which members of your object should be injected by adding the `Inject` attribute. The following members of your objects can be injected:

* Fields. These are injected first.
* Properties. They require `set` to be defined and are injected after the object's fields. An override that only defines `get` is injected through the setter of the property it overrides.
* Methods are injected last. A method is always invoked, even when some of its parameters can't be resolved. Such a parameter receives its declared default value, or the default value of its type when it has none.

```cs
[Injectable]
public class MyInjectableClass
{
	[Inject]
	private MyClassA dependencyA = null;

	[Inject]
	public MyClassB DependencyB
	{
		get;
		set;
	}

	[Inject]
	private void MyInjectableMethod(MyClassC dependencyC, MyClassD dependencyD = null)
	{
		// Zero, one or more dependency parameters can be defined.
	}
}
```

A field or property for which no resource can be found is left untouched.

## Bindings

A binding is an association of a resource's type with a delivery method on how to get an instance of that resource. When one of your objects is about to be injected with a resource, it should know how to actually get that resource in the first place. For example, loading from Resources or from the file system, or maybe a new instance each time injection takes place, etc. In other words, a binding states _how_ it will deliver the resource to your object.

The following predefined bindings are available to use already:

* The `InstanceBinding` and `InstanceBinding<T>` take an instance upon creation and serve it with each injection.
* The `GeneratorBinding<T>` invokes a function with each injection, and the result of that function is injected into the target.

```cs
InputManager input;
new InstanceBinding(input);	// Returns the same instance of the input manager with every injection.

Bullet bulletPrefab;
new GeneratorBinding<Bullet>(() => GameObject.Instantiate(bulletPrefab));	// Returns a new instance of the bullet with every injection.
```

### Advanced

These predefined bindings are very generic and broadly usable, though might not be adequate enough for all situations. To create new kinds of bindings, simply implement the `IDependencyBinding` interface.

## Containers

A dependency injection container, simply put, is a collection of keys and values that binds a type to an instance of a resource. It allows to store, retrieve, remove and check if a binding exists. Such a resource container is used as the main source to inject your objects with.

To have your binding be registered to a type in a resource container, simply call its `Register` method.

```cs
IDependencyBinding binding = new InstanceBinding<MyType>(myInstance);	// Binding to get a resource of MyType.
IDependencyContainer container = new DependencyContainer();
container.Register<MyType>(binding);	// Register the binding with the container to MyType.
```

**Important note**: types must be explicitly registered with the container for it to be able to be found. Whenever a member of your object is about to be injected with a resource, the member's type is checked to see if a binding exists for that type specifically in the container.

Consider the example from the introduction, where an instance of `InputManager` was bound and registered with the container to this same type. However, if the character expects an instance of the implemented interface `IInputManager`, it won't get detected.

```cs
// Input manager implementation.
public class InputManager : MonoBehaviour, IInputManager
{ }

[Injectable]
public class Character : MonoBehaviour
{
	[Inject]
	private IInputManager input = null;	// Expects instance implementing the interface.
}

// Register the input manager under the InputManager type.
InputManager input;
IDependencyBinding binding = new InstanceBinding(input);
container.Register<InputManager>(binding);
```

The binding is registered under its fully qualified implementation type (which is perfectly valid), but won't be detected as a suitable value to inject into the character object. Instead, or additionally, register that same binding again under its implemented interfaces as well.

```cs
InputManager input;
IDependencyBinding binding = new InstanceBinding(input);
container.Register<InputManager>(binding);	// Register the type to the binding.
container.Register<IInputManager>(binding);	// Register the interface to the same binding.
```

That way, a single binding can be registered for multiple types in the same container. A shorthand notation is also available:

```cs
InputManager input;
IDependencyBinding binding = new InstanceBinding(input);
container.RegisterWithInterfaces<InputManager>(binding);	// Registers the type and all implemented interfaces to the same binding.
```

**Note**: registering a binding to a container, of course, requires that the types match in terms of being assignable to each other. The container performs a type check upon registration to make sure it won't run into trouble later on during the injection process itself. If it detects such a type mismatch, it will throw a `DependencyInjectionException`. Registering a binding for a type that already has one replaces the existing binding.

A container can be given a name, which helps to tell containers apart while [tracing injections](#tracing-injections). The containers created by the predefined scopes are named after their scope automatically.

```cs
DependencyContainer playerResources = new DependencyContainer("Player 1");
```

### Advanced

The predefined `DependencyContainer` type can be used to store bindings suitable for injection. A custom container type can be created however by implementing the `IDependencyContainer` interface. Next to registering, retrieving and removing bindings, a container provides a `Name` and a `TryGetBindingOrigin` method, which reports the binding for a type along with the container that holds it and where in the code it was registered. These are only used for diagnostics.

The `Register` and `RegisterWithInterfaces` methods have two optional parameters, marked with `[CallerFilePath]` and `[CallerLineNumber]`, that the compiler fills in with the place where the binding was registered. Don't pass them yourself, unless you write a helper method that registers bindings on behalf of others and want to pass along the location of its caller.

### Composite Containers

You'll quickly run into situations where you're dealing with multiple resource containers that each serve a specific purpose, but do have a certain connection. For example, you might have global, scene and per-player resource containers. Now each time you spawn an object that belongs to a specific player, you may want to inject it with the necessary resources. The naive way would be to keep a reference to each of those containers and inject them one by one into the created object.

Much easier would be to combine these resource containers into a single, composite container, holding all relevant resources for that player.

This can be achieved using the `CompositeDependencyContainer` class. It's a _read-only_ container, meaning you can't add/remove bindings to/from it, but you can stack on additional resource containers (including other composite containers) using its `AddContainer` method.

```cs
DependencyContainer globalResources;
DependencyContainer sceneResources;
DependencyContainer playerResources;

CompositeDependencyContainer combinedResources = new CompositeDependencyContainer(playerResources, sceneResources, globalResources);
```

The containers are searched in the order they were added, so when several of them have a binding for the same type, the one that comes first wins. In the example above, the player's resources take precedence over the scene's and global ones.

## Scopes & Installers

Now that your objects are prepared for injection and we know how containers can be populated with resources, it's time to define _who_ will be injected, and _when_. This is done using the concept of a dependency injection scope. For example, if the scope we're talking about would be the currently active scene, then it should search through the scene to find components that have the `Injectable` attribute.

The following scopes are predefined by this framework:

* The `GlobalDependencyScope` exists during the game's lifetime. Ideal for resources that should always be available.
* The `SceneDependencyScope` exists on a per-scene basis. It's constrained to work on objects found in the scene in which it is defined.
* The `HierarchyDependencyScope` operates on a specific GameObject and its children.

A dependency injection scope defines a single resource container. To actually fill it up with bindings to resources, it will look for installers. The scope defines how it will look for these installers, and will provide them with the container to install any available resource it has access to.

After the installation of resources in the scope's container is complete, it's ready to start the injection process.

### Global Scope

The `GlobalDependencyScope` is a scope that is valid throughout the entire lifetime of the game or program. In Unity, before the very first scene is loaded, it will bind the resources that should be available at all times, e.g. an input manager, a scene loading manager, a content manager, etc. This scope is created upon start of the game or program when including this framework in your project. No need to do anything yourself in terms of setting it up. It can be accessed through the static `GlobalDependencyScope.GlobalScope` property.

If you need more control over when the global scope is created, e.g. because its installers depend on something that must be set up first, you can disable its automatic initialization in the Impossible Odds project settings panel (the `IMPOSSIBLE_ODDS_DEPENDENCY_INJECTION_DISABLE_GLOBAL_SCOPE_INITIALIZATION` define symbol). The global scope is then created when you call `GlobalDependencyScope.Initialize()`, or when the `GlobalScope` property is accessed for the first time. The `GlobalDependencyScope.Exists` property tells whether it has been created already, without creating it. Scenes loaded before the global scope exists aren't injected by it.

```cs
public class Bootstrapper : MonoBehaviour
{
	private IEnumerator Start()
	{
		yield return LoadRemoteConfiguration();

		// The installers of the global scope can now use the configuration.
		GlobalDependencyScope.Initialize();
		GlobalDependencyScope.GlobalScope.Inject();
	}
}
```

Each Play Mode session starts without a global scope, also when domain reloading is disabled in the Enter Play Mode settings.

To install any resources in its container, a codebase search is performed for static methods marked with the `GlobalScopeInstaller` attribute. This allows you to already load in and prepare your data, scriptable objects, etc. and assign them to the global container.

```cs
public static class MyGlobalScopeInstaller
{
	[GlobalScopeInstaller]
	private static void InstallScopeResources(IDependencyContainer globalContainer)
	{
		// Bind any resources that should be global.
	}
}
```

You can create multiple such methods spread across your project if your resources need to come from different places. When the order matters, pass an install priority to the attribute, e.g. `[GlobalScopeInstaller(10)]`. Installers are invoked from low to high priority value.

Now that global resources have been installed, each time a scene is loaded, it will scan that scene and inject any component that requires its resources.

**Important note**: the global dependency scope will, by default, inject each newly loaded scene. This may have an impact on loading times or be a cause of frame drops when a scene is streamed in. You can disable the automatic injection process in the Impossible Odds project settings panel. Alternatively, if you want to control this behaviour at runtime, the global scope exposes the static `AutoInjectLoadedScenes` property to turn this feature on/off. It's set back to its default at the start of every Play Mode session, also when domain reloading is disabled. The global scope's `Inject` method injects the currently active scene. To inject any other loaded scene afterwards, use the global container directly:

```cs
IDependencyContainer globalContainer = GlobalDependencyScope.GlobalScope.DependencyContainer;
myScene.GetRootGameObjects().Inject(globalContainer, true);
```

#### Advanced

If you have a custom container implementation, you can provide an instance of this container for the global scope to use by decorating a static method with the `GlobalContainerProvider` attribute. When multiple such methods exist, only the one with the highest priority value, e.g. `[GlobalContainerProvider(10)]`, is used.

```cs
public static class CustomGlobalScopeProvider
{
	[GlobalContainerProvider]
	private static IDependencyContainer CreateGlobalContainer()
	{
		// Create and return the custom container.
		return new MyCustomContainer();
	}
}
```

### Scene Scope

The `SceneDependencyScope` is, as the name implies, a scope bound to a scene. Contrary to the global scope, this one is a `Component` that can be put on a GameObject. It has the option to inject its resources at `Start`, but the `Inject` method can also be called manually if another moment is more appropriate. Optionally, an injection identifier can be set on it to perform a [named injection](#named-injections).

To install your bindings to the scene scope's container, create an installer script that implements the `IDependencyScopeInstaller` interface and add it to (a child of) the scene scope's game object. The installers are invoked in `Awake`.

```cs
public class MySceneInstaller : MonoBehaviour, IDependencyScopeInstaller
{
	void IDependencyScopeInstaller.Install(IDependencyContainer container)
	{
		// Install bindings of importance to the scene.
	}
}
```

When the `Inject` method is called on this scope, either in `Start` or manually, it will scan the scene for any injectable components and inject them with the resources bound to its container.

#### Advanced

Just like in the global scope, a custom container implementation can be provided. Here, this is done by a component on the same GameObject as the scope that implements the `IDependencyContainerProvider` interface. When multiple providers are present, the one with the highest priority value is used.

```cs
public class CustomSceneScopeProvider : MonoBehaviour, IDependencyContainerProvider
{
	int IDependencyContainerProvider.Priority
	{
		get => 0;
	}

	IDependencyContainer IDependencyContainerProvider.GetContainer()
	{
		// Create the custom container.
		return new MyCustomContainer();
	}
}
```

### Hierarchy Scope

The `HierarchyDependencyScope` is exactly the same as the [scene scope](#scene-scope) except it only operates on itself and any child GameObjects rather than the whole scene.

### Order of Events

Both the `SceneDependencyScope` and `HierarchyDependencyScope` are components to be placed on GameObjects. This means they are susceptible to being unpredictable in terms of when their injection process starts relative to other objects in the scene. That's why they have a very low script execution order value set, where the `SceneDependencyScope` is set to work before `HierarchyDependencyScope`. This works in tandem with the `GlobalDependencyScope` and is also the reason why the former two perform their work in `Start` rather than `Awake`.

Whenever a scene is loaded, the very first thing that happens is the `Awake` phase of all active objects in the scene. Next, Unity's scene manager notifies interested parties (among which is the `GlobalDependencyScope`), that the scene is ready, for which it will inject its resources in the objects found in this newly loaded scene. Next, the `Start` phase is initiated, where the `SceneDependencyScope` and `HierarchyDependencyScope` can inject their resources when enabled to do so, before any other object performs their `Start`.

This has the benefit that objects will have their resources injected in a top-down way, where more globally defined resources are injected first, and if a duplicate registration exists in a scope that is more local to the object, it gets overridden.

## Custom Dependency Injection

When a situation arises in which above outlined scopes do not fit the circumstances, it's possible to start the injection process yourself. All you need is a container with bindings and a target (or targets) to be injected. This is done using the static `DependencyInjector` class.

```cs
// Inject the bindings found in the container into the target.
DependencyInjector.Inject(myContainer, myTarget);

// Inject each of the targets in a collection.
DependencyInjector.InjectAll(myContainer, myTargets);
DependencyInjector.InjectAll(myContainer, myFirstTarget, mySecondTarget);
```

**Note**: `Inject` always injects the object that is passed to it, even when it happens to be a collection. Use `InjectAll` to inject each of the elements in a collection instead.

This might be helpful in cases that objects are spawned further down the line and still need an injection with the resources found in a container. Additionally, you can bind the container to itself and have it injected into objects that need the container later on.

```cs
// Placed on a SceneDependencyScope.
public class CustomScopeInstaller : MonoBehaviour, IDependencyScopeInstaller
{
	void IDependencyScopeInstaller.Install(IDependencyContainer container)
	{
		// Bind the container to itself.
		container.Register<IDependencyContainer>(new InstanceBinding(container));
	}
}

// Somewhere on a GameObject in the scene.
[Injectable]
public class MyPrefabSpawner : MonoBehaviour
{
	[SerializeField]
	private GameObject prefab = null;
	[Inject]
	private IDependencyContainer diContainer = null;

	public void Spawn()
	{
		// Inject a new instance (and its children) with the resources in the cached container.
		GameObject newInstance = Instantiate<GameObject>(prefab);
		newInstance.Inject(diContainer, true);
	}
}
```

The `DependencyInjector` class also allows you to create an instance of an object and even inject the constructor parameters when a constructor is marked with the `Inject` attribute using its `CreateAndInject` method. Just like with methods, constructor parameters that can't be resolved receive their default value. When the type has no constructor marked with the `Inject` attribute, a public parameterless constructor is used instead. If neither is available, a `DependencyInjectionException` is thrown.

```cs
[Injectable]
public class InputAnalytics
{
	private IInputManager inputManager;

	[Inject]
	public InputAnalytics(IInputManager inputManager)
	{
		this.inputManager = inputManager;
	}
}

// Create and inject.
InputAnalytics ia = DependencyInjector.CreateAndInject<InputAnalytics>(myResourceContainer);
```

Static fields, properties and methods marked with the `Inject` attribute are left alone when injecting an instance. These can be injected using the `InjectStatic` method for a single type (which should be marked with the `Injectable` attribute as well), or `InjectStaticAll` for every type marked with the `Injectable` attribute in the project.

```cs
// Inject the static members of a single type.
DependencyInjector.InjectStatic(myContainer, typeof(MyInjectableClass));

// Inject the static members of all injectable types.
DependencyInjector.InjectStaticAll(myContainer);
```

### Named Injections

Along with custom injections, _named_ injections may prove to be useful under specific circumstances. A member can be labeled as injectable along with a name that restricts where the dependency comes from. When injecting a target, a name can be passed along which states that only members labeled with that name will receive these resources. Likewise, members that are labeled with a name are skipped when no name is passed along.

```cs
// Class that is injectable, but expects certain fields to be injected from named sources.
[Injectable]
public class MyInjectableObject
{
	[Inject("security")]
	private SecurityToken encryptionKey = null;

	[Inject]
	private Socket networkAccess = null;
}

// Only fields that are marked as injectable with a matching label will be injected with the resources.
MyInjectableObject myTarget = new MyInjectableObject();
DependencyInjector.Inject(myContainer, "security", myTarget);
```

All injection methods described above, as well as `CreateAndInject`, `InjectStatic` and `InjectStaticAll`, accept an injection name. For `CreateAndInject`, the name applies to the constructor as well: only a constructor labeled with that name is considered.

**Note**: if a member should be injectable from multiple different sources or scopes, you can pass several names to a single `Inject` attribute, e.g. `[Inject("security", "network")]`, or set multiple `Inject` attributes on a single member. Their names are combined. To include unnamed injections as well, add an `Inject` attribute without a name.

### Extension Methods

Several injection extension methods are defined for the `GameObject` and `MonoBehaviour` classes as well as enumerables of these, so that your components can be injected quickly and hassle-free.

```cs
// Inject the GameObject's components and all of its children.
GameObject myGameObject;
myGameObject.Inject(myContainer, true);

// Inject all components on the GameObjects, excluding their children.
GameObject[] myGameObjects;
myGameObjects.Inject(myContainer, false);
```

Or, add a component to a game object and inject it immediately:

```cs
myGameObject.AddComponentAndInject<MyPrefabSpawner>(myResourceContainer);
```

## Tracing Injections

When a member isn't injected with what you expected, it can be hard to find out why. The dependency injector can report every decision it makes to a tracer: which members received which value and from which container, where the binding for that value was registered, and which members were skipped and why. Tracing is turned off by default, and costs next to nothing while it's off.

To turn it on, assign a tracer to `DependencyInjector.Tracer`. The `LogInjectionTracer` writes each decision to the Unity console, with the injected object as the context of each message, so that clicking it selects that object.

```cs
public static class InjectionTracing
{
	// Set up before the first scene is loaded, so that its injection is traced as well.
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void EnableTracing()
	{
		LogInjectionTracer tracer = new LogInjectionTracer();
		tracer.TargetFilter = (target) => target is Character;	// Only report on characters.
		DependencyInjector.Tracer = tracer;
	}
}
```

This logs messages such as:

```
[DI] Character on 'Player'.inputManager ← KeyboardInputManager 'Input' from 'Global' (MyGlobalScopeInstaller.cs:12)
[DI] Character on 'Player'.settings skipped: no binding for CharacterSettings in 'Global'.
```

By default, the `LogInjectionTracer` logs the members that received a value, warns about members without a binding, and reports parameters that received a default value. Each of these can be turned off, e.g. set `LogInjected` to `false` to only see the problems. Members skipped because of a different injection name aren't logged by default, as this is usually intended.

Other tracers are available as well:

* The `RecordingInjectionTracer` keeps the most recent injection events in memory instead, grouped per injected object. Retrieve them with its `GetRecords` or `GetRecordsFor` methods to inspect them in your own diagnostics or tests. It only holds weak references to the injected objects and values, so it won't keep them alive.
* The `CompositeInjectionTracer` passes every event on to several other tracers, e.g. both a `LogInjectionTracer` and a `RecordingInjectionTracer`.

You can also create your own tracer by implementing the `IInjectionTracer` interface. Keep in mind that injection can happen on several threads at once, so a tracer should be thread-safe.

### Injection Recorder

In the editor, there's no need to set up a tracer yourself. Open the injection recorder window via _Window > Impossible Odds > Injection Recorder_ and press the record button. Injections are recorded until you stop recording, also after entering Play Mode. A tracer that was already assigned by your own code keeps receiving its events alongside the recorder.

The window shows a row for each injected object, with below it the members it received, the container that supplied each value and where its binding was registered. The toolbar filters on injected, missing and defaulted members, can show just the problems, or only the injections of the currently selected GameObjects. Double-click an injected object to select it, or a member to open the place in your code where its binding was registered.

## Example

The [Arena Demo][ArenaDemo] that ships with the toolkit binds all of its services in one scene installer, `ArenaInstaller`, stacks a container for each run on top of the scene's container, and swaps its input implementation depending on the project's input system. Its Under the Hood overlay (F1) lists every binding and where it was registered.

[Logo]: ./Images/ImpossibleOddsLogo.png
[ArenaDemo]: ./ArenaDemo.md
