# ![Impossible Odds Logo][Logo] C# Toolkit - Changelog

You'll find the full update history of this toolkit below. This might be useful for checking breaking changes.

**General note about installing updates**: it is recommended that you remove the current installed package first before updating to a newer one. Some files may have been deleted or moved, which may cause conflicts or compilation errors. The default location for this package in your Unity project is at `Assets/Impossible Odds/Toolkit`.

## v2.0 - Serialization Rework, Injection Tracing & Robustness

Version 2.0 is a major update with many breaking changes. It requires **Unity 6.0 or newer**. Remove the previous version of this toolkit before installing this one.

Since this update touches every feature, the changes are grouped per feature below.

Changelog:

### General

#### Updated

* **Breaking**: the minimum Unity version is now Unity 6.0.
* **Breaking**: the `string.Format`-style constructors of all toolkit exceptions, and the format overloads of `Log.Info`, `Log.Warning` and `Log.Error`, were removed. Use string interpolation instead. Disabled log calls don't build their message.

### Core

#### Added

* Added `IsNullOrEmpty` extension functions for `HashSet<T>` and `Stack<T>`.
* Added the `TryFind` list extension, and a `TryFindIndex` overload for arrays.
* Added `ImpossibleOddsException(string, Exception)` constructors, so the original exception can be kept as inner exception.
* Added `TypeReflectionUtilities.GetLoadableTypes`, which skips the types of an assembly that fail to load.

#### Updated

* `PurgeDelegatesOf` now walks the type hierarchy of an instance, and only touches static delegates and methods declared on the exact type when a `Type` is passed. Lambdas, anonymous methods and local functions are never removed, so refactoring one can't change whether it gets purged.
* Reworked the script execution order: scripts keep their current execution order value if it satisfies their rules, and are otherwise moved by the smallest amount needed. `ExecuteBefore` and `ExecuteAfter` are now also checked against `ExecuteAt` values. The attributes are inherited by subclasses, while a rule's target matches that exact type only. Conflicts and cycles log an error and change nothing.
* `ThrowIfNull`, `ThrowIfNullOrEmpty` and `ThrowIfNullOrWhitespace` mark their argument as `[NotNull]` for nullable analysis.
* The Impossible Odds project settings page is rebuilt with UI Toolkit. It now shows up when searching the Project Settings window, and the _Apply_ button is only enabled when there are changes to apply.
* **Breaking**: `IProjectSetting.DisplayGUI` was replaced by `CreateUI`, which returns a `VisualElement`. Settings also expose `Keywords` for search and a `Changed` event. Subclasses of `AbstractSingleSetting` implement `ToggleLabel` and `GetDescription` instead of drawing their own controls.

#### Fixed

* Fixed `TryFindIndex` throwing on null list elements.

#### Removed

* Removed the `IMemberAttributePair` and `IReflectionMap` interfaces, and several unused `TypeReflectionUtilities` methods.
* Removed the _Enable editor extensions_ project setting (the `IMPOSSIBLE_ODDS_ENABLE_EDITOR_EXT` symbol) and the _Copy asset path_ context menu item it enabled. Unity already offers this in the Project window's context menu.

### Dependency Injection

#### Added

* Added injection tracing: assign an `IInjectionTracer` to `DependencyInjector.Tracer` to follow which members received which value, from which container and registration, and which members were skipped and why. The toolkit provides the `LogInjectionTracer`, `RecordingInjectionTracer` and `CompositeInjectionTracer`.
* Added the Injection Recorder editor window (Window > Impossible Odds > Injection Recorder), to inspect injections live. It keeps recording across domain reloads and works alongside a tracer you've set yourself.
* Dependency containers record where each binding was registered (file and line). The `Register` methods fill this in automatically.
* Added a `Name` and `TryGetBindingOrigin` to dependency containers. The predefined scopes name their containers.
* Added the `GetInstance<T>` extension function on dependency containers.

#### Updated

* **Breaking**: the collection overloads of `DependencyInjector.Inject` were renamed to `InjectAll`. `Inject` now always injects the object passed to it.
* **Breaking**: `InjectAttribute.InjectionIds` was renamed to `InjectionNames`. Multiple `Inject` attributes on one member have their names merged.
* **Breaking**: custom dependency containers must implement the new `Name` and `TryGetBindingOrigin` members.
* `CreateAndInject` honours the injection id for both the constructor and the members, and throws a `DependencyInjectionException` when no suitable constructor is found.
* Unbound constructor and method parameters receive their declared default value.
* `InjectStaticAll` skips open generic types, and injects each static member only once.
* The injector no longer scans all assemblies up front.

