# JSON

Namespace and assembly: `ImpossibleOdds.Json`. Also references `ImpossibleOdds.Serialization` and `ImpossibleOdds.Core`.

## Contents

- Marking types
- Serializing and deserializing
- Type information (inheritance)
- Enums, required values, callbacks
- Options, async, parallel
- Supported types and errors
- Pitfalls

## Marking types

Nothing is serialized unless it's marked. A type needs `[JsonObject]` (written as a JSON object) or `[JsonArray]` (written as a JSON array). Only members marked `[JsonField]` or `[JsonIndex]` are included. Fields and properties both work, at any access level, including private. Serializing an unmarked custom type throws a `SerializationException`.

```cs
[JsonObject]
public class PlayerProfile
{
	[JsonField]
	private string name;
	[JsonField("lvl")]	// Custom key. Same as [JsonField(Key = "lvl")].
	private int level;
	[JsonField]
	public List<string> Unlocks { get; set; }
	private int cachedScore;	// Not marked: never written or read.
}

[JsonArray]
public class Waypoint
{
	[JsonIndex(0)]
	private float x;
	[JsonIndex(1)]
	private float y;
}
```

- `[JsonArray]` indices are shared across the inheritance chain. If a base class uses 0-2, a subclass starts at 3.
- Structs can be marked too.
- Plain collections (`List<T>`, arrays, `Dictionary<TKey, TValue>`) and the built-in types (see below) need no attribute. Dictionary keys are written as strings and converted back to the key type, so `Dictionary<int, string>` works.

## Serializing and deserializing

All methods are on the static `JsonProcessor`, and all take an optional `JsonOptions` as the last regular parameter.

```cs
string json = JsonProcessor.Serialize(profile);
JsonProcessor.Serialize(profile, stringBuilder);	// Or a TextWriter.

PlayerProfile loaded = JsonProcessor.Deserialize<PlayerProfile>(json);	// Also from a TextReader.
object loose = JsonProcessor.Deserialize(json);	// Untyped: see below.
JsonProcessor.Deserialize(existingProfile, json);	// Applies the data to an existing instance.
```

- Untyped deserialization returns `Dictionary<string, object>` for objects and `List<object>` for arrays (not `ArrayList`, as in 1.x). Whole numbers become `int`, `long` or `ulong` (the smallest that fits), other numbers `double`.
- Deserializing into an existing instance only touches the members present in the data. Unknown keys in the data are skipped. With a custom `SerializationDefinition`, that skipping needs the definition to implement `ISerializationConfigurationProvider`; otherwise all data is read.

## Type information

To deserialize a base type, abstract class or interface into the right subclass, declare the subtypes with `[JsonType]` on the base. The type is written under the key `jsi:type`:

```cs
[JsonObject,
JsonType(typeof(Sword)),
JsonType(typeof(Bow), Value = "ranged")]	// Custom value. The default is the type's name.
public abstract class Weapon
{
	[JsonField]
	private int damage;
}

[JsonObject]
public class Sword : Weapon
{ }

Weapon weapon = JsonProcessor.Deserialize<Weapon>(json);	// A Sword or Bow, based on "jsi:type".
```

- **When the base type can't know its subtypes** (for example, the subtype is in another assembly), put the attribute on the subtype and point it to the base: `[JsonObject, JsonType(typeof(Weapon), Value = "staff")] public class Staff : Weapon`.
- A subtype without its own `[JsonType]` is written with the marker of its closest ancestor that has one.
- Values must be unique within an inheritance chain.
- `KeyOverride` uses one of the object's own fields as the type marker, for example `JsonType(typeof(Cat), KeyOverride = "animalType", Value = AnimalType.Cat)` when `animalType` is a `[JsonField]`.
- The default key can be changed for a whole definition with `JsonSerializationDefinition.TypeResolutionKey`. Data can only be read back with the key it was written with.
- `[JsonArray]` types use `[JsonTypeIndex(typeof(Sub))]` instead. The marker goes at index 0 by default (set `IndexOverride` to change it), so the members start at 1. A member at the default index (or with the default `jsi:type` key) throws a `SerializationException`; only an explicit `IndexOverride`/`KeyOverride` may point at a member, which then holds the type marker.
- When assemblies are loaded at runtime, call `SerializationUtilities.ClearCaches()` (namespace `ImpossibleOdds.Serialization`) so their subtypes are found.

## Enums

Enums are written as their number by default. `[JsonEnumString]` on the enum writes names instead, which keeps saved data valid when the enum is reordered. `[JsonEnumAlias("text")]` on a member sets a custom name (one per member). Both the name and the alias are accepted when reading.

```cs
[JsonEnumString]
public enum Difficulty
{
	Easy,
	[JsonEnumAlias("normal")]
	Medium,
	Hard
}
```

## Required values

`[JsonRequired]` on a `[JsonField]` throws a `SerializationException` when the key is missing from the data. `[JsonRequired(NullCheck = true)]` also rejects `null`. Only works on `[JsonObject]` types, not on `[JsonArray]` types.

**Null members are written as `null` by default.** To leave them out, set `new JsonSerializationDefinition { NullValueHandling = NullValueHandling.Ignore }` (pass it via `JsonOptions.SerializationDefinition`), or per member: `[JsonField(NullValueHandling = NullValueHandling.Ignore)]` (or `Include` to override a definition set to `Ignore`). `[JsonRequired]` members are always written; `[JsonRequired(NullCheck = true)]` with a null value **throws when serializing**. List entries, `[JsonArray]` indices and dictionary values are always written; anonymous objects follow the definition.

