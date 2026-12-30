# ![Impossible Odds Logo][Logo] C# Toolkit - Changelog

You'll find the full update history of this toolkit below. This might be useful for checking breaking changes.

**General note about installing updates**: it is recommended that you remove the current installed package first before updating to a newer one. Some files may have been deleted or moved, which may cause conflicts or compilation errors. The default location for this package in your Unity project is at `Assets/Impossible Odds/Toolkit`.

## v2.0 - Serialization Rework, Injection Tracing & Robustness

Version 2.0 is a major update with many breaking changes. It requires **Unity 6.0 or newer**. Remove the previous version of this toolkit before installing this one.

Since this update touches every feature, the changes are grouped per feature below.

Changelog:

### General

#### Added

* Added an agent skill that teaches AI coding assistants how to use the toolkit's dependency injection, Runnables, state machines, Weblink, HTTP, Photon WebRPC, Addressables, JSON, XML, serialization framework and core utilities. It ships with the package, and the new AI Coding Assistants section of the Impossible Odds project settings copies it to the project's `.agents/skills` folder, and optionally to `.claude/skills` for Claude Code.
* The toolkit's attributes now keep what they mark in builds with managed code stripping, without a `link.xml` file. Before, stripping could remove a property setter, parameterless constructor, serialization callback, injected constructor, method or property, or a sub-type declared through type information on itself, all of which are only reached through reflection. Most of these then failed silently, e.g. leaving a value at its default. A type marked as an object or array keeps the type and its parameterless constructor; marked members, callbacks and type information keep their target. The attributes derive from the new `ImpossibleOdds.Internal.PreserveAttribute` for this, which isn't meant to be used directly. A sub-type that only inherits such an attribute from its base class needs its own to keep its constructor.

#### Updated

* **Breaking**: the minimum Unity version is now Unity 6.0.
* **Breaking**: the `string.Format`-style constructors of all toolkit exceptions, and the format overloads of `Log.Info`, `Log.Warning` and `Log.Error`, were removed. Use string interpolation instead. Disabled log calls don't build their message.
* Types with static fields are marked with `[NoAutoStaticsCleanup]` on Unity 6.5 and newer, which silences the statics analyzer warnings (UAL0010 and UAL0013) in projects that disable domain reloading. Each of these fields holds a cache or constant data, or is reset by the toolkit itself at the start of every Play Mode session.

### Arena Demo

#### Added

* Added the Arena Demo, a small top-down arena shooter that replaces all previous sample scenes. It shows the core utilities, dependency injection, Runnables, state machines, JSON and XML working together in one game, and its Under the Hood overlay (F1) shows them live while it runs. It works with the Built-in render pipeline, URP and HDRP, and with both the Input Manager and the Input System package. See the new [Arena Demo][ArenaDemo] documentation page.
* The demo's UI uses the Inter font, which is included with its licence, the SIL Open Font License 1.1.

#### Removed

* **Breaking**: removed the previous sample scenes and their scripts (Core, Dependency Injection, Runnables, State Machines, JSON, XML, HTTP and Photon WebRPC), together with the `ImpossibleOdds.Toolkit.Samples` and `ImpossibleOdds.Examples.Photon.WebRpc` assemblies. The documentation of HTTP and Photon WebRPC holds complete code examples.

### Core

#### Added

* Added `IsNullOrEmpty` extension functions for `HashSet<T>` and `Stack<T>`.
* Added the `TryFind` list extension, and a `TryFindIndex` overload for arrays.
* Added `ImpossibleOddsException(string, Exception)` constructors, so the original exception can be kept as inner exception.
* Added `TypeReflectionUtilities.GetLoadableTypes`, which skips the types of an assembly that fail to load.

#### Updated

* **Breaking**: `IProjectSetting.DisplayGUI` was replaced by `CreateUI`, which returns a `VisualElement`. Settings also expose `Keywords` for search and a `Changed` event. Subclasses of `AbstractSingleSetting` implement `ToggleLabel` and `GetDescription` instead of drawing their own controls.
* `PurgeDelegatesOf` now walks the type hierarchy of an instance, and only touches static delegates and methods declared on the exact type when a `Type` is passed. Lambdas, anonymous methods and local functions are never removed, so refactoring one can't change whether it gets purged.
* Reworked the script execution order: scripts keep their current execution order value if it satisfies their rules, and are otherwise moved by the smallest amount needed. `ExecuteBefore` and `ExecuteAfter` are now also checked against `ExecuteAt` values. The attributes are inherited by subclasses, while a rule's target matches that exact type only. Conflicts and cycles log an error and change nothing.
* `ThrowIfNull`, `ThrowIfNullOrEmpty` and `ThrowIfNullOrWhitespace` mark their argument as `[NotNull]` for nullable analysis.
* The Impossible Odds project settings page is rebuilt with UI Toolkit. It now shows up when searching the Project Settings window, and the _Apply_ button is only enabled when there are changes to apply.

