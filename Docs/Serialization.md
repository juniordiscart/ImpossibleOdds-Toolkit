# ![Impossible Odds Logo][Logo] C# Toolkit - Serialization

The idea behind the tools found in the `ImpossibleOdds.Serialization` namespace is to be able to deconstruct complex objects into queryable and well-known data structures, enabling further and easy post-processing to any other kind of data format. The other way should also hold true: given a structured set of known data types, it should be able to piece this data back to an instance of a complex object.

This is achieved using a _serialization definition_, which defines how objects should be (de)constructed, and a set of data processing units that are specialized in handling specific kinds of data.

The structure of the tools described here aims to provide a flexible framework to easily define or provide support for custom data formats. This is proven by the [JSON][Json], [XML][Xml] and [HTTP][Http] tools found in this toolkit, as well as the [Photon Extensions][PhotonExtensions] package to help speed up multiplayer development in the Photon networking framework.

## Serialization Definitions

A serialization definition defines which features are supported by the target data format and how it will treat the data. It does so in the following ways:

* A set of natively supported types that don't require any further processing,
* A set of data processors that will break down more complex data into supported structures and natively supported types, and
* A format provider for the conversions that depend on culture, e.g. parsing a number from a string.

A serialization definition is created by implementing the `ISerializationDefinition` interface. Which data structures and features are supported, e.g. custom objects as lookup-based structures, type information or callbacks, is defined by the data processors it contains and how they are configured. These configurations and features are described in more detail [below](#processor-configurations).

### Natively Supported Types

A native type in the context of a serialization definition, as opposed to a C# language construct, is a type that can be used directly, without it needing further processing. In most cases those would be types such as `int`, `string` or `bool`. However, a serialization definition can define any set of types that are natively supported by the data format it is intended for.

The set of natively supported types by the serialization definition can be queried using its `SupportedTypes` property.

### Format Provider

Some values need to be converted along the way, e.g. a number that is read from a string, or a string-based dictionary key that is converted to the key type of a dictionary. These conversions use the format provider of the serialization definition, found in its `FormatProvider` property. The predefined serialization definitions use the invariant culture, so that the data does not depend on the culture settings of the device it was created on.

### Object Processing

Whenever a type isn't natively supported, it must be processed to smaller chunks of data that are supported. A serialization definition defines a list of _data processors_, which will attempt, each in turn, to process the given data into smaller pieces. You can read more details about them in the [Data Processors](#data-processors) section.

This list of data processors is run through sequentially whenever a piece of data is to be processed. A processor first decides if it can handle the given type of data. If it can't, it won't touch it and notifies the caller. If it does accept the piece of data, it is expected to completely process it into chunks of usable data.

These processors may work recursively. They get the serialization definition through the `SerializationContext` they are called with, and will call the `Serialize` or `Deserialize` method of the [`Serializer`][Serializer] with that same context to further process any piece of sub-data.

The list of processors defined by the serialization definition can be queried using its `SerializationProcessors` and `DeserializationProcessors` properties.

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

A callback method can take no parameters, or parameters that accept the processor calling it, or the data structure the object is processed to or from. For example, the `OnJsonSerializing`, `OnJsonSerialized`, `OnJsonDeserializing` and `OnJsonDeserialized` attributes of the [JSON][Json] serialization definition:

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

* `NullValueProcessor`: deserializer-only processor that turns a `null` value into the default value of the target type.
* `ExactMatchProcessor`: checks whether the given data is of a natively supported type and doesn't need any actual processing.
* `EnumProcessor`: processes enum values and their potential alias values.
* `PrimitiveTypeProcessor`: deals with all of C#'s primitive types. When a primitive type isn't supported by the serialization definition, it is converted to the smallest supported type that holds all of its values, or to a string. It throws a `SerializationException` rather than losing part of the value, e.g. when deserializing a number with a fraction to an integer type.
* `StringProcessor`: deserializer-only processor to convert a value to a string, e.g. a number when the target is a `string`.
* `DecimalProcessor`: provides support for the `decimal` type.
* `DateTimeProcessor`: provides support for the `DateTime` type. When the serialization definition doesn't support `DateTime` values directly, it is written as an ISO 8601 string by default, which keeps its full precision and kind.
* `GuidProcessor`: provides support for the `Guid` type.
* `VersionProcessor`: provides support for the `Version` type.
* `Vector2Processor`: provides support for the `Vector2` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `Vector2IntProcessor`: provides support for the `Vector2Int` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `Vector3Processor`: provides support for the `Vector3` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `Vector3IntProcessor`: provides support for the `Vector3Int` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `Vector4Processor`: provides support for the `Vector4` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `QuaternionProcessor`: provides support for the `Quaternion` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `ColorProcessor`: provides support for the `Color` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `Color32Processor`: provides support for the `Color32` type. This processor can switch between processing modes, e.g. lookup-based versus sequence-based.
* `LookupProcessor`: processes actual dictionary-like data structures, e.g. objects of type `Dictionary<TKey, TValue>`.
* `SequenceProcessor`: processes actual array-like data structures, e.g. objects of type `List<T>` or `T[]`.
* `CustomObjectSequenceProcessor`: processes custom objects to/from an array-like data structure.
* `CustomObjectLookupProcessor`: processes custom objects to/from a dictionary-like data structure.

**Note**: these dataprocessors get their serialization definition from the `SerializationContext` they are called with. When they deal with complex data, like the `SequenceProcessor` or `CustomObjectLookupProcessor`, they may call the (de)serialization process again on an individual element they think needs further processing. This way, complex objects are broken down into smaller and manageable pieces. To do so, a data processor passes on the `SerializationContext` it received to the `Serializer`. The context holds the serialization definition, the cancellation token and the nesting depth of the value being processed, so that deeply nested data, or an object graph with a cycle, stops at the maximum depth of the context, and cancelling the (de)serialization stops it at the next value.

The predefined data processors also have a public `CanSerialize` or `CanDeserialize` method, which tells whether they accept a value for a given serialization definition, without processing it. A custom data processor that derives from one of them can override that method to accept other values, or override the protected methods that do the actual work, such as `Serialize`, `Deserialize` or `DeserializeInto`.

### Custom Data Processors

As an example, the data processor below adds support for the `TimeSpan` type, by processing it as its number of ticks. It doesn't decide by itself how that number ends up in the data: it hands it to the `Serializer` along with the context it received, so that the other processors of the serialization definition take care of it.

```cs
public class TimeSpanProcessor : ISerializationProcessor, IDeserializationProcessor
{
	public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
	{
		if (!(objectToSerialize is TimeSpan timeSpan))
		{
			result = null;
			return false;
		}

		result = Serializer.Serialize(timeSpan.Ticks, context);
		return true;
	}

	public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
	{
		if ((targetType != typeof(TimeSpan)) || (dataToDeserialize == null))
		{
			result = null;
			return false;
		}

		result = TimeSpan.FromTicks(Serializer.Deserialize<long>(dataToDeserialize, context));
		return true;
	}
}
```

Note that returning `false` means the processor doesn't accept the value. When it does accept the value, but the data turns out to be invalid, it should throw a `SerializationException` instead.

To use it, add it to the processors of a serialization definition. For example, a definition that builds on the one of the [JSON][Json] framework:

```cs
public class MyJsonSerializationDefinition : ISerializationDefinition
{
	private readonly JsonSerializationDefinition jsonDefinition = new JsonSerializationDefinition();

	public IReadOnlyList<ISerializationProcessor> SerializationProcessors { get; }

	public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors { get; }

	public HashSet<Type> SupportedTypes => jsonDefinition.SupportedTypes;

	public IFormatProvider FormatProvider => jsonDefinition.FormatProvider;

	public MyJsonSerializationDefinition()
	{
		TimeSpanProcessor timeSpanProcessor = new TimeSpanProcessor();
		SerializationProcessors = jsonDefinition.SerializationProcessors.Prepend(timeSpanProcessor).ToArray();
		DeserializationProcessors = jsonDefinition.DeserializationProcessors.Prepend(timeSpanProcessor).ToArray();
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

## Serialization Utilities

The `SerializationUtilities` class contains helper methods for writing data processors. For example, `PostProcessValue` converts a value to a target type, using the format provider of the serialization definition when given one, and the invariant culture otherwise. When the value can't be converted, it throws a `SerializationException`. Its `GetTypeMap` method provides cached access to the serialization attributes defined on a type.

[Logo]: ./Images/ImpossibleOddsLogo.png
[Json]: ./Json.md
[Xml]: ./Xml.md
[Http]: ./Http.md
[Serializer]: #serializer
[XmlIncludeAttribute]: https://docs.microsoft.com/en-us/dotnet/api/system.xml.serialization.xmlincludeattribute
[PhotonExtensions]: https://github.com/juniordiscart/ImpossibleOdds-PhotonExtensions
