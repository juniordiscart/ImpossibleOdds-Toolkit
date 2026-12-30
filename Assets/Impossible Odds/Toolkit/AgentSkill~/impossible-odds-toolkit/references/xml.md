# XML

Namespace and assembly: `ImpossibleOdds.Xml`. Also references `ImpossibleOdds.Serialization` and `ImpossibleOdds.Core`.

This is not `System.Xml.Serialization`. The toolkit's `XmlElement`, `XmlAttribute` and `XmlType` attributes share their names with the ones in `System.Xml.Serialization` (and `XmlElement` with `System.Xml.XmlElement`). Don't import those namespaces in the same file, or qualify the names.

## Contents

- Marking types
- Lists, dictionaries, nulls, CDATA
- Serializing and deserializing
- Type information, enums, required values, callbacks
- Options, async, parallel
- Pitfalls

## Marking types

A type needs `[XmlObject]`, and only marked members are included. Members can be fields or properties, at any access level:

- `[XmlElement]`: a child element.
- `[XmlAttribute]`: an attribute. Only for simple values.
- `[XmlListElement]`: a list or array (any `IList`, or a list interface such as `IList<T>`), with one child element per entry.
- `[XmlCData]`: a CDATA section.

Each takes an optional name. The member's name is the default.

```cs
[XmlObject(RootName = "Save")]	// Element name when this is the document root. The default is the type name.
public class SaveGame
{
	[XmlAttribute("version")]
	private int version = 2;
	[XmlElement]
	private string playerName;
	[XmlListElement("Items", EntryName = "Item")]	// The default entry name is "Entry".
	private List<InventoryItem> items = new List<InventoryItem>();
	[XmlElement("Stats")]
	private Dictionary<string, int> stats = new Dictionary<string, int>();
}

[XmlObject]
public class InventoryItem
{
	[XmlAttribute]
	private string id;
	[XmlAttribute]
	private int count;
}
```

The object passed to `Serialize` must have `[XmlObject]`, otherwise a `SerializationException` is thrown. When deserializing, the root element's name must match the target type's root name (`RootName`, or the type name; case-sensitive), or the sub-type's when the data holds `xsi:type` for one; otherwise a `SerializationException` is thrown. Renaming a root type or its `RootName` breaks loading of older data: keep `RootName` at the old name.

## Lists, dictionaries, nulls and CDATA