#### Fixed

* Fixed `TryFindIndex` throwing on null list and array elements.
* Fixed an `ExecuteBefore` or `ExecuteAfter` target that is the script itself, or that isn't a `MonoBehaviour`, logging an error and dropping the script's other rules, depending on the order of the targets. Such a target is now ignored with a warning, and the other rules still apply. The attributes no longer throw for a target that isn't a `MonoBehaviour`.
* Fixed `ThrowIfNullOrEmpty`, `ThrowIfNullOrWhitespace`, `ListExtensions.Swap` and `EnumProcessor` putting the message where the parameter name belongs, or the reverse, in the `ArgumentException` they throw. The parameter name is now in `ParamName`, and `Swap` and `EnumProcessor.Format` also report the invalid value.
* Fixed the _Exceptions_ logging level being reset to _Information_ after every recompile. A build target's logging levels are now marked as set up with the `IMPOSSIBLE_ODDS_LOGGING_CONFIGURED` define symbol, and the default levels are only added to build targets that don't have it yet.

#### Removed

* Removed the `IMemberAttributePair` and `IReflectionMap` interfaces, and several unused `TypeReflectionUtilities` methods.
* Removed the _Enable editor extensions_ project setting (the `IMPOSSIBLE_ODDS_ENABLE_EDITOR_EXT` symbol) and the _Copy asset path_ context menu item it enabled. Unity already offers this in the Project window's context menu.

### Dependency Injection

#### Added

* Added injection tracing: assign an `IInjectionTracer` to `DependencyInjector.Tracer` to follow which members received which value, from which container and registration, and which members were skipped and why. The toolkit provides the `LogInjectionTracer`, `RecordingInjectionTracer` and `CompositeInjectionTracer`.
* Added the Injection Recorder editor window (Window > Impossible Odds > Injection Recorder), to inspect injections live. It keeps recording across domain reloads and works alongside a tracer you've set yourself.
* Dependency containers record where each binding was registered (file and line). The `Register` methods fill this in automatically.
* Added a `Name` and `TryGetBindingOrigin` to dependency containers. The predefined scopes name their containers.
* Added a project setting to disable the automatic initialization of the global dependency scope (`IMPOSSIBLE_ODDS_DEPENDENCY_INJECTION_DISABLE_GLOBAL_SCOPE_INITIALIZATION`). Create it yourself with `GlobalDependencyScope.Initialize()`; it is also created when `GlobalScope` is accessed for the first time. `GlobalDependencyScope.Exists` tells whether it has been created already.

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
* Fixed an `[Inject]` property not being injected when a derived type overrides it with only a getter. It's now injected through the setter of the property it overrides.
* Fixed the injection id extension methods accepting an id of only whitespace, which the injector then refused, after `AddComponentAndInject<T>` had already added the component. Such an id is now refused up front, and the scene and hierarchy scopes treat it as no id.
* Fixed constructor injection considering constructors of base types.
* Fixed an endless loop when injecting objects.
* Fixed the global dependency scope of a previous Play Mode session staying alive, and injecting loaded scenes, when domain reloading is disabled.
* Fixed a value assigned to `GlobalDependencyScope.AutoInjectLoadedScenes` carrying over into the next Play Mode session when domain reloading is disabled. It's set back to its default at the start of every session.

### Runnables

#### Added

* Added `GlobalRunner.Exists`, to check for the global runner during shutdown without creating one.
* Added `UpdateCount`, `FixedUpdateCount` and `LateUpdateCount` to runners, the number of runnables registered for each kind of update.
* A `GlobalRunner` placed in a scene by hand is now used as the global runner.

#### Updated

* Runnables can be added and removed during an update. A removed runnable isn't called anymore, while an added runnable is first called on the next update.
* Runners are only created in Play Mode and not while the application is quitting. Adding a runnable to a destroyed runner throws a `RunnablesException`.

#### Fixed

* Fixed an exception in a single runnable stopping the other runnables from being updated.
* Fixed a `SceneRunner` created for a non-active scene registering under the active scene.
* Fixed a destroyed `SceneRunner` removing the registration of another runner, and throwing too early while its scene unloads.
* Fixed a second `SceneRunner` in a scene throwing a `RunnablesException` and staying alive, unused. Like a second `GlobalRunner`, it logs a warning and removes itself.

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