#### Fixed

* Fixed `AddComponentAndInject<T>` throwing when no injection id was provided.
* Fixed constructor injection considering constructors of base types.
* Fixed an endless loop when injecting objects.

### Runnables

#### Added

* Added `GlobalRunner.Exists`, to check for the global runner during shutdown without creating one.
* A `GlobalRunner` placed in a scene by hand is now used as the global runner.

#### Updated

* Runnables can be added and removed during an update. A removed runnable isn't called anymore, while an added runnable is first called on the next update.
* Runners are only created in Play Mode and not while the application is quitting. Adding a runnable to a destroyed runner throws a `RunnablesException`.

#### Fixed

* Fixed an exception in a single runnable stopping the other runnables from being updated.
* Fixed a `SceneRunner` created for a non-active scene registering under the active scene.
* Fixed a destroyed `SceneRunner` removing the registration of another runner, and throwing too early while its scene unloads.

#### Removed

* Removed the `RunnableStateMachine` class.

### State Machines

#### Added

* Added the `IsStarted` property to state machines.

#### Updated

* A state change requested during another state change (from `Enter`, `Exit` or a listener) is queued and performed afterwards, in the order requested.
* Replacing or removing the current state now exits it properly. Removing the current state resets the state machine.
* The non-generic `IStateMachine` interface throws an `ArgumentException` for keys or transitions of the wrong type.

#### Fixed

* Fixed the first state change of a state machine exiting a state that was never entered.
* Fixed the non-generic state machine events and collection methods throwing.
* Fixed state machines with reference-type keys throwing before their first state change.
* Fixed transitions of a removed state staying subscribed.
* Fixed the sample traffic light state being updated twice per frame.

### Serialization

#### Added

* Added the `SerializationContext`, which holds the serialization definition, a cancellation token and the maximum nesting depth (256 by default). Deeply nested data or an object graph with a cycle throws a `SerializationException` instead of overflowing the stack.
* Added type information support for sequence-based (array) data structures.
* A type resolution attribute can now also be placed on a sub-type, pointing back to its base type. This allows types in other assemblies to extend a base type's type information.
* Added support for `Nullable<T>` values.
* Added the `Format` property to the `EnumProcessor`, and the `PreferStringSerialization` property to the `DateTimeProcessor`.
* Added `SerializationUtilities.ClearCaches` and the `CachesCleared` event, for assemblies loaded at runtime.
* Added `ParallelProcessingExtensions`, for custom data processors that wish to process in parallel.

#### Updated

* **Breaking**: serialization definitions were reworked. The `IndexDefinition`, `LookupDefinition` and `IndexAndLookupDefinition` base classes and the `*Support` interfaces were replaced by configuration and feature objects set on the data processors (`ILookupSerializationConfiguration`, `ISequenceSerializationConfiguration`, `ICallbackFeature`, `IEnumAliasFeature`, `IRequiredValueFeature`, the type resolution features and `IParallelProcessingFeature`).
* **Breaking**: data processors only implement `TrySerialize`/`TryDeserialize`, which receive a `SerializationContext`, and no longer take a definition in their constructor. Processor options are now properties.
* **Breaking**: `Serializer.Serialize` and `Serializer.Deserialize` take a `SerializationContext` instead of a definition.
* **Breaking**: renamed `IIndexParameter` to `ISequenceParameter`, `IIndexTypeObject` to `ISequenceTypeObject`, `ITypeResolveParameter` to `ITypeResolutionParameter`, `ILookupTypeResolveParameter` to `ILookupTypeResolutionParameter`, `SerializationUtilities.InsertInSequence` to `InsertInList`, `SequenceCollectionTypeInfo` to `ListCollectionTypeInfo` and `LookupCollectionTypeInfo` to `DictionaryCollectionTypeInfo`.
* **Breaking**: renamed the `PrimitiveProcessingMethod` values to `Sequence` and `Lookup`.
* The `PrimitiveTypeProcessor` only performs conversions without loss of data, and throws otherwise, e.g. when deserializing a fractional number into an integer member.
* `DateTime` values are serialized in the ISO 8601 round-trip format. The previous format can still be read.
* `Version` values are serialized with all of their components.
* `SerializationUtilities.PostProcessValue` takes an optional format provider, and throws a `SerializationException` when a value can't be converted.
* Parallel processing keeps the order of the elements, only kicks in for 64 elements or more, and no longer nests. It remains disabled by default.
* The reflection caching was rewritten, and fewer allocations are made while (de)serializing.