- When reading a list, child elements not named after `EntryName` are skipped.
- **Dictionaries** go on an `[XmlElement]` member. Each key becomes an element name. Keys that aren't valid XML names are encoded (`"Golden Globes"` → `Golden_x0020_Globes`, `"1"` → `_x0031_`) and decoded when reading. A key that's empty once converted throws an `XmlException`.
- **Null** `[XmlElement]`, `[XmlListElement]` and `[XmlCData]` members, list entries and dictionary values are written as `xsi:nil="true"` and read back as `null` (clearing an existing value). An empty element without `xsi:nil` reads as an empty value (for example `""`). To leave null members out instead: `new XmlSerializationDefinition { NullValueHandling = NullValueHandling.Ignore }`, or per member `[XmlElement(NullValueHandling = NullValueHandling.Ignore)]`. Null `[XmlAttribute]` members are always left out (an attribute can't hold null); a required one throws when writing. A nil element for an `int` member throws.
- `Nullable<T>` members are supported.
- **Nested lists** (`List<List<int>>`): `[XmlListElement("Grid", "Row", "Cell")]` (or `EntryName = "Row", NestedEntryNames = new[] { "Cell" }`) names the entries per level. A named level is checked when reading; an unnamed level (`null`, empty, or beyond the given names) keeps its written names and accepts any name. `EntryName` defaults to `Entry`, so the outer level is checked unless it's set to `null`. There is no separate nested-list attribute.
- **Custom list types** (a class implementing `IList`, e.g. `class Season : List<string>`): mark the type with `[XmlList(EntryName = "Episode")]`. Its `[XmlAttribute]` members become attributes of the list element; any other member attribute throws an `XmlException`. `[XmlType]` on a custom list must not use `SetAsElement`. Like other objects, custom lists are created with their parameterless constructor.
- **CDATA:** a `string` is written as is, and a `byte[]` as Base64. Any other type goes through `BinaryFormatter`, which is insecure and obsolete. Convert other data to `string` or `byte[]` yourself, for example in a serialization callback.

## Serializing and deserializing

All methods are on the static `XmlProcessor`.

```cs
using (StreamWriter writer = File.CreateText(path))
{
	XmlProcessor.Serialize(saveGame, writer, options);	// Order: object, result store, options.
}

string xml = XmlProcessor.Serialize(saveGame);	// Or into a StringBuilder.

SaveGame loaded = XmlProcessor.Deserialize<SaveGame>(xmlString);	// Also from a TextReader or an XDocument.
XDocument document = XmlProcessor.Deserialize(xmlString);	// Untyped: an XDocument to query.
XmlProcessor.Deserialize(existingSave, xmlString);	// Applies the data to an existing instance.
```

- Use `Serialize(obj, writer, options)`. The `Serialize(obj, options, writer)` and `Serialize(obj, options, stringBuilder)` overloads are obsolete.
- Serializing to a `string` or `StringBuilder` writes `encoding="utf-16"` in the header, because .NET strings are UTF-16. When writing the result to a UTF-8 file, serialize straight into a `StreamWriter`, or set `HideHeader = true`.
- When reading from a string or reader, only the elements and attributes the target type consumes are kept. Everything else is skipped. This toolkit isn't meant for arbitrary XML: use `XDocument` for that.
- When applying to an existing instance, members missing from the XML keep their current value (unless they're required).

## Type information

Declare subtypes on the base with `[XmlType]`. The type goes into an `xsi:type` attribute:

```cs
[XmlType(typeof(Movie)),
XmlType(typeof(Series), Value = "TV")]
public abstract class Production
{
	[XmlAttribute]
	private string title;
}

[XmlObject]
public class Movie : Production
{ }
```

- The attribute can also go on the subtype, pointing to the base, when the base can't know about it: `[XmlObject, XmlType(typeof(Production), Value = "Documentary")]`.
- A subtype without its own marker uses the marker of its closest ancestor.
- `SetAsElement = true` writes the type marker as a child element instead of an attribute. `KeyOverride` changes its name. Combined with an enum `Value`, the type can come from an existing member.
- When assemblies are loaded at runtime, call `SerializationUtilities.ClearCaches()` (namespace `ImpossibleOdds.Serialization`) so their subtypes are found.

## Enums

`[XmlEnumString]` on the enum writes names instead of numbers. `[XmlEnumAlias("text")]` on a member sets a custom name. `[Flags]` enums are written as a comma-separated list (`Comedy, Drama`), so don't use `,` in aliases. Enums used as dictionary keys need `[XmlEnumString]` to produce valid element names.

## Required values

`[XmlRequired]` throws a `SerializationException` when the element or attribute is missing. `[XmlRequired(NullCheck = true)]` also rejects `xsi:nil`.

## Callbacks

`[OnXmlSerializing]`, `[OnXmlSerialized]`, `[OnXmlDeserializing]` and `[OnXmlDeserialized]` mark methods with no parameters, or that take the `XElement` being written or read (an `object` parameter gets it too), and/or an `IProcessor`.

```cs
[OnXmlDeserialized]
private void OnDeserialized(XElement element)
{
	// Derive values that aren't part of the data, e.g. a lookup.
	itemsById = items.ToDictionary(i => i.Id);
}
```

## Options

```cs
XmlOptions options = new XmlOptions();
options.CompactOutput = false;	// Indented. The default is compact.
options.HideHeader = true;	// Leave out <?xml ...?>.
options.Encoding = Encoding.UTF8;	// A TextWriter's own encoding may still win.
options.ReaderSettings = new XmlReaderSettings();	// Used when reading.
options.SerializationDefinition = new XmlSerializationDefinition();
```

`XmlSerializationDefinition.UpdateUnityPrimitiveRepresentation(XmlPrimitiveProcessingMethod.Attributes)` writes Unity types such as `Vector3` as attributes (`<Position x="1" y="2" z="3" />`) instead of child elements, the default. The project-wide default is in _Project Settings > Impossible Odds_. The 1.x enum values were renamed: they're now `Attributes` and `Elements`.

## Async and parallel

- `SerializeAsync` and `DeserializeAsync` work on a background thread, with an optional `CancellationToken` after the options. Cancelling makes awaiting throw an `OperationCanceledException`. Callbacks run on that thread, so don't use the Unity API in them.
- Parallel processing (`new XmlSerializationDefinition(true)`, or its `ParallelProcessingEnabled` property) is off by default. It only applies to 64 or more entries, and keeps order. It's often slower in the Editor, so measure.

## Errors

- Only two exception types come out of `XmlProcessor` while (de)serializing: `ImpossibleOdds.Xml.XmlException` (never `System.Xml.XmlException`, which becomes its `InnerException`) and `SerializationException` (including a throwing callback or property, with its exception as `InnerException`). Null arguments throw `ArgumentNullException`; cancellation `OperationCanceledException`.
- Data that doesn't fit the objects (missing required value, `xsi:nil` into a value type, a fraction into an `int`, invalid text) throws a `SerializationException`.
- `float`/`double` infinity is written as `INF`/`-INF` (XML Schema) and read back, also .NET's `Infinity`; `NaN` round-trips. A number too large for its type (e.g. `1e40` for `float`) throws `SerializationException`.
- Invalid XML, and what XML can't represent, throws an `XmlException`, e.g. a control character XML can't hold, a null required attribute, an empty dictionary key, invalid CDATA Base64, an XML attribute used where it can't be (e.g. `[XmlListElement]` on a non-list).

## Pitfalls

- **Deserialized objects are created with their parameterless constructor**, public or not, so a member missing from the XML keeps its field initializer. A class without one is created uninitialized (`null`/`0`): use `[OnXmlDeserialized]` to fill in defaults.
- Unmarked types and members are skipped silently. The root type must have `[XmlObject]`.
- `[XmlAttribute]` on a list or complex object doesn't work. Use `[XmlElement]` or `[XmlListElement]`.
- Name clashes with `System.Xml.Serialization` attributes, as described at the top.