### Serialization

#### Added

* Added the `SerializationContext`, which holds the serialization definition, a cancellation token and the maximum nesting depth (256 by default). Deeply nested data or an object graph with a cycle throws a `SerializationException` instead of overflowing the stack.
* Added type information support for sequence-based (array) data structures.
* A type resolution attribute can now also be placed on a sub-type, pointing back to its base type. This allows types in other assemblies to extend a base type's type information.
* Added support for `Nullable<T>` values.
* Added the `Format` property to the `EnumProcessor`, and the `PreferStringSerialization` property to the `DateTimeProcessor`.
* Added `SerializationUtilities.ClearCaches` and the `CachesCleared` event, for assemblies loaded at runtime.
* Added `ParallelProcessingExtensions`, for custom data processors that wish to process in parallel.
* Added the `ISerializationConfigurationProvider` interface, for definitions to expose their lookup and sequence configurations. The JSON, HTTP body and Photon WebRPC body definitions implement it.
* Added the `IPAddressProcessor` and `IPEndPointProcessor`, to (de)serialize `IPAddress` and `IPEndPoint` values as strings. They are part of the JSON, XML, HTTP and Photon WebRPC definitions.
* Added the `AnonymousTypeObjectProcessor`, to serialize instances of anonymous types, e.g. `new { id = 5 }`, as a dictionary-like data structure. It is part of the JSON, HTTP body and Photon WebRPC body definitions. The resulting data can be deserialized into a dictionary or a type with matching members, but not into the anonymous type itself.
* Added `SerializationUtilities.IsAnonymousType`.
* Added null value handling: the `NullValueHandling` enum, the `INullValueHandlingFeature` and `NullValueHandlingFeature`, and the `INullValueHandlingParameter` interface for member attributes. Members with a `null` value are written (`Include`, the default) or left out (`Ignore`), per definition or per member. Required members, list entries and dictionary values are always written.
* Added the `TimeSpanProcessor`, to (de)serialize `TimeSpan` values as a string in the constant format (`"c"`), e.g. `"1.02:03:04.5000000"`, or as a number of ticks. Like the `DateTimeProcessor`, it has the `Format` and `PreferStringSerialization` properties. It is part of all serialization definitions.

#### Updated

* **Breaking**: an exception thrown by one of your own methods while (de)serializing, i.e. a serialization callback or the getter or setter of a serialized property, is now reported as a `SerializationException` with that exception as its `InnerException`, rather than as a `TargetInvocationException` (or a `JsonException` when writing JSON). An `OperationCanceledException` or `SerializationException` it throws is passed on as is. Together with the JSON and XML changes, only a `SerializationException` and the format's own exception can come out of (de)serializing with the JSON or XML processor.
* **Breaking**: a new instance of a class is now created with its parameterless constructor, public or not, so that its field initializers provide the values missing in the data, as in Unity's serializer and Json.NET. Before, every class was created without running a constructor or field initializers, leaving missing members at `0` or `null`. Classes without a parameterless constructor are still created that way. An exception thrown by the constructor is reported as a `SerializationException` with that exception as its `InnerException`.
* **Breaking**: serialization definitions were reworked. The `IndexDefinition`, `LookupDefinition` and `IndexAndLookupDefinition` base classes and the `*Support` interfaces were replaced by configuration and feature objects set on the data processors (`ILookupSerializationConfiguration`, `ISequenceSerializationConfiguration`, `ICallbackFeature`, `IEnumAliasFeature`, `IRequiredValueFeature`, the type resolution features and `IParallelProcessingFeature`).
* **Breaking**: data processors only implement `TrySerialize`/`TryDeserialize`, which receive a `SerializationContext`, and no longer take a definition in their constructor. Processor options are now properties.
* **Breaking**: `Serializer.Serialize` and `Serializer.Deserialize` take a `SerializationContext` instead of a definition.
* **Breaking**: renamed `IIndexParameter` to `ISequenceParameter`, `IIndexTypeObject` to `ISequenceTypeObject`, `ITypeResolveParameter` to `ITypeResolutionParameter`, `ILookupTypeResolveParameter` to `ILookupTypeResolutionParameter`, `SerializationUtilities.InsertInSequence` to `InsertInList`, `SequenceCollectionTypeInfo` to `ListCollectionTypeInfo` and `LookupCollectionTypeInfo` to `DictionaryCollectionTypeInfo`.
* **Breaking**: renamed the `PrimitiveProcessingMethod` values to `Sequence` and `Lookup`.
* **Breaking**: a `null` value can't be deserialized into a type that can't hold it, e.g. an `int`, and throws a `SerializationException` instead of becoming the default value. This applies to members, list entries, dictionary values and the components of Unity types (e.g. `{"x":null}` for a `Vector3`) in all formats. The `NullValueProcessor` throws for such types.
* **Breaking**: a required member with `NullCheck` enabled throws when it's serialized with a `null` value, rather than writing data that fails its own check when read.
* A member missing from the data no longer logs a warning. Mark members as required to have their presence checked.
* The `PrimitiveTypeProcessor` only performs conversions without loss of data, and throws otherwise, e.g. when deserializing a fractional number into an integer member.
* `DateTime` values are serialized in the ISO 8601 round-trip format. The previous format can still be read.
* When the `Format` of the `DateTimeProcessor` is set, values that don't match it are still read in any format the format provider accepts, instead of throwing. The round-trip formats (`"o"` and `"O"`) keep the kind of the value, and also accept values without fractional seconds.
* `Version` values are serialized with all of their components.
* `SerializationUtilities.PostProcessValue` takes an optional format provider, and throws a `SerializationException` when a value can't be converted.
* Parallel processing keeps the order of the elements, only kicks in for 64 elements or more, and no longer nests. It remains disabled by default.
* The reflection caching was rewritten, and fewer allocations are made while (de)serializing.
* Deserializing onto an existing list or dictionary replaces its contents, rather than merging the data with them. Previously, a list kept the entries past the end of the data, e.g. `[1, 2, 3]` with `[9]` became `[9, 2, 3]`, and a dictionary kept the keys not in the data. An array keeps its size and has its remaining entries reset to their default value. A read-only target, or an array too short for the data, throws a `SerializationException` before anything is changed. This applies to JSON and XML alike.