#### Removed

* Removed `ProcessorExtensions` (`ThrowIfCantSerialize` and `ThrowIfCantDeserialize`).
* Removed the `ISerializableField`, `ISerializableProperty` and `ISerializableMethod` interfaces.

### JSON

#### Added

* Added the `JsonTypeIndex` attribute, to save type information in objects serialized as a JSON array.
* Added `JsonOptions.MaxDepth` to limit the nesting depth when reading and writing JSON.
* Added an optional `CancellationToken` to all asynchronous (de)serialization methods.
* Nullable members, and the `sbyte`, `ushort`, `uint`, `ulong` and `float` types, are now written as JSON values directly.

#### Updated

* **Breaking**: untyped JSON arrays are now deserialized to `List<object>` instead of `ArrayList`. Untyped numbers become an `int`, `long`, `ulong` or `double`.
* **Breaking**: the JSON reader is now strict RFC 8259: comments, trailing commas, empty input, trailing content, unescaped control characters, invalid escapes, malformed numbers and duplicate keys throw a `JsonException`.
* **Breaking**: renamed the `TypeResolveKey` property of the `JsonSerializationDefinition` to `TypeResolutionKey`. Changing it while data is being (de)serialized with the same definition can have unexpected results.
* Serializing `NaN` or infinity throws a `JsonException` instead of writing invalid JSON.
* Numbers are written and read culture-invariant, and floating point values are written with the fewest digits that still round-trip.
* A `JsonException` keeps the original exception as inner exception.
* Deserializing into an object skips the JSON members it doesn't consume.

### XML

#### Added

* Null members, list entries and dictionary values are written with `xsi:nil="true"` and read back as null.
* Any non-empty dictionary key is now supported. Keys that aren't valid XML names are encoded with `XmlConvert.EncodeLocalName`.
* Added an optional `CancellationToken` to all asynchronous (de)serialization methods.

#### Updated

* **Breaking**: renamed the `XmlPrimitiveProcessingMethod` values to `Attributes` and `Elements`.
* Type information is now inserted the same way as in JSON: sub-types without their own type marker are written with the marker of their closest ancestor.
* Deserializing skips the elements and attributes the target type doesn't consume, including list entries not named after their `EntryName`.
* Null `XmlAttribute` and `XmlListElement` members are left out of the XML.
* Members missing in the XML are left untouched when deserializing into an object.

#### Fixed

* Fixed missing `XmlRequired` members not throwing.
* Fixed XML dictionaries, Unity types and `Nullable<T>` values not round-tripping.

### HTTP

#### Added

* Added the `HttpTypeIndex`, `HttpHeaderObject`, `HttpURLObject`, `HttpHeaderRequired` and `HttpURLRequired` attributes.
* Added serialization callbacks for header and URL parameter objects.
* Added the `ResponseCode`, `Error` and `IsStopped` properties to `HttpMessageHandle`, which remain available after the web request is disposed. `HttpMessageHandle` now implements `IDisposable`.

#### Updated

* **Breaking**: renamed the `TypeResolveKey` property of the `HttpBodySerializationDefinition` to `TypeResolutionKey`.
* **Breaking**: the HTTP messenger owns the `UnityWebRequest` of a request and disposes it after notifying callbacks and events. The `WebRequest` property of a handle is null afterwards; use `IsError`, `ResponseCode` and `Error` instead.
* Exceptions thrown by `IHttpCustomResponse.ProcessResponse` are logged instead of propagated.

#### Fixed

* Fixed `HttpURLLookupConfiguration` using the header attributes instead of the URL attributes.
* Fixed a failed HTTP send leaving its handle pending.
* Fixed a stopped or re-sent HTTP request notifying the wrong handle.

#### Removed

* Removed the obsolete `IHttpJsonResponse` interface. Use `IHttpStructuredResponse` instead.

### Weblink

#### Added

