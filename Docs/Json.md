# ![Impossible Odds Logo][Logo] C# Toolkit - JSON


The JSON data format is a commonly used format to represent and save data, as well as to exchange data between client and server systems. As such, there exist a lot of tools already that allow you to process your data to and from JSON, including a built-in Unity one. However, this last one processes your data in the same way as it processes your scripts for using with the inspector. This, of course, implies it operates with the same limitations.

This tool aims to provide simplicity along with extra control when necessary. Some of the things you can expect to do with this take on a JSON serialization tool:

* Define your data easily as a JSON object for great readability, or array for compact representation.
* Additional control over which members are saved and under what name.
* Save type information and keep the inheritance chain intact.
* Convenient callbacks when an object is being processed.
* Strict and safe reading of JSON data, following the [RFC 8259][Rfc8259] standard.
* (De)serialize in the background, with support for cancellation.

The JSON tool described here is all available in the `ImpossibleOdds.Json` namespace for you to include in your scripts.

## Setup

For your objects to be recognized and processed by the JSON tools here, you must mark them as such. There are two possible options for your objects to be picked up by the JSON processor:

* The `JsonObject` attribute will mark your object as a JSON object. Members of this object will be serialized under a name. The members you want to have serialized can be marked with the `JsonField` attribute. By default, the member's name is used, but a custom one can be provided.

* The `JsonArray` attribute will mark your object as a JSON array. Members of this object will be serialized using an index value. They can be marked with the `JsonIndex` attribute along with their index location in the resulting data.

```cs
[JsonObject]
public class Dog : Animal
{
	[JsonField]
	private Color furColor;
	[JsonField("desexed")]
	private bool neutered;
}
```

```cs
[JsonArray]
public class VeterinaryAppointment
{
	[JsonIndex(0)]
	private DateTime date;
	[JsonIndex(1)]
	private string reason;
}
```

**Note**: when serializing your object as a JSON array, keep in mind that the index is shared across the inheritance chain. If your base class defines indices 0, 1, and 2 to be used, your child classes should start counting from 3, unless you wish to override their values.

### Type Information

One of the more unique features of this JSON tool is the ability to save type information. This allows it to reconstruct your data more accurately when deserializing the JSON data. Saving this type information doesn't happen auto-magically though. You'll have to guide the JSON processor a little for it to build a known set of types it can use. This is done in similar fashion as it is done for C#'s XML processing library: adding attributes to the base class, defining which sub-classes exist, and under what name they can be saved.

By adding the `JsonType` attribute to your base classes, you can define what child classes exist. The attribute takes in a single type, assuming that it is a child class of the type it is defined on. When an instance of that type is saved, its typename will be used as a default value. However, you can define a custom value for the type yourself using its `Value` property.

```cs
[JsonObject,
JsonType(typeof(Cat)),
JsonType(typeof(Dog)),
JsonType(typeof(Crocodile), Value = "Kroko"),
JsonType(typeof(Pigeon), Value = "Dove")]
public abstract class Animal
{
	[JsonField, JsonRequired]
	private string name;

	// Other details omitted...
}
```

A possible output for a list of animals:

```json
{
	"animals": [
		{
			"jsi:type": "Dog",
			"name": "Bobby"
		},
		{
			"jsi:type": "Cat",
			"name": "Salem"
		},
		{
			"jsi:type": "Kroko",
			"name": "Dundee"
		}
	]
}
```

**Note**: specifying a custom value for a type requires it to be unique in the context of this inheritance chain (this includes interfaces on which this attribute is defined).