#### Fixed

* The `StringProcessor` refused a `Guid`, `TimeSpan`, `DateTimeOffset` or other `IFormattable` value for a `string` target, e.g. in a dictionary built in code, while it accepted numbers and `SerializationUtilities.PostProcessValue` converted them. Such values are now converted to their text with the invariant culture.
* A processor that failed with an exception other than one of this toolkit, e.g. a processor of your own throwing an `InvalidOperationException`, let that exception out as is when deserializing JSON and XML and serializing XML, and wrapped it in a `JsonException` when serializing JSON. The `Serializer` now reports it as a `SerializationException`, with the original exception as its `InnerException`, so that only exceptions of this toolkit come out of the JSON and XML processors. Exceptions of this toolkit, and cancellations, pass through as is.
* A `double` too large for a `float`, e.g. a JSON number of `1e40` for a `float` member, became infinity without an error, as .NET's conversion doesn't check for overflow. Such data could be loaded, but not saved again, as JSON can't represent infinity. It now throws a `SerializationException`, like a value too large for any other numeric type. A value that is infinite already stays infinite, and a value too small for a `float` still becomes zero.
* A `char` value was read as its character code when deserializing to an enum, e.g. `'A'` became the undefined value 65, and `SerializationUtilities.IsNumericIntegralType` reported `char` as a numeric type. A `char` isn't a number, so it's now refused with a `SerializationException`, and `IsNumericIntegralType(typeof(char))` returns false.
* Fixed the processors for Unity types (`Vector3`, `Quaternion`, `Color`, etc.) throwing when a sequence configuration creates fixed-size arrays. They now fill the sequence by index.
* Fixed `DecimalProcessor` reading decimal strings in the current culture, which misread or rejected them on systems with a comma as decimal separator (e.g. `1.5` became `15`). They are now read with the invariant culture, which they are written with.
* Fixed `DateTimeProcessor` writing values with a custom `Format` in the current culture, while reading them in the invariant culture, which mixed up days and months on some systems.
* Fixed `JsonTypeIndex` attributes with an `IndexOverride` past the last member throwing an `ArgumentOutOfRangeException`. The sequence now has room for every type marker.
* Fixed an object without members being serialized to a sequence with a single `null` value when the sequence configuration creates fixed-size arrays.
* Fixed the lookup processors for Unity types throwing when the lookup configuration creates a dictionary with typed values, e.g. strings. The components are now converted, like in the sequence processors.
* Fixed the processors for Unity types reading components from strings in the current culture. They now use the invariant culture.
* Fixed a failure during parallel processing being thrown as an `AggregateException`, which `catch (SerializationException)` handlers missed and which hid the reason in JSON error messages. The original exception is now rethrown, the one of the first failing item, the same as when processing sequentially. The remaining items after a failure are no longer processed.
* Fixed `SerializationUtilities.PostProcessValue` converting a list or dictionary to a string by writing its type name, e.g. ``System.Collections.Generic.Dictionary`2[System.String,System.String]``. It now throws a `SerializationException`.
* Fixed the processors for Unity types throwing a raw `FormatException` or `OverflowException` when a component isn't a number or doesn't fit, e.g. `300` for a `Color32` channel. They now throw a `SerializationException`.
* Fixed the processors for `Vector2Int`, `Vector3Int` and `Color32` rounding components with a fraction, e.g. `1.7` read as `2`, while a plain `int` or `byte` member refuses them. Components are now read like members of their type, so a fraction throws a `SerializationException`.
* Fixed the `PrimitiveTypeProcessor` throwing a raw `FormatException`, `OverflowException` or `InvalidCastException` for a value that isn't a valid number or doesn't fit, e.g. `"abc"` or `300` for a `byte`. It now throws a `SerializationException`.
* Fixed members and values typed as a list or dictionary interface (`IList<T>`, `ICollection<T>`, `IEnumerable<T>`, `IReadOnlyList<T>`, `IReadOnlyCollection<T>`, `IDictionary<TKey, TValue>`, `IReadOnlyDictionary<TKey, TValue>`) being written but not read back. They are now created as a `List<T>` or `Dictionary<TKey, TValue>`, in JSON and XML alike.
* Fixed the `SequenceTypeResolutionFeature` accepting a negative index, which only failed later with an unclear error while (de)serializing. Its constructor now throws an `ArgumentOutOfRangeException`.
* Fixed `DateTime` values written as a number losing their kind: they were read back as `Unspecified`, so converting them gave a different moment in time. They're now written in their binary form (`DateTime.ToBinary`), which keeps the kind. For values of an unspecified kind that number equals their ticks, and existing tick values are read as before.
* Fixed the `DateTimeProcessor` and `TimeSpanProcessor` reading booleans, characters and numbers with a fraction as ticks, e.g. `true` as 1 tick and `1.5` as 2 ticks. Only whole numbers are read now.
* Fixed the `IPAddressProcessor` and `IPEndPointProcessor` accepting shorthand IPv4 forms, e.g. `"1.2"` read as `1.0.0.2`, hexadecimal parts, and leading zeros read as octal, e.g. `"010.0.0.1"` read as `8.0.0.1`. IPv4 addresses are now only read in their full form. The `IPAddressProcessor` now ignores surrounding whitespace, like the `IPEndPointProcessor`.
* Fixed the `Format` property of the `GuidProcessor` rejecting an empty string and the lower case formats, which .NET accepts. Invalid formats now throw an `ArgumentOutOfRangeException` with the value and a proper message, and a value that can't be parsed is named in the `SerializationException`.
* Fixed an empty string being read as the first enum value without an alias. It now throws a `SerializationException`.
* Fixed numbers that don't fit in an enum's underlying type being cut off, e.g. `300` read as `44` for an enum based on `byte`. They now throw a `SerializationException`, like for other integral types.
* Fixed combinations of values, e.g. `"Red, Green"`, being accepted for enums that aren't marked with the `Flags` attribute. They now throw a `SerializationException`.
* Fixed a callback parameter of type `object` receiving the processor rather than the data. It now receives the data structure the object is processed to or from, e.g. the `IDictionary` in JSON or the `XElement` in XML. Parameters of type `IProcessor` are unaffected.
* Fixed type information at the default index (`JsonTypeIndex`, `HttpTypeIndex`, `WebRpcTypeIndex`) or default key silently sharing its place with a member, which made the member's value decide the type, or the type information overwrite a `null` member. This now throws a `SerializationException` naming the member. Pointing an `IndexOverride` or `KeyOverride` at a member is still allowed, as that member holds the type information.
* Fixed list and dictionary types without a parameterless constructor, e.g. `ReadOnlyCollection<T>`, failing with a `MissingMethodException`. They are no longer accepted by the sequence and lookup processors, and the `SerializationException` that follows names the cause.

#### Removed

* Removed the `FormatProvider` property from `ISerializationDefinition` and the built-in definitions (JSON, XML, HTTP and WebRPC). It was only followed by part of the processors, and a culture other than the invariant one produced data that other readers misread without an error. All conversions now use the invariant culture.
* Removed `ProcessorExtensions` (`ThrowIfCantSerialize` and `ThrowIfCantDeserialize`).
* Removed the `ISerializableField`, `ISerializableProperty` and `ISerializableMethod` interfaces.

### JSON

#### Added

* Added the `JsonTypeIndex` attribute, to save type information in objects serialized as a JSON array.
* Added `JsonOptions.MaxDepth` to limit the nesting depth when reading and writing JSON.
* Added an optional `CancellationToken` to all asynchronous (de)serialization methods.
* Nullable members, and the `sbyte`, `ushort`, `uint`, `ulong` and `float` types, are now written as JSON values directly.
* Added support for `TimeSpan`, `IPAddress` and `IPEndPoint` values, and for serializing instances of anonymous types as JSON objects.
* Added the `NullValueHandling` property to the `JsonSerializationDefinition` and the `JsonField` attribute, to leave out members with a `null` value.

#### Updated

* **Breaking**: when one of your objects can't be serialized, e.g. a required member with `NullCheck` is `null` or a type has no processor, the `SerializationException` is thrown as is, rather than wrapped in a `JsonException`. This matches deserialization: a `SerializationException` means the data doesn't fit your objects, a `JsonException` that the JSON text itself is invalid or can't represent a value.
* **Breaking**: untyped JSON arrays are now deserialized to `List<object>` instead of `ArrayList`. Untyped numbers become an `int`, `long`, `ulong` or `double`.
* **Breaking**: the JSON reader is now strict RFC 8259: comments, trailing commas, empty input, trailing content, unescaped control characters, invalid escapes, malformed numbers and duplicate keys throw a `JsonException`.
* **Breaking**: renamed the `TypeResolveKey` property of the `JsonSerializationDefinition` to `TypeResolutionKey`. Changing it while data is being (de)serialized with the same definition can have unexpected results.
* Serializing `NaN` or infinity throws a `JsonException` instead of writing invalid JSON.
* Numbers are written and read culture-invariant, and floating point values are written with the fewest digits that still round-trip.
* Reading an integer no longer allocates a string for its text.
* A `JsonException` keeps the original exception as inner exception.
* Deserializing into an object skips the JSON members it doesn't consume. With a custom serialization definition, this requires the definition to implement `ISerializationConfigurationProvider`; otherwise all data is read.
* JSON objects and arrays are read using the lookup and sequence configurations of the serialization definition, when it provides them.

### XML

#### Added

* `XmlPrimitiveTypeProcessor`: the primitive type processor of the XML serialization definitions, which also reads infinity as `INF` and `-INF`.
* Null members, list entries and dictionary values are written with `xsi:nil="true"` and read back as null. This includes `XmlListElement` and `XmlCData` members.
* Any non-empty dictionary key is now supported. Keys that aren't valid XML names are encoded with `XmlConvert.EncodeLocalName`.
* Added an optional `CancellationToken` to all asynchronous (de)serialization methods.
* Added the `XmlList` attribute, to (de)serialize your own list types. Their entries are named after its `EntryName`, and their members marked with `XmlAttribute` are written as attributes of the list element. Handled by the new `XmlCustomSequenceProcessor`.
* Added `NestedEntryNames` to the `XmlListElement` attribute, to name the entries of nested lists, e.g. `List<List<int>>`, on each level of nesting, and a constructor that takes the element name and entry names. A level without a name keeps the names its entries are written with, and accepts any name when reading.
* Added support for `TimeSpan`, `IPAddress` and `IPEndPoint` values.
* Added the `NullValueHandling` property to the `XmlSerializationDefinition` and the `XmlElement`, `XmlListElement` and `XmlCData` attributes, to leave out members with a `null` value instead of writing a nil element.

#### Updated

* **Breaking**: the root element's name is now checked when deserializing. It must be the name serializing gives it, i.e. the `RootName` of the `XmlObject` attribute or the type's name, or that of a sub-type when the data holds type information for one. A different name throws a `SerializationException`, where before any root element was read into the target type. Data written before renaming a root type or changing its `RootName` no longer loads, unless the `RootName` is set to the old name.
* **Breaking**: text that isn't valid XML, an invalid XML name and a character that XML can't hold now throw the `XmlException` of this toolkit, rather than the `XmlException` of `System.Xml` or an `ArgumentException`. The original exception is kept as its `InnerException`.
* **Breaking**: missing required values, `null` values for required members with `NullCheck` or for types that can't hold `null` (including `xsi:nil` on a Unity type component), and an object to serialize without the `XmlObject` attribute now throw a `SerializationException` instead of an `XmlException`, as in the other formats. An `XmlException` is kept for invalid XML and for what XML can't represent, e.g. a `null` value for a required attribute.
* **Breaking**: renamed `XmlSerializationDefinition.XmlSchemaURL` to `XmlSchemaUrl`.
* **Breaking**: renamed the `XmlPrimitiveProcessingMethod` values to `Attributes` and `Elements`.
* Type information is now inserted the same way as in JSON: sub-types without their own type marker are written with the marker of their closest ancestor.
* Deserializing skips the elements and attributes the target type doesn't consume, including list entries not named after their `EntryName`.
* Null `XmlAttribute` members are left out of the XML, as an attribute can't represent null. A required one throws instead.
* Members missing in the XML are left untouched when deserializing into an object.

#### Fixed

* Valid CDATA whose data doesn't fit the member, e.g. a serialized `int[]` for a `string[]` member, threw an `XmlException`. It now throws a `SerializationException`, as the XML itself is fine. CDATA that isn't valid Base64 still throws an `XmlException`.
* An infinite `float` or `double` was written as `INF` or `-INF`, the notation of XML Schema, but couldn't be read back, as only .NET's `Infinity` notation was understood. Both are now read.
* Fixed `float` values being widened to `double` before they were written, e.g. `0.8f` written as `0.800000011920929`. They're now written as the shortest text that reads back to the same value.
* Fixed Unity types (`Vector2Int`, `Color32`, etc.) throwing a raw `FormatException` or `OverflowException` when a component isn't a valid number for its type, e.g. a fraction for a `Vector2Int`. They now throw a `SerializationException`.
* Fixed missing `XmlRequired` members not throwing.
* Fixed XML dictionaries, Unity types and `Nullable<T>` values not round-tripping.
* Fixed `XmlCDataProcessor` throwing a `FormatException` for CDATA content that isn't valid Base64. It now throws an `XmlException`.

### HTTP

#### Added

* Added the `HttpTypeIndex`, `HttpHeaderObject`, `HttpUrlObject`, `HttpHeaderRequired` and `HttpUrlRequired` attributes.
* Added serialization callbacks for header and URL parameter objects.
* Added the `ResponseCode`, `Error` and `IsStopped` properties to `HttpMessageHandle`, which remain available after the web request is disposed. `HttpMessageHandle` now implements `IDisposable`.
* Added the `ProcessingException` property to `HttpMessageHandle`, and the `HttpMessenger.JsonContentType` constant.
* Added `DELETE` requests with the `IHttpDeleteRequest` interface. Their response body is kept.
* Added `multipart/form-data` `POST` requests with the `IHttpMultiPartPostRequest` interface, e.g. to upload files.
* Added support for `TimeSpan`, `IPAddress` and `IPEndPoint` values in request and response bodies, headers and URL parameters, for `decimal` values in headers and URL parameters, and for instances of anonymous types in request bodies.
* Added the `NullValueHandling` property to the `HttpBodySerializationDefinition` and the `HttpBodyField` attribute, to leave out body members with a `null` value.

#### Updated

* **Breaking**: renamed the `HttpURLField` attribute to `HttpUrlField` and `HttpURLSerializationDefinition` to `HttpUrlSerializationDefinition`, following the `Url` casing used elsewhere, e.g. `UrlUtilities`. The other URL types added in this version follow it as well, e.g. `HttpUrlObject` and `OnHttpUrlSerializing`.
* **Breaking**: renamed the `TypeResolveKey` property of the `HttpBodySerializationDefinition` to `TypeResolutionKey`.
* **Breaking**: the HTTP messenger owns the `UnityWebRequest` of a request and disposes it after notifying callbacks and events. The `WebRequest` property of a handle is null afterwards; use `IsError`, `ResponseCode` and `Error` instead.
* **Breaking**: `POST` bodies are sent as-is, UTF-8 encoded with the `application/json` content type, instead of URL-encoded as `application/x-www-form-urlencoded` form data.
* A response that can't be processed, e.g. invalid JSON or an exception thrown by `IHttpCustomResponse.ProcessResponse`, is logged and fails the request, with `IsError` and `ProcessingException` set on its handle.
* Headers and URL parameters with a `null` value are left out.
* `UrlUtilities.ExtractUrlQueryParameters` unescapes the keys and values, and ignores the fragment of the URL.

#### Fixed

* Fixed `HttpUrlLookupConfiguration` using the header attributes instead of the URL attributes.
* Fixed a failed HTTP send leaving its handle pending.
* Fixed a stopped or re-sent HTTP request notifying the wrong handle.
* Fixed a response that couldn't be processed leaving its request without any notification, or making `SendRequest` throw when the request completed right away.
* Fixed a `null` header value making `SendRequest` throw, and the web request not being disposed when generating the headers failed.
* Fixed a URL parameter with a whitespace value throwing, and URL parameters being appended after the fragment of the URL.
* Fixed a URL parameter with an empty value being left out, while an empty header value was sent. It's now written as `name=`, and only `null` values are left out, for both. This applies to WebRPC URL parameters as well.
* Fixed `decimal` values throwing in request and response bodies. Fixed headers and URL parameters of an unsupported type, e.g. a `decimal`, `IPAddress` or `Vector3`, being written as ``System.Collections.Generic.Dictionary`2[System.String,System.String]``. `decimal`, `IPAddress` and `IPEndPoint` values are now supported, and other unsupported values throw a `SerializationException`.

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