* Added `IsStopped` to message handles, and `TryGetMessageHandle` to messengers.
* Added protected `ValidateRequest`, `HandleStopped`, `GetTime` and `GetPendingRequestsOlderThan` methods for custom messengers.

#### Updated

* **Breaking**: custom message handles must implement `IsStopped`.
* Requests are matched by reference rather than by `Equals` and `GetHashCode`.
* Requests are validated when sent: a missing or invalid response type throws before anything is sent.
* `Stop` and `StopAll` cancel the request and mark its handle as stopped, without invoking callbacks or events. Stopped HTTP requests are aborted.
* An exception thrown by a callback or event listener is logged, and no longer stops the others from being notified.
* Response type attributes are inherited from base request classes.

### Photon - WebRPC

#### Added

* Added an opt-in `Timeout` to the `WebRpcMessenger`. Timed-out requests fail with a null response and have `IsTimedOut` set on their handle.
* Added the `onWebRpcError` event, raised when Photon reports a WebRPC error that can't be tied to a request.
* Added the `WebRpcTypeIndex`, `WebRpcURLObject` and `WebRpcURLRequired` attributes, and URL parameter serialization callbacks.

#### Updated

* **Breaking**: renamed the `TypeResolveKey` property of the `WebRpcBodySerializationDefinition` to `TypeResolutionKey`.
* The WebRPC assembly now depends on the Runnables assembly, used for timing out requests.

### Addressables

#### Added

* The multi-asset handles have a constructor that takes a single key, e.g. a label.
* `GameObjectLoadingHandle` and `ComponentLoadingHandle<T>` can be created from an `IResourceLocation`.
* `MultiComponentLoadingHandle<T>` has its own typed `onCompleted` event.
* `MultiAssetLoadingHandle<T>` has a protected virtual `LoadAssets` method that starts loading the assets once the resource locations are known.

#### Updated

* **Breaking**: `ComponentReference<T>` moved into the `ImpossibleOdds.Addressables` namespace.
* Handles created from an asset reference load through the reference's runtime key, which includes its sub-object. The same reference can be used to create several handles.
* Any loading handle can be disposed while it's still loading. Its operations are released once they complete, and no completion events are invoked anymore.
* A disposed handle is done and not successful, and its result is cleared. Its `Task` is cancelled when it's disposed before loading has finished.
* The `Task` of a handle completes with the result, or the default value when loading failed. The `Task` of a multi-asset handle is available right away.
* The multi-asset handles accept any `IEnumerable<string>` of keys, and take an optional merge mode.
* A multi-asset handle no longer logs its own error when the resource locations fail to load. Addressables reports the failure.
* Handles that wrap an existing operation take over ownership of it, and release it when disposed of.
* **Breaking**: removed the undocumented `IsReleased` property of `GenericLoadingHandle<T>`.

#### Fixed

* Subscribing to `onCompleted` through the non-generic `IAddressablesLoadingHandle` interface threw an exception.
* Handles created from an asset reference invoked their `onCompleted` event twice.
* `MultiAssetLoadingHandle<T>.WaitForCompletion` invoked `onCompleted` twice, and could load the assets a second time without releasing the first load.
* `IsSuccess`, `Result` and `Task` of a multi-asset handle threw when the resource locations failed to load, before they were loaded, or after disposal.
* A multi-asset handle didn't invoke `onCompleted` when its resource locations failed to load.
* A multi-asset handle disposed while loading could still start loading its assets, which were never released.
* A coroutine yielding a single asset handle that was disposed while loading never finished.

## v1.5.3 - Fixes & Small Improvements

Changelog:

### Added

* Added `TryFindIndex` extension methods for lists and arrays.
* Added `InjectStatic` and `InjectStaticAll` methods to the `DependencyInjector` class, to explicitly allow injection of static members of a type.

### Updated

* Properties that are used for serialization now no longer require both their `get` and `set` methods to be defined. A warning is now displayed whenever a value is trying to write to a getter-only property, and another warning whenever a value is trying to be retrieved when only a setter has been provided.
* An improved base method filtering is done during (de)serialization of properties. This prevents getting or setting the value multiple times.

### Fixed

