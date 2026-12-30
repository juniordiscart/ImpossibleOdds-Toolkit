# Serialization framework

Namespaces: `ImpossibleOdds.Serialization` (the `Serializer`, the `SerializationContext`, definitions and utilities) and `ImpossibleOdds.Serialization.Processors` (processor interfaces and built-in processors, `PrimitiveProcessingMethod`). Assembly: `ImpossibleOdds.Serialization`.

This is the engine under JSON, XML and HTTP. Most users only need the JSON or XML reference. Read this one to support a type the formats don't handle (such as `Uri`), to change how a format processes data, to build a new format, or when you call `Serializer` directly.

## How it works

- A **serialization definition** (`ISerializationDefinition`) lists:
  - `SupportedTypes`: native types that pass through untouched;
  - ordered `SerializationProcessors` and `DeserializationProcessors`.
- Conversions (numbers in strings, dictionary keys, decimals, dates) always use the invariant culture. There's no culture setting; write a processor for culture-specific values.
- The **`Serializer`** offers each value to the processors in order. The first one whose `TrySerialize`/`TryDeserialize` returns `true` handles it. If none accepts it, a `SerializationException` is thrown.
- Processors break complex values into simpler ones and pass the parts back to the `Serializer`, along with the **`SerializationContext`** they received. The context is a small `readonly struct` passed with `in`. It holds the definition, a `CancellationToken` and the nesting depth (256 at most by default), so cycles and deep data throw a `SerializationException` instead of overflowing the stack.

```cs
SerializationContext context = new SerializationContext(new JsonSerializationDefinition());
object data = Serializer.Serialize(myObject, context);	// Dictionaries, lists and native values.
MyObject copy = Serializer.Deserialize<MyObject>(data, context);
```

In 2.0, `Serializer.Serialize` and `Deserialize` take a context. The 1.x overloads that took a definition are gone.

## Adding a custom processor

Example: support `Uri`, which no built-in definition handles. The processor turns the value into something the definition already supports and passes it on with the same context:

```cs
using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

public class UriProcessor : ISerializationProcessor, IDeserializationProcessor
{
	public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
	{
		if (!(objectToSerialize is Uri uri))
		{
			result = null;
			return false;	// Not mine: the next processor gets a chance.
		}

		result = Serializer.Serialize(uri.OriginalString, context);
		return true;
	}

	public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
	{
		if ((targetType != typeof(Uri)) || (dataToDeserialize == null))
		{
			result = null;
			return false;
		}

		string uriStr = Serializer.Deserialize<string>(dataToDeserialize, context);
		if (!Uri.TryCreate(uriStr, UriKind.RelativeOrAbsolute, out Uri uri))
		{
			throw new SerializationException($"'{uriStr}' is not a valid URI.");	// Mine, but invalid: throw instead of returning false.
		}

		result = uri;
		return true;
	}
}
```

- Return `false` only for "not my kind of value". When you accept a value but the data is invalid, throw a `SerializationException`.
- Always pass the received `context` on to the `Serializer`. Creating a new context resets the depth and loses cancellation.
- Processors are shared and may run on several threads (async and parallel processing). Keep them stateless.

Wrap an existing definition to add the processor in front:

```cs
using System;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

public class GameJsonDefinition : ISerializationDefinition, ISerializationConfigurationProvider
{
	private readonly JsonSerializationDefinition jsonDefinition = new JsonSerializationDefinition();

	public IReadOnlyList<ISerializationProcessor> SerializationProcessors { get; }
	public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors { get; }
	public HashSet<Type> SupportedTypes => jsonDefinition.SupportedTypes;
	public ILookupSerializationConfiguration LookupConfiguration => jsonDefinition.LookupConfiguration;
	public ISequenceSerializationConfiguration SequenceConfiguration => jsonDefinition.SequenceConfiguration;

	public GameJsonDefinition()
	{
		UriProcessor uriProcessor = new UriProcessor();
		SerializationProcessors = jsonDefinition.SerializationProcessors.Prepend(uriProcessor).ToArray();
		DeserializationProcessors = jsonDefinition.DeserializationProcessors.Prepend(uriProcessor).ToArray();
	}
}

// Create the definition once and reuse it.
JsonOptions options = new JsonOptions();
options.SerializationDefinition = new GameJsonDefinition();
string json = JsonProcessor.Serialize(session, options);
```

Order matters: put a specific processor before the general ones (custom object, sequence, lookup), or they claim the value first.

Implement `ISerializationConfigurationProvider` and forward the lookup and sequence configurations of the definition you build on. The JSON reader uses them to create its intermediate structures, and to know which members an existing object consumes. Without them, it uses its own structures and reads all data.

`IDeserializationToTargetProcessor` is for processors that can fill an existing instance. The built-in processors have public virtual `CanSerialize`/`CanDeserialize` hooks and protected virtual `Serialize`/`Deserialize`/`DeserializeInto` methods, so you can derive from one to change a detail.

## Building blocks for a format

A format's attributes plug into the processors through configurations and features. Look at `JsonSerializationDefinition` in the package source as the reference implementation.