#### Fixed

* Fixed a callback object that was removed while the callbacks of a message were being invoked, e.g. by another callback object, still being notified of that message.

### Photon - WebRPC

#### Added

* The `WebRpcField` attribute can be used without a key, in which case the member's name is used, and can be placed on properties as well as fields.
* Added an opt-in `Timeout` to the `WebRpcMessenger`. Timed-out requests fail with a null response and have `IsTimedOut` set on their handle.
* Added the `onWebRpcError` event, raised when Photon reports a WebRPC error that can't be tied to a request, i.e. any non-zero return code.
* Added the `ResultCode` and `ProcessingException` properties to `WebRpcMessageHandle`.
* Added the `WebRpcTypeIndex`, `WebRpcUrlObject` and `WebRpcUrlRequired` attributes, and URL parameter serialization callbacks.
* Added support for `TimeSpan` values in request and response bodies and URL parameters, and for `decimal`, `IPAddress` and `IPEndPoint` values in URL parameters.
* Added the `NullValueHandling` property to the `WebRpcBodySerializationDefinition` and the `WebRpcField` attribute, to leave out body members with a `null` value.

#### Updated

* **Breaking**: the key of the `WebRpcField` attribute is a `string`, like that of `JsonField`. A key of another type was written as a string anyway, but couldn't be read back from a response, since the web service returns its data with string keys.
* **Breaking**: renamed the `TypeResolveKey` property of the `WebRpcBodySerializationDefinition` to `TypeResolutionKey`.
* **Breaking**: `WebRpcMessageHandle.SetResponse` is no longer public.
* The WebRPC assembly now depends on the Runnables assembly, used for timing out requests.
* `Dispose` stops the requests that are still pending.
* Sending a request while only connected to the Name Server throws a `WebRpcException`, since it doesn't accept WebRPC calls.
* Request identifiers are generated without using `UnityEngine.Random`, so sending requests no longer changes the game's random sequence.