Reading: a `null` in the data is assigned (it clears an existing value); a missing key leaves the member untouched, with no warning. **A `null` for a type that can't hold it (`int`, a `List<int>` entry, a `Dictionary<string, int>` value) throws** instead of becoming `0`: use `int?` for values that may be null.

## Callbacks

Methods marked `[OnJsonSerializing]`, `[OnJsonSerialized]`, `[OnJsonDeserializing]` or `[OnJsonDeserialized]` are called around (de)serialization. They can have no parameters, or take an `IDictionary` (an `IList` for `[JsonArray]` types) with the raw data, and/or an `IProcessor`. An `object` parameter receives the data, not the processor.

```cs
[OnJsonDeserialized]
private void OnDeserialized()
{
	// Derive values that aren't part of the data, e.g. a lookup.
	unlockSet = new HashSet<string>(Unlocks);
}
```

## Options

```cs
JsonOptions options = new JsonOptions();
options.CompactOutput = false;	// Pretty print. The default is compact.
options.EscapeSlashCharacter = false;	// '/' is escaped by default.
options.MaxDepth = 64;	// Nesting limit when reading and writing. The default is 256.
options.SerializationDefinition = myDefinition;	// null: the default JSON definition.
```

A custom definition changes behaviour for every type it processes:

```cs
JsonSerializationDefinition definition = new JsonSerializationDefinition();
definition.TypeResolutionKey = "$type";
definition.UpdateUnityPrimitiveRepresentation(PrimitiveProcessingMethod.Sequence);	// Vector3 as [x,y,z] instead of {"x":..}. Namespace: ImpossibleOdds.Serialization.Processors.
```

Don't change a definition while it's in use on another thread. To support types that aren't handled by default (such as `Uri`), add a custom processor (see the serialization reference).

## Async and parallel

- `SerializeAsync` and `DeserializeAsync` run on a background thread and take an optional `CancellationToken` after the options: `await JsonProcessor.SerializeAsync(profile, null, token)`. When cancelled, awaiting throws an `OperationCanceledException`. Callbacks then run on that thread, so **no Unity API in callbacks** and don't touch the object until the task is done. Not available on WebGL (no threads).
- Parallel processing is off by default. Turn it on with `JsonProcessor.ParallelProcessingEnabled = true` (default definition) or `new JsonSerializationDefinition(true)`. It only applies to collections and objects with 64 or more values. It's often slower in the Editor for allocation-heavy data, so measure before enabling it.

## Supported types

Primitives, `string`, `decimal`, `Guid`, `DateTime` (ISO 8601 round-trip string), `TimeSpan` (constant-format string, e.g. `"1.02:03:04.5000000"`; numbers read as ticks), `Version`, `IPAddress` and `IPEndPoint` (strings), enums, `Nullable<T>`, lists, arrays, dictionaries, and Unity's `Vector2/3/4`, `Vector2Int/3Int`, `Quaternion`, `Color`, `Color32` (as objects by default). Other types need a marking attribute or a custom processor. Instances of anonymous types (`new { id = 5 }`) are serialized as plain JSON objects. That JSON deserializes like any other object, into a `Dictionary<string, object>` or a type of your own with matching members; only the anonymous type itself can't be a deserialization target.

## Errors

- Invalid JSON throws a `JsonException`. The reader is strict RFC 8259: comments, trailing commas, single quotes, `NaN`/`Infinity`, leading zeros, duplicate keys, empty input and trailing content are all rejected. Exception: members skipped when deserializing onto an existing object only have to be valid JSON, so duplicate keys there go unnoticed. Don't hand-write JSON test data with comments or trailing commas.
- Writing `NaN` or infinity throws a `JsonException`. A number too large for a `float` (e.g. `1e40`) throws `SerializationException` when read, rather than becoming infinity.
- Only two exception types come out of `JsonProcessor` while (de)serializing: `JsonException` (invalid JSON, `NaN`) and `SerializationException` (everything about the data or objects, including a throwing callback or property, with its exception as `InnerException`). Null arguments throw `ArgumentNullException`; cancellation `OperationCanceledException`.
- Valid JSON that doesn't fit the target (a fraction into an `int`, a number too large for its type, a missing required value), and objects that can't be serialized (no `[JsonObject]`, a required member with `NullCheck` that is null, a cycle), throw a `SerializationException`, not wrapped in a `JsonException`. Values are never silently truncated.

## Pitfalls

- **Deserialized objects are created with their parameterless constructor**, public or not, so a member missing from the data keeps its field initializer, e.g. `= new List<string>()`. A class without a parameterless constructor is created uninitialized: missing members are `null` or `0`, so fill them in an `[OnJsonDeserialized]` callback.
- Unmarked members are silently skipped. When a value doesn't round-trip, first check that the member has `[JsonField]` and its type has `[JsonObject]`.
- The keys in the output aren't in declaration order. Don't rely on key order.
- `System.Text.Json`, `Newtonsoft.Json` and `UnityEngine.JsonUtility` attributes (`[JsonProperty]`, `[SerializeField]`, …) have no effect on this serializer.
- Code written for 1.x: untyped arrays are now `List<object>`, `TypeResolveKey` is now `TypeResolutionKey`, and the reader no longer accepts lenient JSON.