- `LookupSerializationConfiguration<TMarking, TMember>` (object attribute implements `ILookupTypeObject`, member attribute `ILookupParameter`) for key-based objects, used by `CustomObjectLookupProcessor`.
- `SequenceSerializationConfiguration<TMarking, TMember>` (`ISequenceTypeObject`, `ISequenceParameter`) for index-based objects, used by `CustomObjectSequenceProcessor`.
- Features set on processors:
  - `LookupTypeResolutionFeature<T>` / `SequenceTypeResolutionFeature<T>`: type information;
  - `CallBackFeature<...>`: callbacks;
  - `EnumAliasFeature<TAsString, TAlias>`: enum names and aliases;
  - `RequiredValueFeature<T>`: required members;
  - `ParallelProcessingFeature`: parallel processing.

  A processor without a feature simply doesn't support it.
- 1.x names that changed: `IIndexParameter` → `ISequenceParameter`, `IIndexTypeObject` → `ISequenceTypeObject`, `ITypeResolveParameter` → `ITypeResolutionParameter`, `ILookupTypeResolveParameter` → `ILookupTypeResolutionParameter`, `InsertInSequence` → `InsertInList`. The `IndexDefinition`/`LookupDefinition` base classes and the `*Support` interfaces were replaced by the configurations and features above. Processors no longer take a definition in their constructor: they read it from the context.

## Utilities

- `SerializationUtilities.PostProcessValue(value, targetType, formatProvider)` converts a value to a target type (enums and nullables included), and throws a `SerializationException` when it can't, e.g. a list or dictionary to a string. To `string`: `IConvertible`/`IFormattable` values use the format provider (Unity `Vector3`/`Color` use Unity's 2-decimal format); anything else uses `ToString()` (intended: `Version`, `IPAddress`, `IPEndPoint`, `Uri`, types overriding `ToString`; a type without an override gives its type name). The `StringProcessor` (string members when deserializing) refuses those other values.
- `SerializationUtilities.ClearCaches()` (and the `CachesCleared` event): call it after loading assemblies at runtime, so their type attributes are found.
- `ParallelProcessingExtensions.ShouldProcessInParallel` / `ProcessIndices`: the parallel behaviour of the built-in processors, for custom collection processors.

## Behaviour to rely on

- Conversions never lose data. A fraction into an integer, or a value out of range, throws a `SerializationException`.
- Exceptions: `JsonProcessor`/`XmlProcessor` only let out `SerializationException` and their format's `JsonException`/`XmlException` (plus `ArgumentNullException` for null arguments and `OperationCanceledException`). `SerializationException`: data doesn't fit or objects can't be processed, in every format, both directions, sequential or parallel (wrong type, fraction, out of range, invalid text, null into a value type, missing required value, unsupported type, max depth, a callback or property accessor that throws, with its exception as `InnerException`). `JsonException`/`XmlException`: invalid text and what the format can't represent. The `Serializer` alone only throws `SerializationException`: a processor that throws anything else (e.g. your own processor throwing `InvalidOperationException`) is reported as a `SerializationException` with that exception as `InnerException`; toolkit exceptions (e.g. `JsonException`) and `OperationCanceledException` pass through. All derive from `ImpossibleOddsException`.
- When two keys convert to the same dictionary key, the last one wins (no exception).
- Enums: names and aliases are case-sensitive; undefined numbers (also as text) are accepted and round-trip; an empty string, a number that doesn't fit the underlying type, or a comma-combined value on a non-`[Flags]` enum throws a `SerializationException`. Dictionary keys follow the same rules.
- Deserializing onto an existing list or dictionary replaces its contents (no merging). An array keeps its size: extra entries are reset to default, and data that doesn't fit throws a `SerializationException` before anything changes. `null` data leaves the target untouched.
- `null` deserialized into a type that can't hold null (e.g. `int`) throws a `SerializationException`; it is never silently turned into the default value. A value deserialized into `Nullable<T>` is converted to `T`.
- Custom object processors take an optional `INullValueHandlingFeature` (`NullValueHandlingFeature`, `DefaultHandling` = `Include` or `Ignore`); member attributes override it through `INullValueHandlingParameter` (`NullValueHandling.Default` = no override). Required members are always written, and a required `NullCheck` member with a null value throws when writing.
- Deserialized reference types are created with their parameterless constructor, public or not, so field initializers provide values missing from the data. Without one, they're created uninitialized (no constructor, no field initializers). A throwing constructor gives a `SerializationException` with it as `InnerException`. Value types use their parameterless constructor. Managed code stripping: the toolkit attributes keep what they mark (type markers keep the type and its parameterless constructor; member, callback and type information attributes keep their target), so no `link.xml` is needed. A sub-type that only inherits `[JsonObject]`-style markers from its base loses its constructor: give it its own marker or `[Preserve]` its constructor.
- Lists and dictionaries are also created with their parameterless constructor (public or not). Members typed `IList<T>`, `ICollection<T>`, `IEnumerable<T>`, `IReadOnlyList<T>` or `IReadOnlyCollection<T>` are read as `List<T>`, and `IDictionary<TKey, TValue>` or `IReadOnlyDictionary<TKey, TValue>` as `Dictionary<TKey, TValue>`. Collections without a parameterless constructor (e.g. `ReadOnlyCollection<T>`) and sets (`HashSet<T>`, `ISet<T>`) can't be deserialized.