* Fixed issue with deserializing a Json string containing the `\"` sequence. This could cause an infinite loop.
* Fixed issue with deserializing a Json double or long value, where the serialization definition's format provider wasn't used. This could result in formatting exceptions on platforms that have a different notation for floating point numbers.
* Fixed issue with resolving the proper type during deserialization, where it would return back to a base-type.
* Fixed issue where the type resolve parameter defined on an interface wouldn't get picked up by the serialization cache.
* Fixed issue with dependency injection of static members not injecting the correct target.
* Several typo's in the documentation.

## v1.5.2 - Named Injection Fix

Changelog:

### Fixed

* Fixed issue where injecting resources using an injection identifier would throw a `NullReferenceException`.

## v1.5.1 - Purge Delegates Fix

Changelog:

### Fixed

* Fixed issue where purging the delegates of an object would try to purge non-existing delegates on the object, and throw an exception.

## v1.5 - State Machines, Dependency Injection Improvements & Optimizations

Changelog:

### Added

* Added the State Machines functionality to set up and manage state machines.
* Added Unity package data so that this toolkit can now be included as an embedded project package.
* Added `IsNullOrEmpty` and `IsNullOrWhitespace` string extension functions in analogy of their static counterparts.
* Added `IsNullOrEmpty` collection extension functions to quickly check if a list, array or other type of collection is null or empty.
* Added `TryFindIndex` list and array extensions to find an index of an element.
* Added additional sorted insertion extension functions for list-structures.
* Added additional logging functions to provide an object as parameter, rather than a string to quickly log the value of an object without having to convert it to string manually.
* Added a serialization processor for the `System.Version` and `System.Guid` types so these can be included in serialized data. This processor has been added to all available serialization definitions.
* Added Dependency Injection extension functions to add a component to a game object and inject it immediately.
* Added Dependency Injection extension functions to inject a scene, which will loop over all game objects in the scene.
* Added an optional injection identifier for the `Scene` and `Hierarchy` scopes, to inject their scopes to objects requiring their resources to come from specific sources only.
* Added the `CompositeDependencyContainer` type which is a resource container that is built by combining multiple resource containers. This allows to inject a large set objects in one go instead of going over them per resource container.
* Added an `IReadOnlyDependencyContainer` interface which allows to only get resources from the container. The `IDependencyContainer` now inherits from this new interface as well.
* Added a reflection caching framework to optimize and unify the way meta-data is cached and stored. The enum display names, dependency injection, Weblink and serialization frameworks now use this caching instead of their internal solutions.

### Updated

* Updated the Dependency Injection framework to allow constructor-based injection.
* Updated the Dependency Injection framework to allow static injection. If the object to inject is of type `Type`, then its static fields and properties will be injected.
* Updated most dependency injection methods to receive a read-only container now if they only require resources to be read from the container.
* Updated the `GlobalDependencyScope` to have its `GlobalScope` property be `public` instead of `internal`.
* Updated the `GlobalDependencyScope` to be able to adjust the `AutoInjectLoadedScenes` at runtime.
* Updated most frameworks to work with concurrency-safe structures. This should make (most of) this toolkit safe to use and run in multi-threaded environments.
* Updated most attribute-related functions to work with the static `Attribute` functions rather than the member functions defined on the `MemberInfo` classes to ensure the frameworks work with attribute-related data.
* Updated most internal workings to use arrays instead of the `IEnumerable<T>` interface to optimize iterating the collections.
* Updated reflection-based method invocation to use a cached parameter list to reduce garbage generation.

### Fixed

* Fixed an issue where serialization callbacks would get invoked multiple times if overrides of the same method had the callback attribute defined as well.
* Fixed an issue with the `Shuffle` extension function for lists, where certain placement patterns weren't possible.

### Breaking Changes

* The `IDependencyScope` requires the implementation of an `Inject` method now. Calling this method on your scope object should inject the objects under its scope with the resources found in its resources container. If you have a custom dependency scope type, you'll have to provide an implementation for this.

## v1.4 - Serialization Type Key Overrides & Several Fixes

Changelog:

### Added