**Another note**: the `JsonType` attribute is used for objects that are serialized as JSON objects. For objects serialized as JSON arrays, see the [JsonTypeIndex](#type-information-in-json-arrays) attribute below.

As shown in the example above, the key for the type information is set to be `jsi:type`. This default key is defined by the _serialization definition_, and can be changed for all types through its `TypeResolutionKey` property, as described in the [advanced options](#advanced) below. However, sometimes, you may want to alter this key for a single type, perhaps because the type information can be inferred from a value already present in the data itself! You can provide a `KeyOverride` and set a custom key value, optionally paired with a custom value. A `KeyOverride` always takes precedence over the key of the serialization definition.

```cs
[JsonEnumString]
public enum AnimalType
{
	CAT,
	DOG,
	CROCODILE,
	PIGEON
}
```

```cs
[JsonObject,
JsonType(typeof(Cat), KeyOverride = "animalType", Value = AnimalType.CAT),
JsonType(typeof(Dog), KeyOverride = "animalType", Value = AnimalType.DOG),
JsonType(typeof(Crocodile), Value = "Kroko"),
JsonType(typeof(Pigeon), Value = "Dove")]
public abstract class Animal
{
	[JsonField, JsonRequired]
	private string name;
	[JsonField, JsonRequired]
	private AnimalType animalType;

	public Animal(AnimalType animalType)
	{
		this.animalType = animalType;
	}

	// Other details omitted...
}
```

A potential serialized result could be:

```json
{
	"animals": [
		{
			"name": "Bobby",
			"animalType": "DOG"
		},
		{
			"name": "Salem",
			"animalType": "CAT"
		},
		{
			"name": "Dundee",
			"animalType": "CROCODILE",
			"jsi:type": "Kroko"
		}
	]
}
```

The `Cat` and `Dog` types have a key override defined that refers to a field that contains an enum value which uniquely defines their type. During deserialization, it will use this enum value to determine the actual type of the object.

#### Type Information in JSON Arrays

Objects that are serialized as JSON arrays can save their type information as well, using the `JsonTypeIndex` attribute. It works the same as the `JsonType` attribute, except that the type information is stored at an index in the array rather than under a key. By default, this is the first index (`0`), so your members should start counting from `1`. A different index can be set using its `IndexOverride` property.

```cs
[JsonArray,
JsonTypeIndex(typeof(CheckUp)),
JsonTypeIndex(typeof(Surgery), Value = "OR")]
public abstract class Treatment
{
	[JsonIndex(1)]
	private DateTime date;
}
```

```cs
[JsonArray]
public class Surgery : Treatment
{
	[JsonIndex(2)]
	private string procedure;
}
```

A serialized `Surgery` could then look like this:

```json
["OR", "2026-03-14T10:30:00.0000000", "Spaying"]
```

**Note**: when a member of the object already writes a value at the index of the type information, that value is assumed to be the type information, similar to a key override on the `JsonType` attribute.

### Enum String Values & Aliases

In many cases, when serializing an enum value, their string representation is much more readable as well as more maintainable when processing them. When you insert a new value in the enum and need to reshuffle them (and possibly changing their internal value), your previously serialized data isn't valid anymore. This is less so with their string representation.

Support is provided to state that an enum should be serialized under its string form rather than its internal value representation. This can be done by marking it with the `JsonEnumString` attribute.

```cs
[JsonEnumString]
public enum TaxonomyClass
{
	None,
	Mammal,
	Reptile,
	Bird
}
```

Additionally, you can define an alias for a specific enum value using the `JsonEnumAlias` attribute. This, of course, assumes you have marked the enum with the `JsonEnumString` attribute as otherwise its internal value is still used:

```cs
[JsonEnumString]
public enum TaxonomyClass
{
	None,
	Mammal,
	[JsonEnumAlias("Scaly-boy")]
	Reptile,
	[JsonEnumAlias("Birb")]
	Bird
}
```

**Note**: only a single alias can be defined per enum value.

### Required Values

At times, certain values are required to be present in order for data to be considered valid, and when absent, doesn't need further processing.

This kind of (limited) control can be exerted by placing the `JsonRequired` attribute above a member in your object that should be present at all times when processing its data.

```cs
[JsonObject]
public abstract class Animal
{
	[JsonField, JsonRequired]
	private string name;
	[JsonField]
	private float weight;

	// Other details omitted...
}
```

When this data is not present, the serialization system will halt and throw an exception upwards to let you know the data is faulty. By default, this makes the processor check whether a field is present in the JSON data, not whether this value is `null` or not. If the data is also required not to be `null`, then the `NullCheck` property can be enabled.

```cs
[JsonObject]
public abstract class Animal
{
	[JsonField, JsonRequired(NullCheck = true)]
	private string name;
	[JsonField]
	private float weight;

	// Other details omitted...
}
```

**Note**: only members on a JSON object can be marked as required. JSON arrays are not supported by this requirement feature.

## Serialization

When your objects are decorated with the proper attributes, they are ready to be serialized to the JSON data format. Simply use the `Serialize` method on the static `JsonProcessor` class. Next to returning the result as a string, it has overloads to write the result to a `StringBuilder` or `TextWriter` directly:

```cs
public class Veterinary
{
	private AnimalRegister animals = null;

	public void SaveAnimalRegister(string path)
	{
		string jsonResult = JsonProcessor.Serialize(animals);
		File.WriteAllText(path, jsonResult);
	}
}
```

### Formatting

All of the JSON processor methods accept an optional `JsonOptions` object that allows you to exert a small bit of control over the way the JSON output is formatted.

```cs
public class Veterinary
{
	private AnimalRegister animals = null;
	private JsonOptions jsonOptions = null;

	public Veterinary()
	{
		jsonOptions = new JsonOptions();
		jsonOptions.CompactOutput = false;	// For pretty printing.
		jsonOptions.EscapeSlashCharacter = true;	// Escapes the '/' character in the output.
	}

	public void SaveAnimalRegister(string path)
	{
		string jsonResult = JsonProcessor.Serialize(animals, jsonOptions);
		File.WriteAllText(path, jsonResult);
	}
}
```

By default, the output is compact and the `/` character is escaped.

#### Maximum Depth

The `MaxDepth` property of the `JsonOptions` limits how deeply JSON arrays and objects can be nested, both when writing and reading JSON data. It is 256 by default. Data that is nested deeper throws a `JsonException`, rather than overflowing the stack, which can't be caught and stops your application. This protects you against malicious or broken data, as well as against object graphs that refer back to themselves.

```cs
JsonOptions jsonOptions = new JsonOptions();
jsonOptions.MaxDepth = 64;
```

#### Advanced

The `JsonOptions` also has a `SerializationDefinition` property to provide a custom serialization definition object which defines which processors and data structures should be used during the data transformation process. When left `null`, the default one will be used.

```cs
public class Veterinary
{
	private AnimalRegister animals = null;
	private JsonOptions jsonOptions = null;

	public Veterinary()
	{
		jsonOptions = new JsonOptions();
		jsonOptions.CompactOutput = false;	// For pretty printing.
		jsonOptions.EscapeSlashCharacter = true;	// Escapes the '/' character in the output.

		// Set a customized JSON serialization definition.
		JsonSerializationDefinition customDefinition = new JsonSerializationDefinition();
		customDefinition.UpdateUnityPrimitiveRepresentation(PrimitiveProcessingMethod.Sequence);
		jsonOptions.SerializationDefinition = customDefinition;
	}

	public void SaveAnimalRegister(string path)
	{
		string jsonResult = JsonProcessor.Serialize(animals, jsonOptions);
		File.WriteAllText(path, jsonResult);
	}
}
```

Some advantages of providing a custom serialization definition is, for example, when you wish to change the default key for saving type information, or if you would like that Unity-specific types (`Vector3`, `Color`, etc.) are serialized in a different way.

The key under which type information is saved, `jsi:type` by default, is set using the `TypeResolutionKey` property of the serialization definition. It applies to every `JsonType` attribute that doesn't set its own `KeyOverride`, both when serializing and deserializing. Null or empty keys aren't accepted.

```cs
JsonSerializationDefinition customDefinition = new JsonSerializationDefinition();
customDefinition.TypeResolutionKey = "$type";

JsonOptions jsonOptions = new JsonOptions();
jsonOptions.SerializationDefinition = customDefinition;

// Type information is now saved as, e.g. "$type": "Dog".
string json = JsonProcessor.Serialize(animals, jsonOptions);
```

Keep in mind that data serialized with one key can only have its type information resolved when it's deserialized with the same key.

**Note**: changing the `TypeResolutionKey` while data is being (de)serialized with the same serialization definition, e.g. on another thread, can have unexpected results: part of the data may be processed with the old key and part with the new one. Set the key before the definition is used, or use a separate definition for each key.

Please check out the [Serialization][AdvancedSerialization] documentation for more information about custom serialization definitions.

## Deserialization

Deserializing your data is (almost) as easy as serializing it. However, depending on whether you know beforehand what data you're about to process, the received result may differ.

If you don't know beforehand what the JSON data represents, you can deserialize it, and it will return you a generic data structure for you to search through, or further process in a way you see fit. JSON objects become a `Dictionary<string, object>` and JSON arrays a `List<object>`. Whole numbers are returned as an `int`, `long` or `ulong`, whichever is the smallest to hold them, and numbers with a fraction or exponent as a `double`. Strings, booleans and `null` are returned as is.

```cs
public class Veterinary
{
	public void LoadAnimalRegister(string path)
	{
		object unknownData = JsonProcessor.Deserialize(File.ReadAllText(path));
	}
}
```

If you do know, you can pass in a type for it to try and deserialize the JSON data into an instance of that type:

```cs
public class Veterinary
{
	private AnimalRegister animals = null;

	public void LoadAnimalRegister(string path)
	{
		animals = JsonProcessor.Deserialize<AnimalRegister>(File.ReadAllText(path));
	}
}
```

**Note**: the given target type is allowed to be a base class, or even an abstract class or interface, provided that it has the right type information available for it to be able to create an instance of the expected result. See the [Type Information](#type-information) section for more details.

You can also apply the JSON data to an object you already have. In that case, only the members defined by that object are read from the data, and everything else is skipped:

```cs
public class Veterinary
{
	private AnimalRegister animals = new AnimalRegister();

	public void LoadAnimalRegister(string path)
	{
		JsonProcessor.Deserialize(animals, File.ReadAllText(path));
	}
}
```

All of these methods also have an overload that reads from a `TextReader` instead of a string.

### Strict Reading

The JSON data is read strictly according to the [RFC 8259][Rfc8259] standard. Data that doesn't follow it throws a `JsonException`, rather than being guessed at. This includes, among others:

* Comments, trailing commas, single-quoted strings, and unescaped control characters in strings.
* Values that are not part of JSON, such as `NaN` or `Infinity`, and numbers with leading zeros.
* Empty data, or anything else than whitespace after the JSON value.
* The same key being present more than once in a JSON object.

When the data is valid JSON, but doesn't fit the target type, the deserialization fails with an exception as well. For example, a number with a fraction can't be stored in an integer member, and a number that is too large for the member's type is never cut off.

## Data Types

Next to your own objects, a set of common types is supported out of the box. Some of them come with a few details worth knowing:

* `float` and `double` values are written with the fewest digits that read back to the exact same value, independent of the culture of the device. JSON has no representation for `NaN` or infinite values, so these throw a `JsonException` when serialized.
* `DateTime` values are written in the ISO 8601 round-trip format, e.g. `"2026-03-14T10:30:00.0000000Z"`. Data written in the previous format can still be read.
* `Version` values are written in full, e.g. `"1.2.3.4"`.
* `Guid` and `decimal` values are written as strings.
* Nullable values, e.g. `int?`, are written as their value, or `null` when they have none.
* Unity types, such as `Vector3`, `Quaternion` and `Color`, are written as JSON objects by default, e.g. `{"x":1,"y":2,"z":3}`. See the [Advanced](#advanced) section to have them written as JSON arrays instead.

## Errors

When something goes wrong, a `JsonException` is thrown in most cases. When one of your objects can't be serialized, the exception that caused it is kept as its `InnerException`, so that you can see where the failure came from. When the data can't be applied to your objects during deserialization, the exception of the serialization system, e.g. a `SerializationException` for a missing [required value](#required-values), is thrown as is.

## Async Processing

Large amounts of data may take a while to process. Each of the `Serialize` and `Deserialize` methods has an async counterpart, `SerializeAsync` and `DeserializeAsync`, which does the work on a background thread and returns a `Task`. They optionally accept a `CancellationToken` to stop the work early. When cancelled, the work stops at the next value and the returned task is cancelled.

```cs
public class Veterinary
{
	private AnimalRegister animals = null;
	private CancellationTokenSource cancellationSource = null;

	public async Task SaveAnimalRegisterAsync(string path)
	{
		cancellationSource = new CancellationTokenSource();

		try
		{
			string jsonResult = await JsonProcessor.SerializeAsync(animals, null, cancellationSource.Token);
			File.WriteAllText(path, jsonResult);
		}
		catch (OperationCanceledException)
		{
			Log.Info($"Saving the animal register to {path} was cancelled.");
		}
	}

	public void CancelSaving()
	{
		cancellationSource?.Cancel();
	}
}
```

**Note**: the work, including any [callbacks](#callbacks) on your objects, runs on a background thread. These must therefore not use Unity APIs that only work on the main thread. Also, don't change the objects you passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.

## Parallel Processing

Large collections and objects with many members can be processed in parallel, spreading the work over multiple threads. This is disabled by default. It can be enabled for the default serialization definition using the `JsonProcessor.ParallelProcessingEnabled` property, or for a custom one by creating it with parallel processing enabled:

```cs
// For the default serialization definition.
JsonProcessor.ParallelProcessingEnabled = true;

// For a custom serialization definition.
JsonOptions jsonOptions = new JsonOptions();
jsonOptions.SerializationDefinition = new JsonSerializationDefinition(true);
```

The result is the same as without parallel processing, the order of the values is kept. Only collections and objects with enough values (64 or more) are processed in parallel, and nested ones are not split up further.

**Note**: just like in the [async](#async-processing) case, the [callbacks](#callbacks) on your objects may be called from a background thread when parallel processing is enabled. Also, the gain depends heavily on your data and platform: work that allocates a lot of memory, like (de)serializing many small objects, may even be slower when run in parallel in the Unity Editor. Measure before enabling it.

## Callbacks

During the JSON (de)serialization process, objects can request to be notified when they will be (de)serialized, or when that process is done. This can help in case an object needs something done before it is being processed, e.g. pre-process or transform some data. These callbacks can be defined on methods of the target object by using the following attributes:

* `OnJsonSerializing` when the object is about to get serialized.
* `OnJsonSerialized` when the object is done being serialized.
* `OnJsonDeserializing` when the object is about to be deserialized.
* `OnJsonDeserialized` when the object is done being deserialized.

```cs
[JsonObject]
public abstract class Animal
{
	[OnJsonSerializing]
	private void OnSerializing()
	{
		Log.Info($"Serializing animal of type {this.GetType().Name} with name {name}.");
	}

	[OnJsonSerialized]
	private void OnSerialized()
	{
		Log.Info($"Serialized animal of type {this.GetType().Name} with name {name}.");
	}

	[OnJsonDeserializing]
	private void OnDeserializing()
	{
		Log.Info($"Deserializing animal of type {this.GetType().Name}. No name is available yet.");
	}

	[OnJsonDeserialized]
	private void OnDeserialized()
	{
		Log.Info($"Deserialized animal of type {this.GetType().Name} with name {name}.");
	}
}
```

Each of these callbacks may accept parameters. A parameter of type `IProcessor` receives the data processor that is currently processing your object (see the [Advanced Serialization][AdvancedSerialization] topic for more information). A parameter of type `IDictionary` (or `IList` for objects serialized as JSON arrays) receives the data structure your object is being serialized to or deserialized from. Any other parameter receives its default value.

## Example

In the topics discussed above, you'll have read small tidbits of example code. Most of these can be read in full below.

```cs
[JsonArray]
public class VeterinaryAppointment
{
	[JsonIndex(0)]
	private DateTime date;
	[JsonIndex(1)]
	private string reason;
}
```

```cs
[JsonEnumString]
public enum TaxonomyClass
{
	None,
	Mammal,
	[JsonEnumAlias("Scaly-boy")]
	Reptile,
	[JsonEnumAlias("Birb")]
	Bird
}
```

```cs
[JsonObject,
JsonType(typeof(Cat), KeyOverride = "animalType", Value = AnimalType.CAT),
JsonType(typeof(Dog), KeyOverride = "animalType", Value = AnimalType.DOG),
JsonType(typeof(Crocodile), Value = "Kroko"),
JsonType(typeof(Pigeon), Value = "Dove")]
public abstract class Animal
{
	[JsonField, JsonRequired]
	private string name;
	[JsonField]
	private float weight;
	[JsonField]
	private DateTime dateOfBirth;
	[JsonField("Taxonomy")]
	private TaxonomyClass classification;
	[JsonField]
	private VeterinaryAppointment nextAppointment;
	[JsonField, JsonRequired]
	private AnimalType animalType;

	public Animal(AnimalType animalType)
	{
		this.animalType = animalType;
	}

	[OnJsonSerializing]
	private void OnSerializing()
	{
		Log.Info($"Serializing animal of type {this.GetType().Name} with name {name}.");
	}

	[OnJsonSerialized]
	private void OnSerialized()
	{
		Log.Info($"Serialized animal of type {this.GetType().Name} with name {name}.");
	}

	[OnJsonDeserializing]
	private void OnDeserializing()
	{
		Log.Info($"Deserializing animal of type {this.GetType().Name}. No name is available yet.");
	}

	[OnJsonDeserialized]
	private void OnDeserialized()
	{
		Log.Info($"Deserialized animal of type {this.GetType().Name} with name {name}.");
	}
}
```

```cs
[JsonObject]
public class Cat : Animal
{
	[JsonField]
	private Color32 furColor;
	[JsonField]
	private bool chipped;

	public Cat()
	: base(AnimalType.CAT)
	{ }
}
```

```cs
[JsonObject]
public class Dog : Animal
{
	[JsonField]
	private Color furColor;
	[JsonField]
	private bool neutered;

	public Dog()
	: base(AnimalType.DOG)
	{ }
}
```

```cs
[JsonObject]
public class AnimalRegister
{
	[JsonField(Key = "AnimalRegister")]
	private List<Animal> registeredAnimals = new List<Animal>();
}
```

```cs
public class Veterinary
{
	private AnimalRegister animals = null;
	private JsonOptions jsonOptions = null;

	public Veterinary()
	{
		jsonOptions = new JsonOptions();
		jsonOptions.CompactOutput = false;	// For pretty printing.
	}

	public void LoadAnimalRegister(string path)
	{
		animals = JsonProcessor.Deserialize<AnimalRegister>(File.ReadAllText(path));
	}

	public void SaveAnimalRegister(string path)
	{
		string jsonResult = JsonProcessor.Serialize(animals, jsonOptions);
		File.WriteAllText(path, jsonResult);
	}
}
```

Check out the JSON sample scene to see this tool in action!

[Logo]: ./Images/ImpossibleOddsLogo.png
[AdvancedSerialization]: ./Serialization.md
[Rfc8259]: https://www.rfc-editor.org/rfc/rfc8259