#### Fixed

* Fixed Unity types (`Vector3`, `Quaternion`, `Color`, etc.) failing to serialize in WebRPC bodies when they are set to be written as arrays.
* Fixed sending a request that is still pending throwing a `WebRpcException` while Photon isn't connected. It returns the pending handle, as it does while connected, since nothing is sent.
* Fixed a response that couldn't be processed leaving its request pending forever, and its exception escaping into Photon's callback handling, which skipped the other callback targets.
* Fixed URL parameters of an unsupported type, e.g. a `decimal`, `IPAddress` or `Vector3`, being written as ``System.Collections.Generic.Dictionary`2[System.String,System.String]``. `decimal`, `IPAddress` and `IPEndPoint` values are now supported, and other unsupported values throw a `SerializationException`.

### Addressables

#### Added

* The multi-asset handles have a constructor that takes a single key, e.g. a label.
* `GameObjectLoadingHandle` and `ComponentLoadingHandle<T>` can be created from an `IResourceLocation`.
* `MultiComponentLoadingHandle<T>` has its own typed `onCompleted` event.
* `MultiAssetLoadingHandle<T>` has a protected virtual `LoadAssets` method that starts loading the assets once the resource locations are known.

#### Updated

* **Breaking**: `ComponentReference<T>` moved into the `ImpossibleOdds.Addressables` namespace.
* **Breaking**: removed the undocumented `IsReleased` property of `GenericLoadingHandle<T>`.
* Handles created from an asset reference load through the reference's runtime key, which includes its sub-object. The same reference can be used to create several handles.
* Any loading handle can be disposed while it's still loading. Its operations are released once they complete, and no completion events are invoked anymore.
* A disposed handle is done and not successful, and its result is cleared. Its `Task` is cancelled when it's disposed before loading has finished.
* The `Task` of a handle completes with the result, or the default value when loading failed. The `Task` of a multi-asset handle is available right away.
* The multi-asset handles accept any `IEnumerable<string>` of keys, and take an optional merge mode.
* A multi-asset handle no longer logs its own error when the resource locations fail to load. Addressables reports the failure.
* Handles that wrap an existing operation take over ownership of it, and release it when disposed of.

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

[ArenaDemo]: ./Docs/ArenaDemo.md
[Logo]: ./Docs/Images/ImpossibleOddsLogo.png
