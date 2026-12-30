# ![Impossible Odds Logo][Logo] C# Toolkit - Serialization

The idea behind the tools found in the `ImpossibleOdds.Serialization` namespace is to be able to deconstruct complex objects into queryable and well-known data structures, enabling further and easy post-processing to any other kind of data format. The other way should also hold true: given a structured set of known data types, it should be able to piece this data back to an instance of a complex object.

This is achieved using a _serialization definition_, which defines how objects should be (de)constructed, and a set of data processing units that are specialized in handling specific kinds of data.

The structure of the tools described here aims to provide a flexible framework to easily define or provide support for custom data formats. This is proven by the [JSON][Json], [XML][Xml] and [HTTP][Http] tools found in this toolkit, as well as the [Photon Extensions][PhotonExtensions] package to help speed up multiplayer development in the Photon networking framework.

## Serialization Definitions

A serialization definition defines which features are supported by the target data format and how it will treat the data. It does so in the following ways:

* A set of natively supported types that don't require any further processing, and
* A set of data processors that will break down more complex data into supported structures and natively supported types.

A serialization definition is created by implementing the `ISerializationDefinition` interface. Which data structures and features are supported, e.g. custom objects as lookup-based structures, type information or callbacks, is defined by the data processors it contains and how they are configured. These configurations and features are described in more detail [below](#processor-configurations).

### Natively Supported Types

A native type in the context of a serialization definition, as opposed to a C# language construct, is a type that can be used directly, without it needing further processing. In most cases those would be types such as `int`, `string` or `bool`. However, a serialization definition can define any set of types that are natively supported by the data format it is intended for.

The set of natively supported types by the serialization definition can be queried using its `SupportedTypes` property.

### Culture

Some values need to be converted along the way, e.g. a number that is read from a string, or a string-based dictionary key that is converted to the key type of a dictionary. These conversions always use the invariant culture, so that the data doesn't depend on the culture settings of the device it was created or read on. If you need to exchange values in a culture-specific format, write a processor for those values.

### Object Processing

Whenever a type isn't natively supported, it must be processed to smaller chunks of data that are supported. A serialization definition defines a list of _data processors_, which will attempt, each in turn, to process the given data into smaller pieces. You can read more details about them in the [Data Processors](#data-processors) section.

This list of data processors is run through sequentially whenever a piece of data is to be processed. A processor first decides if it can handle the given type of data. If it can't, it won't touch it and notifies the caller. If it does accept the piece of data, it is expected to completely process it into chunks of usable data.

These processors may work recursively. They get the serialization definition through the `SerializationContext` they are called with, and will call the `Serialize` or `Deserialize` method of the [`Serializer`][Serializer] with that same context to further process any piece of sub-data.

The list of processors defined by the serialization definition can be queried using its `SerializationProcessors` and `DeserializationProcessors` properties.

### Creating Instances

When a processor creates a new instance of one of your classes to deserialize into, it uses the class's parameterless constructor, public or not. Its field initializers therefore provide the values of members that are missing in the data, the same way Unity's serializer and Json.NET behave:

```cs
[JsonObject]
public class Wave
{
	[JsonField]
	private float delay = 2f;	// Still 2 when the data has no "delay".
	[JsonField]
	private List<string> enemies = new List<string>();	// Never null when the data has no "enemies".
}
```

A class without a parameterless constructor is created without calling any of its constructors, so its field initializers don't run either, and missing members keep the default value of their type, e.g. `0` or `null`. Use a deserialization callback to give them a value in that case.

When the constructor throws an exception, a `SerializationException` is thrown with that exception as its `InnerException`. Deserializing onto an object you created yourself never calls a constructor.

**Note**: managed code stripping removes code from a build that is only reached through reflection. The toolkit's attributes protect what they mark: a type marked as an object or array (e.g. `[JsonObject]`) keeps the type and its parameterless constructor, and a marked member, serialization callback or type information attribute keeps that member or type. This holds at every stripping level, without a `link.xml` file. A sub-type that only inherits the attribute from its base class isn't protected, though: its parameterless constructor may be removed, and it's then created without a constructor, as described above. Give it its own attribute, e.g. `[JsonObject]`, or mark its constructor with Unity's `Preserve` attribute.

## Processor Configurations

Custom objects, and collections such as lists and dictionaries, are processed to one of two kinds of data structures: index-based (sequence) structures such as arrays and lists, or lookup-based structures such as dictionaries. The processors that create these structures take a _configuration_ in their constructor, which defines the attributes that mark the objects and their members, and which kind of collection is created.

### Sequence-based Configurations

The `ISequenceSerializationConfiguration` interface, or its generic `SequenceSerializationConfiguration<TMarking, TMember>` implementation, provides the processors with what they need to process data to and from index-based data structures. It defines two attributes:

* The _type marking_ attribute that states that an object wishes to be processed as an index-based data structure. It should implement the `ISequenceTypeObject` interface.
* The _member_ attribute that is to be placed over the fields and properties of that type that need to be processed. It should implement the `ISequenceParameter` interface, which defines the index of the member.

For example, the serialization definition used by the [JSON][Json] framework has support for index-based data structures and has defined the `JsonArray` and `JsonIndex` attributes to process custom objects to array-like objects:

```cs
[JsonArray]
public class MyClass
{
	[JsonIndex(0)]
	private int value1;
	[JsonIndex(1)]
	private string value2;
	[JsonIndex(2)]
	private bool value3;
}
```

### Lookup-based Configurations

The `ILookupSerializationConfiguration` interface, or its generic `LookupSerializationConfiguration<TMarking, TMember>` implementation, provides the processors with support for lookup-based data structures such as dictionaries.

Just like the sequence-based configuration, it defines two attributes:

* The _type marking_ attribute which states that an object wishes to be processed as a lookup-based data structure. It should implement the `ILookupTypeObject` interface.
* The _member_ attribute that is to be placed over the fields and properties of that type that need to be processed. It should implement the `ILookupParameter` interface, which defines the key of the member. When no key is set, the name of the member is used.

For example, the same [JSON][Json] serialization definition supports lookup-based data structures using the `JsonObject` and `JsonField` attributes:

```cs
[JsonObject]
public class MyClass
{
	[JsonField]
	private int value1;
	[JsonField]
	private string value2;
	[JsonField("OtherValue")]
	private bool value3;
}
```

### Providing Configurations

A serialization definition can expose the lookup and sequence configurations it uses by also implementing the `ISerializationConfigurationProvider` interface. Formats that read their data into intermediate structures first, like JSON, rely on them: they create those structures with the definition's configurations, and use its attributes to find the members an object defines. For example, when deserializing onto an existing object, the [JSON][Json] framework only reads the members that object consumes.

The definitions of the JSON, HTTP body and Photon WebRPC body frameworks all implement it. When a custom definition doesn't, the JSON framework falls back to its own data structures, and reads all data when deserializing onto an existing object. So, when you build a definition on top of an existing one, pass its configurations along, as in the example of the [Custom Data Processors section](#custom-data-processors).

## Serialization Features

Next to the configurations, several processors accept optional _features_ that enhance the processing of the data. They are set as properties on the processors when the serialization definition creates them. When a feature is left out, the processor simply doesn't support it.

### Type Resolution

The type resolution features allow a serialization definition to save type information alongside the data, to keep the inheritance structure intact. This is especially useful when re-constructing the object from a data structure. The `LookupTypeResolutionFeature<T>` is used by the `CustomObjectLookupProcessor` and saves the type information under a key, while the `SequenceTypeResolutionFeature<T>` is used by the `CustomObjectSequenceProcessor` and saves it at an index.

Each of these features is supported by an attribute that can be placed multiple times above a class or interface, which implements the `ILookupTypeResolutionParameter` or `ISequenceTypeResolutionParameter` interface respectively. This attribute works similarly to [C#'s XmlInclude attribute][XmlIncludeAttribute]: placed above (one of) the base classes, it defines which sub-classes can be expected/used during the serialization process. The attribute can also be placed above the sub-class itself, pointing to its base class. This is useful when the base class can't know about its sub-classes, e.g. when the sub-class is defined in a different project or assembly.

For example, the [JSON][Json] serialization definition implements support for the lookup-based type resolution feature by using the `JsonType` attribute:

```cs
[JsonObject,
JsonType(typeof(Dog)),
JsonType(typeof(Cat))]
public class Animal
{ }

[JsonObject]
public class Dog : Animal
{ }

[JsonObject]
public class Cat : Animal
{ }

// Declared on the sub-class itself, pointing to its base class.
[JsonObject,
JsonType(typeof(Animal), Value = "Bunny")]
public class Rabbit : Animal
{ }
```

The types that define these attributes are looked up once and are cached afterwards. When additional assemblies are loaded at runtime, call `SerializationUtilities.ClearCaches()` so that the types they define are taken into account.

### Callbacks

When a serialization definition allows the processing of complex custom objects, it might be useful for these objects to be notified when they're about to be processed. The `CustomObjectSequenceProcessor` and `CustomObjectLookupProcessor` accept an `ICallbackFeature`, e.g. the `CallBackFeature<TSerialization, TSerialized, TDeserialization, TDeserialized>`, which defines the attributes that mark the methods to be called whenever an action is about to happen or has completed. There's support for the following callbacks:

* When an object is about to be serialized. This could be useful when some data should be transformed on the object beforehand and is only valid in the context of the serialization process.
* When an object is done serializing. Might be of use to clean up any left-over data.
* When an object is about to be deserialized. Could be useful when an object is recycled to apply data to, and can do some cleanup first.
* When an object is done being deserialized. This can be of use to perform some kind of initialization already that can restore the state based on the data applied during deserialization.

A callback method can take no parameters, or parameters that accept the processor calling it, or the data structure the object is processed to or from. A parameter that can accept both, e.g. of type `object`, receives the data structure. Any other parameter receives its default value. For example, the `OnJsonSerializing`, `OnJsonSerialized`, `OnJsonDeserializing` and `OnJsonDeserialized` attributes of the [JSON][Json] serialization definition:

```cs
[JsonObject]
public class MyClass
{
	[OnJsonDeserialized]
	private void OnDeserialized(IDictionary data)
	{
		Log.Info($"Deserialized from {data.Count} values.");
	}
}
```

### Enum Aliases

When serializing data to a human accessible/readable format, using the internal value of an enum type is difficult to interpret its meaning. By setting an `IEnumAliasFeature` on the `EnumProcessor`, e.g. the `EnumAliasFeature<TAsString, TAlias>`, it will write the value as something more readable.

You can decorate the enum with an attribute that defines that this enum prefers to be serialized as its string value. For example the `JsonEnumString` attribute in the [JSON][Json] serialization:

```cs
[JsonEnumString]
public enum TaxonomyClass
{
	NONE,
	MAMMAL,
	REPTILE,
	BIRD
}
```

Additionally, you can define an alias for each defined value of the enum such as the `JsonEnumAlias` attribute, which implements the `IEnumAliasParameter` interface. When an alias is defined, it will apply the alias value during serialization instead of its internal value. During deserialization, it can deal both with its original name and alias.

```cs
[JsonEnumString]
public enum TaxonomyClass
{
	NONE,
	[JsonEnumAlias("Mammal")]
	MAMMAL,
	[JsonEnumAlias("Reptile")]
	REPTILE,
	[JsonEnumAlias("Bird")]
	BIRD
}
```

When dealing with enums that are marked with `System.Flags`, it will apply a translation to the flags as well if an alias for that flag is defined.

### Required Values

The `CustomObjectLookupProcessor` accepts an `IRequiredValueFeature`, e.g. the `RequiredValueFeature<T>`, to mark members that must be present in the data when deserializing. The attribute implements the `IRequiredParameter` interface, of which the `NullCheck` property also demands the value not to be `null`. When a required value is missing, a `SerializationException` is thrown. The `JsonRequired` attribute is an example of this.

### Null Values

The custom object processors accept an `INullValueHandlingFeature`, e.g. the `NullValueHandlingFeature`, that decides whether members with a `null` value are written or left out of the data. Its `DefaultHandling` is either `NullValueHandling.Include` (default) or `NullValueHandling.Ignore`, and a member attribute that implements `INullValueHandlingParameter` can override it per member, with `NullValueHandling.Default` meaning no override. Without the feature, `null` values are written. The JSON, XML, HTTP body and Photon WebRPC body definitions expose it as their `NullValueHandling` property. This follows the `NullValueHandling` setting of Newtonsoft's Json.NET, and the `WhenWritingNull` condition of `System.Text.Json`.

The same rules apply to all processors and formats:

* The decision is based on the member's own value: a non-null value that a processor serializes to `null` is still written.
* A required member is always written, so that the data passes its own required check when read. A required member with `NullCheck` enabled throws a `SerializationException` when its value is `null`.
* Entries of lists and sequences, and values of dictionaries, are always written. Leaving them out would shift the entries after them, or drop keys.
* When reading, a `null` value is assigned to the member, while a member that isn't present in the data is left untouched. No warning is logged for missing members: mark them as required to have them checked.
* A `null` value can't be deserialized into a type that can't hold it, e.g. an `int`. This throws a `SerializationException`, for members as well as list entries, dictionary values and the components of Unity types, e.g. the `x` of a `Vector3`, instead of silently using the default value.

### Parallel Processing

The collection and custom object processors accept an `IParallelProcessingFeature`, e.g. the `ParallelProcessingFeature`, to process the elements of large collections and objects on multiple threads. It is disabled by default. When enabled, only collections and objects of at least 64 elements are processed in parallel, and only at a single level of nesting: the values processed by the parallel workers are processed sequentially themselves. The order of the data is kept intact.

**Note**: processing in parallel isn't always faster. When the processing allocates a lot of memory, e.g. many small objects, the threads compete over the garbage collector. Measure whether it pays off for your data, especially in the Unity Editor.

A custom data processor can use the same behaviour through the `ShouldProcessInParallel` and `ProcessIndices` extension methods found in `ParallelProcessingExtensions`.

## Data Processors

A serialization definition essentially defines _what is supported_ by the data format it represents, but a data processor does the actual work. The serialization definition has access to a list of such data processors.

The order of these data processors as they are found in the list of the serialization definition is important. Each data processor in turn is asked to try processing the object, with `TrySerialize` or `TryDeserialize`. If it doesn't accept the object, it returns `false`, and the object is passed on to the next data processor in line. When it accepts the object, it returns `true` along with the transformed result. If an object is not accepted by any data processor in the serialization definition's list of processors, then that means that object cannot be processed.

Every data processor should be designed to tackle a single kind of data, e.g. only transform primitive types, `DateTime` or `Vector3` structs, a complex object to a lookup-based data structure, etc.

Implementing a custom data processor can be done using the `ISerializationProcessor` and `IDeserializationProcessor` interfaces. The former is used when a processor supports serializing a certain kind of data, while the latter defines support for deserialization. In most cases a data processor implements both of these, but there are rare cases where this is not necessary. There's also an `IDeserializationToTargetProcessor` interface for a data processor that is capable of directly deserializing data to a target instance of an object already, whereas the `IDeserializationProcessor` interface is expected to create its own instances to which it maps the data. All of them derive from the `IProcessor` interface, which is a marker only, so that the processors of a definition can be kept in a single list.

Here's a summary of the data processors that are present already:

* `NullValueProcessor`: deserializer-only processor that handles `null` values. It returns `null` for a type that can hold it, and throws a `SerializationException` otherwise, e.g. for an `int`.
* `ExactMatchProcessor`: checks whether the given data is of a natively supported type and doesn't need any actual processing.
* `EnumProcessor`: processes enum values and their potential alias values. Names and aliases are matched case-sensitively. Numbers, also in text, are accepted even when the enum doesn't define them, so that every value that is written can be read back, but a number that doesn't fit in the enum's underlying type throws a `SerializationException`, as does an empty string. Only enums marked with the `Flags` attribute accept a combination of values, e.g. `"Read, Write"`.
* `PrimitiveTypeProcessor`: deals with all of C#'s primitive types. A number too large for its type throws, also a `double` that is too large for a `float`, which .NET itself would turn into infinity. When a primitive type isn't supported by the serialization definition, it is converted to the smallest supported type that holds all of its values, or to a string. It throws a `SerializationException` rather than losing part of the value, e.g. when deserializing a number with a fraction to an integer type.
* `StringProcessor`: deserializer-only processor to convert a value to a string when the target is a `string`, e.g. a number, or a `Guid`, `TimeSpan` or `DateTimeOffset` in data built in code. Values are converted with the invariant culture. Other values, like objects and collections, are refused rather than written as their type name.
* `DecimalProcessor`: provides support for the `decimal` type.
* `DateTimeProcessor`: provides support for the `DateTime` type. When the serialization definition doesn't support `DateTime` values directly, it is written as an ISO 8601 string by default, which keeps its full precision and kind. When its `Format` property is set, values are written and read in that format, and values that don't match it are still read in any format the invariant culture accepts. With `PreferStringSerialization` turned off, or when strings aren't supported, it is written as a number: its binary form (see `DateTime.ToBinary`), which keeps its kind. For values of an unspecified kind, that number equals their ticks, and plain ticks are read as such. Only whole numbers are read.
* `TimeSpanProcessor`: provides support for the `TimeSpan` type. When the serialization definition doesn't support `TimeSpan` values directly, it is written as a string in the culture-invariant constant format (`"c"`) by default, e.g. `"1.02:03:04.5000000"`, which keeps its full precision. When its `Format` property is set, values are written and read in that format, and values that don't match it are still read in any format the invariant culture accepts. With `PreferStringSerialization` turned off, or when strings aren't supported, it is written as its number of ticks. Whole numbers are read as ticks; other values, e.g. numbers with a fraction or booleans, throw a `SerializationException`.
* `GuidProcessor`: provides support for the `Guid` type. When the serialization definition doesn't support `Guid` values directly, it is written as a string in the format set by its `Format` property: one of the standard formats `D` (the default), `N`, `B`, `P` or `X`, in upper or lower case. Values are read in any of these formats.
* `VersionProcessor`: provides support for the `Version` type.
* `IPAddressProcessor`: provides support for the `IPAddress` type, written as a string, e.g. `"192.168.0.1"` or `"::1"`. IPv4 addresses are only read in their full form. Shorthand forms such as `"1.2"`, hexadecimal parts, or parts with a leading zero (which would be read as octal, e.g. `"010.0.0.1"` as `8.0.0.1`) throw a `SerializationException`. Surrounding whitespace is ignored.
* `IPEndPointProcessor`: provides support for the `IPEndPoint` type, written as a string, e.g. `"192.168.0.1:8080"`, or `"[::1]:8080"` for IPv6 addresses. Its address is read by the same rules as the `IPAddressProcessor`.
* `Vector2Processor`: provides support for the `Vector2` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `Vector2IntProcessor`: provides support for the `Vector2Int` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `Vector3Processor`: provides support for the `Vector3` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `Vector3IntProcessor`: provides support for the `Vector3Int` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `Vector4Processor`: provides support for the `Vector4` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `QuaternionProcessor`: provides support for the `Quaternion` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `ColorProcessor`: provides support for the `Color` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `Color32Processor`: provides support for the `Color32` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `LookupProcessor`: processes actual dictionary-like data structures, e.g. objects of type `Dictionary<TKey, TValue>`. When deserializing onto an existing dictionary, its contents are replaced by the data rather than merged with it. A target typed as `IDictionary<TKey, TValue>` or `IReadOnlyDictionary<TKey, TValue>` is created as a `Dictionary<TKey, TValue>`. Other dictionary types need a parameterless constructor, public or not; types without one, e.g. `ReadOnlyDictionary<TKey, TValue>`, are not accepted.
* `SequenceProcessor`: processes actual array-like data structures, e.g. objects of type `List<T>` or `T[]`. When deserializing onto an existing list, its contents are replaced by the data. An array keeps its size: its remaining entries are reset to their default value, and data that doesn't fit throws a `SerializationException`. A target typed as `IList<T>`, `ICollection<T>`, `IEnumerable<T>`, `IReadOnlyList<T>` or `IReadOnlyCollection<T>` is created as a `List<T>`. Other list types need a parameterless constructor, public or not; types without one, e.g. `ReadOnlyCollection<T>`, are not accepted.
* `AnonymousTypeObjectProcessor`: serializer-only processor that writes instances of anonymous types, e.g. `new { id = 5, name = "Foo" }`, as a dictionary-like data structure with the property names as keys. The resulting data is like that of any other lookup structure, so it can be deserialized into a dictionary, or into one of your own types with matching members. Only the anonymous type itself can't be a deserialization target, as it can't be named. Properties with a `null` value follow the default handling of its `INullValueHandlingFeature`.
* `CustomObjectSequenceProcessor`: processes custom objects to/from an array-like data structure.
* `CustomObjectLookupProcessor`: processes custom objects to/from a dictionary-like data structure. Members with a `null` value are written or left out as its `INullValueHandlingFeature` decides, see [Null Values](#null-values). A member that isn't present in the data is left untouched when deserializing.

**Note**: these dataprocessors get their serialization definition from the `SerializationContext` they are called with. When they deal with complex data, like the `SequenceProcessor` or `CustomObjectLookupProcessor`, they may call the (de)serialization process again on an individual element they think needs further processing. This way, complex objects are broken down into smaller and manageable pieces. To do so, a data processor passes on the `SerializationContext` it received to the `Serializer`. The context holds the serialization definition, the cancellation token and the nesting depth of the value being processed, so that deeply nested data, or an object graph with a cycle, stops at the maximum depth of the context, and cancelling the (de)serialization stops it at the next value.

The predefined data processors also have a public `CanSerialize` or `CanDeserialize` method, which tells whether they accept a value for a given serialization definition, without processing it. A custom data processor that derives from one of them can override that method to accept other values, or override the protected methods that do the actual work, such as `Serialize`, `Deserialize` or `DeserializeInto`.

### Custom Data Processors

As an example, the data processor below adds support for the `Uri` type, by processing it as its string. It doesn't decide by itself how that string ends up in the data: it hands it to the `Serializer` along with the context it received, so that the other processors of the serialization definition take care of it.

```cs
public class UriProcessor : ISerializationProcessor, IDeserializationProcessor
{
	public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
	{
		if (!(objectToSerialize is Uri uri))
		{
			result = null;
			return false;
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
			throw new SerializationException($"'{uriStr}' is not a valid URI.");
		}

		result = uri;
		return true;
	}
}
```

Note that returning `false` means the processor doesn't accept the value. When it does accept the value, but the data turns out to be invalid, it should throw a `SerializationException` instead.

To use it, add it to the processors of a serialization definition. For example, a definition that builds on the one of the [JSON][Json] framework:

```cs
public class MyJsonSerializationDefinition : ISerializationDefinition, ISerializationConfigurationProvider
{
	private readonly JsonSerializationDefinition jsonDefinition = new JsonSerializationDefinition();

	public IReadOnlyList<ISerializationProcessor> SerializationProcessors { get; }

	public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors { get; }

	public HashSet<Type> SupportedTypes => jsonDefinition.SupportedTypes;

	public ILookupSerializationConfiguration LookupConfiguration => jsonDefinition.LookupConfiguration;

	public ISequenceSerializationConfiguration SequenceConfiguration => jsonDefinition.SequenceConfiguration;

	public MyJsonSerializationDefinition()
	{
		UriProcessor uriProcessor = new UriProcessor();
		SerializationProcessors = jsonDefinition.SerializationProcessors.Prepend(uriProcessor).ToArray();
		DeserializationProcessors = jsonDefinition.DeserializationProcessors.Prepend(uriProcessor).ToArray();
	}
}
```

It can then be set on the `SerializationDefinition` property of the `JsonOptions`.

## Serializer

When a serialization definition is armed with its set of natively supported types and list of data processors, an object can then be transformed to/from a structured dataset by handing it over to the static `Serializer` class. It implements a `Serialize` and `Deserialize` method, which take a `SerializationContext` that is created with the definition:

```cs
SerializationContext context = new SerializationContext(new JsonSerializationDefinition());
object data = Serializer.Serialize(myObject, context);
MyObject result = Serializer.Deserialize<MyObject>(data, context);
```

The context can also take a cancellation token, and the maximum nesting depth of the values, which is 256 by default. Deeper data, or an object graph with a cycle, throws a `SerializationException` rather than overflowing the stack. When the token is cancelled, an `OperationCanceledException` is thrown. The context is a small struct, passed by reference with the `in` keyword, so passing it on doesn't allocate.

It operates by taking the set of processors defined by the definition and going by them one by one, to see if a data processor is willing to accept the data. If not, it continues to the next one. If no data processor was capable of handling the data, it will throw a `SerializationException` to let you know that it failed in doing so.

When deserializing to a nullable value type, e.g. `int?`, a value is deserialized as its underlying type, while a `null` value results in `null`.

## Errors

While (de)serializing with the JSON or XML processor, only two types of exceptions can come out: a `SerializationException`, or the exception of the data format, i.e. a `JsonException` or an `XmlException`. The `Serializer` itself only throws a `SerializationException`. When a processor fails with an exception that isn't one of this toolkit, e.g. a processor of your own that throws an `InvalidOperationException`, the `Serializer` reports it as a `SerializationException` too, with the original exception as its `InnerException`. Exceptions of this toolkit that a processor throws, such as a `JsonException`, pass through as is. Which one is thrown is the same in both directions, and whether values are processed sequentially or [in parallel](#parallel-processing):

* A `SerializationException` means the data doesn't fit your objects, or your objects can't be processed. For example, a value of the wrong type, a number with a fraction for an integer type, a number too large for its type, text that isn't a valid value of its type, a `null` value for a type that can't hold it, a missing [required value](#required-values), a type that no processor accepts, or data nested deeper than the maximum depth. It doesn't matter whether the value is a member, a list entry, a dictionary value or a component of a Unity type. When one of your own methods fails during the process, e.g. a [callback](#callbacks) or the getter or setter of a property, its exception is kept as the `InnerException` of the `SerializationException`.
* A `JsonException` or `XmlException` means the text itself is the problem: data that isn't valid JSON or XML, and values or structures the format can't represent. For example, `NaN` in JSON, or in XML a character that XML can't hold, or a `null` value for a required member that is written as an attribute. For XML, this is always the `XmlException` of this toolkit, never the one of `System.Xml`, which is kept as its `InnerException` instead.

Two exceptions are outside of this, as they aren't about the data: invalid arguments, e.g. `null` for the text to deserialize, throw an `ArgumentNullException` before anything is processed, and a cancelled operation throws an `OperationCanceledException`, also when a callback throws it.

All of the exceptions of this toolkit derive from `ImpossibleOddsException`, to catch any of them at once.

## Serialization Utilities

The `SerializationUtilities` class contains helper methods for writing data processors. For example, `PostProcessValue` converts a value to a target type, using the invariant culture unless a format provider is given. When the value can't be converted, it throws a `SerializationException`.

When the target type is `string`, the value is converted to its text as follows:

* A number, `bool`, `decimal`, `DateTime` or other `IConvertible` value, and a `Guid`, `TimeSpan`, `DateTimeOffset` or other `IFormattable` value, is converted with the format provider, e.g. `1.5` becomes `"1.5"`. Unity types such as `Vector3` and `Color` are `IFormattable` too, and use Unity's own format, e.g. `"(1.00, 2.00, 3.00)"`, which rounds their components.
* Any other value is converted with its `ToString` method. This is how a `Version`, `IPAddress`, `IPEndPoint` or `Uri` becomes text, e.g. `"1.2.3"`, and how a type of your own with a `ToString` override is converted. A type without one gives its type name, e.g. `"MyGame.Player"`.
* A list or dictionary throws a `SerializationException`, as its `ToString` would only give its type name.

This matters when you hand values to it yourself, e.g. through `UrlUtilities.BuildUrlQuery` or the headers returned by a custom message configurator. The values of your request classes are already converted to text by the processors of the serialization definition before this happens. The `StringProcessor` uses the same conversion for the first rule, but refuses any other value, so that deserializing never fills a `string` member with a type name.

Its `GetTypeMap` method provides cached access to the serialization attributes defined on a type, `ClearForDeserialization` prepares an existing list or dictionary to have its contents replaced, and `TryGetSequenceInstanceType` and `TryGetLookupInstanceType` tell which list or dictionary type to create for a target type, e.g. a `List<T>` for `IList<T>`.

[Logo]: ./Images/ImpossibleOddsLogo.png
[Json]: ./Json.md
[Xml]: ./Xml.md
[Http]: ./Http.md
[Serializer]: #serializer
[XmlIncludeAttribute]: https://docs.microsoft.com/en-us/dotnet/api/system.xml.serialization.xmlincludeattribute
[PhotonExtensions]: https://github.com/juniordiscart/ImpossibleOdds-PhotonExtensions