* All serialization frameworks can now define a serialization type key override through the `KeyOverride` property on the attribute. This allows to set or infer a type based on a different or already present value in the data. The XML serialization can also define whether the type information should be saved as a child element rather than an attribute using the `SetAsElement` property on the `XmlType` attribute.
* JSON, HTTP body and Photon WebRPC serialization frameworks now also have support for (de)serializing structs.
* A `NullValueProcessor` class for dealing with `null` data during deserialization. This processor will assign a default or null when the value to deserialize is null. This processor is added to every pre-defined serialization definition in the toolkit. This also fixes issue [#6](https://github.com/juniordiscart/ImpossibleOdds-Toolkit/issues/6).

### Updated

* The `HttpMessageHandle` is updated to cope with the deprecated properties of the `UnityWebRequest` class set in Unity 2020.2. This gets rid of the warning messages in newer versions of Unity.
* The default nested message configurator classes in `HttpMessenger` and `WebRpcMessenger` have most of their methods and fields defined as virtual and/or protected, allowing for simple override behaviour without a full custom implementation.
* Loosened the type restriction for Type-defining attributes in several serialization frameworks. Instead of just instances of type `string`, instances of `object` are now accepted. This allows for other kinds of values to serve as type identifiers, e.g. enums.
* All pre-defined serialization processors now require the `targetType` parameter of their `Deserialize` method to be non-null.
* The `InvokeResponseCallback` method in the Weblink utilities framework now takes an additional generic parameter to reliably retrieve the callback method. This also fixes issue [#7](https://github.com/juniordiscart/ImpossibleOdds-Toolkit/issues/7).

### Fixed

* The type verification check of a value against generic type arguments of a list or dictionary would fail for values that were not null. See issue [#4](https://github.com/juniordiscart/ImpossibleOdds-Toolkit/issues/4).
* All registered targeted callback methods were called when a message completed instead of only the matching ones to the response. See issue [#5](https://github.com/juniordiscart/ImpossibleOdds-Toolkit/issues/5).
* The `ExactMatchProcessor` would have an unhandled scenario where it would attempt to set the wrong kind of data during deserialization.

### Removed

* The `InvokeIfNotNull` delegate extension function with dynamic set of parameters.

## v1.3 - Multi-Named Injections & Small Optimizations

Changelog:

### Added

* The global dependency injection scope can now be disabled to inject loaded scenes automatically. This prevents the scene from being scraped for injectable components when activated, and can help in reducing loading times of larger scenes. This can be toggled in the Impossible Odds section of the project's preferences panel.

### Updated

* The `Inject` attribute can now be placed multiple times on a member, allowing for different named context to inject the same member.

### Improved

* The `Log` class has now multiple overloads for each log function that can take up to three parameters, similar to the `String.Format` overloads, to minimize the amount of memory allocations that would otherwise occur from creating the list of parameters.

## v1.2 - Photon WebRPC Support & Tool Interoperability

**Note: this release contains minor breaking changes regarding the JSON tool. Please check the 'Renamed' and 'Removed' entries in the changelog below.**

Changelog:

### Added

* Photon WebRPC support. Check the Photon - WebRPC Extensions section in the documentation to read all the details.
* A utility for creating and appending URL parameters. This can be found in the new static `UrlUtilities` class in the `ImpossibleOdds.Http` namespace.
* The `HttpBodySerializationDefinition` now supports enum aliases and saving type information and brings it on par with the supported features by the JSON tool.
* The `HttpMessenger` and `WebRpcMessenger` can switch their internal message processing. This allows for reusing other serialization tools found in this toolkit. More information can be found in the HTTP and WebRPC documentation pages.
* Request and response messengers can now check how many pending requests are left by checking the `Count` property.
* Several serialization definitions can set a different type resolve key by setting the `TypeResolveKey` property.
* Introduced the `IHttpStructuredResponse` interface as a replacement for the `IHttpJsonResponse` interface.

### Improved

* Request and response messengers no longer throw an exception when attempting to send an already pending request again. Now, the current handle is returned instead.
* Tightened the type parameter restriction for the `ResponseCallback`, `ResponseType` attributes. An explicit exception is now thrown when an incompatible type is provided.

### Updated

* The `InvokeIfNotNull` extension method with flexible parameter list has been marked obsolete because of its unintentional fallback for otherwise invalid delegate invocations.
* The `IHttpJsonResponse` interface is marked obsolete as the name does not fully cover the extends of where the interface should be applied. Implement the `IHttpStructuredResponse` interface instead.
* The `JsonProcessor` now accepts an optional instance of `JsonOptions` for all of its serialization and deserialization methods. If a custom serialization definition is defined, it will use those data structures instead of the predefined types by the processor itself.
* The default logging level of the `Log` utility is now set to the 'info'-level when the toolkit detects no logging level has been set before.
* The example scenes for the JSON and XML tools now have their data loaded from a text asset instead of being hardcoded in the example code.
* The documentation of the HTTP, JSON and XML topics have been updated to contain more concrete examples as well as a complete code example at the end.
* Additional documentation for updated tools and features.

### Fixed

* Deserializing a CData section in a pretty-printed XML document would fail as the preceding whitespace characters were seen as a first node in the internal XML document representation.

### Renamed

* `JsonDefaultSerializationDefinition` → `JsonSerializationDefinition`.

### Removed

* The abstract generic `JsonSerializationDefinition<TJsonObject, TJsonArray>` class.
* The generic `Deserialize<TJsonObject, TJsonArray>` overload method on the `JsonProcessor`.

## v1.1 - XML Support & Serialization Performance

**Note: this release contains breaking changes! Check the 'Removed' and 'Renamed' entries in the changelog below.**

Changelog:

### Added

* XML serialization support. Check the XML section in the documentation to read all the details.
* Support for (de)serializing properties of objects instead of only fields.
* Enum alias caching for faster retrieval during (de)serialization.
* Support for aliases on enums decorated with the `System.Flags` attribute.
* A generic `Serialize` method on the `Serializer` class, for immediately receiving the typed result.
* Required fields in JSON or XML can now enable the `NullCheck` property to perform a value check as well. When the value in the source data is null, it will stop the deserialization process.

### Improved

* Serialization of Unity primitive values (`Vector3`, `Color`, etc.) can be modified with a preferred processing method, e.g. as a JSON object versus JSON array, or using XML elements versus XML attributes. This can be configured globally in the Impossible Odds project settings window, and per serialization definition.
* Serialization and deserialization of custom objects have improved memory usage by skipping several intermediate steps.
* HTTP and JSON serialization definitions now use instances of `ArrayList` instead of `List<object>` to skip the generic type checking steps.
* Objects requesting a serialization callback can now have an optional parameter of type `IProcessor` to get some context of what is processing the object.
* The `SerializationUtilities` class now contains clearly defined functions and descriptions.
* Exceptions thrown during serialization have a more clear description of what might have gone wrong.
* The JSON example scene includes more logging and made the JSON output interactable to experiment with the contents.

### Fixed

* Enum alias deserialization issue.

### Removed

* Several unused interfaces in the `ImpossibleOdds.Serialization` namespace.
* Several abstract classes in the `ImpossibleOdds.Serialization` namespace that would 'glue' several unrelated classes together.

### Renamed

* Several dependency injection related classes and interfaces:
	* `IDependencyContext` → `IDependencyScope`
	* `DependencyContext` → `DependencyScope`
	* `GlobalContextInstallerAttribute` → `GlobalScopeInstallerAttribute`
	* `GlobalDependencyContext` → `GlobalDependencyScope`
	* `HierarchyDependencyContext` → `HierarchyDependencyScope`
	* `SceneDependencyContext` → `SceneDependencyScope`
	* `IDependencyContextInstaller` → `IDependencyScopeInstaller`
	* `AbstractDependencyContextBehaviour` → `AbstractDependencyScopeBehaviour`

## v1.0.2 - Extensions & Fixes

**Note: this release contains a breaking change! Check the 'Renamed' entries in the changelog below.**

Changelog:

### Added

* DependencyContainerExtensions collapsing frequently chained methods into a single call.

### Fixed

* The global dependency context was only injected in the scene's root game objects. Now their children are processed as well.

### Renamed

* `FunctorBinding` → `GeneratorBinding`. The file and documentation already used the right name, but the actual class did not reflect this yet. Note: this is a breaking change!

## v1.0.1 - Improved Documentation & Combined Package

Changelog:

### Added

* A combined documentation file in the package.
* The examples to the package.

### Improved

* Documentation and added some more flavor to the Core Utilities description.

### Updated

* The string extension functions to throw an ArgumentException instead of an ArgumentNullException if the string argument is empty or just white space characters.

## v1.0 - Initial Release

The first release of the Impossible Odds - C# Unity Toolkit!

The following features are included in this first release:

* Core utilities
* Dependency Injection
* Runnables
* JSON serialization
* HTTP communication

[Logo]: ./Docs/Images/ImpossibleOddsLogo.png
