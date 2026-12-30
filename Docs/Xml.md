# ![Impossible Odds Logo][Logo] C# Toolkit - XML

XML is a structured data format that is commonly used in a wide area of applications and is able to describe complex objects in a human readable way. The C# language already provides support for XML out of the box by just including the `System.Xml` namespace in your script. One big downside of this built-in tool is that only public fields and properties can be processed, or you need to start fiddling with the `DataContractSerializer` which applies namespace values overzealously and is not very intuitive to use.

This toolkit's aim on XML is to provide an easy to use tool with a great degree of control without having to write custom functions per class to get the desired behaviour:

* Define whether members are serialized as child elements or attributes.
* Support for CDATA sections.
* Save type information and keep the inheritance chain intact.
* Serialization callbacks when your objects are about to be processed.
* Asynchronous (de)serialization that can be cancelled, and optional parallel processing of large data sets.

The XML functionality described here is all available in the `ImpossibleOdds.Xml` namespace. Include this in your script to get started!

## Setup

To have your custom objects be recognized by the XML processor, they must be decorated with the `XmlObject` attribute. This notifies the XML framework that your object should be taken into consideration. To create child nodes in the XML element, you can use two different kinds of attributes on the members:

* The `XmlElement` attribute creates a child element of the element, or
* The `XmlAttribute` attribute creates an attribute on the element.

Both of these can also take an optional key, which will override the name of the attribute or element of the value. When left empty, it will use the member's name as defined in the object.

```cs
[XmlObject]
public class Actor
{
	[XmlAttribute("Name")]
	private string name = string.Empty;
	[XmlElement("Biography")]
	private string bio = string.Empty;
	[XmlElement("DateOfBirth")]
	private DateTime dateOfBirth = DateTime.MinValue;
}
```

A serialized result of an `Actor` object could look something like this:

```xml
<Actor Name="Bob Odenkirk">
  <Biography>Robert John Odenkirk was born in Berwyn...</Biography>
  <DateOfBirth>1962-10-22T00:00:00.0000000</DateOfBirth>
</Actor>
```

**Note**: XML attributes can only represent a singular, non-complex value. Keep this in mind when placing it above a member!

When your object would function as the root of the XML document, you can provide the `XmlObject` attribute with an optional `RootName` value. If no root name is specified, then the name of the type is used. The object you serialize must always be decorated with the `XmlObject` attribute, or the XML processor will throw a `SerializationException`.

When deserializing, the root element must have that same name, so that data meant for another type isn't read by accident. A root element with a different name throws a `SerializationException`, also when only its casing differs. When the data holds [type information](#type-information) for a sub-type, the root element is expected to have the name of that sub-type instead, as an instance of it wrote the data. Keep this in mind when renaming a root type or changing its `RootName`: data written before the change no longer loads, unless you set the `RootName` to the old name.

```cs
[XmlObject(RootName = "IMDB")]
public class MovieDatabase
{
	// Implementation details omitted...
}
```

The XML document's root would look like this:

```xml
<?xml version="1.0" encoding="utf-8"?>
<IMDB xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
  Inside elements omitted...
</IMDB>
```

The `xsi` namespace is always declared on the root element. It is used for storing type information and marking `null` values, as described further below.

### Arrays and lists

When your object contains a list or array with data that needs to be included in the XML document, you can use the `XmlListElement` attribute on that member. It allows you to define a custom name for the elements in the list using the optional `EntryName` property. When left open, the default name `Entry` will be used. The member must be of a type that implements the `IList` interface, e.g. an array or a `List<T>`, or be a list interface such as `IList<T>` or `IReadOnlyList<T>`, which is read back as a `List<T>`.

```cs
[XmlObject(RootName = "IMDB")]
public class MovieDatabase
{
	[XmlListElement("Actors", EntryName = "Actor")]
	private List<Actor> actors = new List<Actor>();
}
```

An example output of such an object could be:

```xml
<?xml version="1.0" encoding="utf-8"?>
<IMDB xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
  <Actors>
    <Actor Name="Bob Odenkirk">
      <Biography>Robert John Odenkirk was born in Berwyn...</Biography>
      <DateOfBirth>1962-10-22T00:00:00.0000000</DateOfBirth>
    </Actor>
    <Actor Name="Christian Bale">
      <Biography>Christian Charles Philip Bale was born in Pembrokeshire...</Biography>
      <DateOfBirth>1974-01-30T00:00:00.0000000</DateOfBirth>
    </Actor>
  </Actors>
</IMDB>
```

When reading the list back in, child elements that aren't named after the `EntryName` are skipped.

#### Nested lists

For lists of lists, e.g. `List<List<int>>`, the `XmlListElement` attribute can also name the entries of the nested lists, with its `NestedEntryNames` property. `EntryName` names the entries of the list itself, the first nested name the entries of the lists inside it, the second the entries of the lists inside those, and so on. The names can also be passed to the constructor, after the element's name:

```cs
[XmlObject]
public class Seating
{
	[XmlListElement("Seats", "Row", "Seat")]	// Same as: EntryName = "Row", NestedEntryNames = new[] { "Seat" }
	private List<List<string>> seats = new List<List<string>>();
}
```

```xml
<Seats>
  <Row>
    <Seat>Alice</Seat>
    <Seat>Bob</Seat>
  </Row>
  <Row>
    <Seat>Charlie</Seat>
  </Row>
</Seats>
```

The same rule applies on each level of nesting:

* A level with a name has its entries written with that name. When reading, entries with another name are skipped.
* A level without a name, i.e. a `null` or empty name, or a level beyond the given names, keeps the element names its entries are written with, e.g. `Entry` for simple values, or the `EntryName` of a [custom list](#custom-lists). When reading, entries of any name are accepted, unless a custom list names them.

Only entries that hold a list are named further, based on their value rather than their declared type, so the members of objects inside the lists keep their names, and the lists inside a `List<object>` are named too.

The example below stores the same tile map twice. Without nested names, only the entries of the outer array are named, and the entries of the inner arrays keep the name `Entry`. With nested names, the first two levels get a name of their own. The third level isn't named, so like the inner arrays of the first member, its entries keep the name they're written with and accept any name when reading.

```cs
[XmlObject]
public class TileMap
{
	[XmlListElement("Rows", "Row")]
	private int[][] rows = null;

	[XmlListElement("Layers", "Layer", "Row")]
	private int[][][] layers = null;
}
```

```xml
<TileMap>
  <Rows>
    <Row>
      <Entry>1</Entry>
      <Entry>0</Entry>
    </Row>
  </Rows>
  <Layers>
    <Layer>
      <Row>
        <Entry>1</Entry>
        <Entry>0</Entry>
      </Row>
    </Layer>
  </Layers>
</TileMap>
```

#### Custom lists

Your own list types, i.e. classes or structs that implement the `IList` interface, can be marked with the `XmlList` attribute. Their entries are processed like those of any other list, and are named after the attribute's `EntryName` property, which defaults to `Entry`. On top of that, members of the list type that are marked with the `XmlAttribute` attribute are saved as attributes of the list element. Other member attributes aren't supported on custom lists, and will throw an `XmlException`.

```cs
[XmlList(EntryName = "Episode")]
public class Season : List<string>
{
	[XmlAttribute]
	public int Number;
}

[XmlObject]
public class Series
{
	[XmlElement("Season")]
	private Season season = new Season();
}
```

```xml
<Season Number="1">
  <Episode>Pilot</Episode>
  <Episode>Cat's in the Bag...</Episode>
</Season>
```

Custom lists support the `XmlRequired` attribute, the serialization callbacks and type information through the `XmlType` attribute, but the type information can only be stored in an attribute, as the child elements are its entries. When a custom list is placed on a member with the `XmlListElement` attribute, the `EntryName` of the member takes precedence over the one of the list. A custom list is created using its parameterless constructor when deserializing, as lists need it to set up their storage.

### Dictionaries

Dictionaries can be placed on a member with the `XmlElement` attribute. Each entry of the dictionary is saved as a child element, where the key is used as the name of the element:

```cs
[XmlObject]
public class Series : Production
{
	[XmlElement("Awards")]
	private Dictionary<string, int> awards = new Dictionary<string, int>();
}
```

```xml
<Awards>
  <Emmys>16</Emmys>
  <Golden_x0020_Globes>2</Golden_x0020_Globes>
</Awards>
```

Since element names are restricted in what characters they can contain, keys that aren't valid XML names, e.g. ones containing spaces or starting with a digit, are encoded using `XmlConvert.EncodeLocalName` and decoded again when deserializing. In the example above, the key `Golden Globes` is saved as `Golden_x0020_Globes`, and the numeric key `1` would be saved as `_x0031_`. Keys that are valid names already are kept as they are. Any non-empty key is supported this way, but a key that is empty once serialized will throw an `XmlException`.

### Null values

To tell a `null` value apart from an empty one, e.g. an empty string or list, `null` values are written as an element marked with the `xsi:nil` attribute:

```xml
<Actor Name="Bob Odenkirk">
  <Biography xsi:nil="true" />
  <DateOfBirth>1962-10-22T00:00:00.0000000</DateOfBirth>
</Actor>
```

Such elements are deserialized back to `null`, whereas empty elements that aren't marked produce empty values. Nullable value types, e.g. `int?`, are supported as well.

Members follow the same rules as JSON members:

* **Writing**: by default, members with the `XmlElement`, `XmlListElement` or `XmlCData` attribute and a `null` value are written as a nil element. Set the `NullValueHandling` property of the serialization definition to `NullValueHandling.Ignore` to leave them out instead, or override it per member with the `NullValueHandling` property of the member's attribute. A member marked with `XmlRequired` is always written, and throws when its value is `null` and `NullCheck` is enabled. Entries of lists and values of dictionaries are always written.
* **Attributes**: an XML attribute can't represent a `null` value, so members with the `XmlAttribute` attribute are always left out when their value is `null`. A required one throws instead, as leaving it out would fail its own required check when read.
* **Reading**: a nil element assigns `null` to the member, also when deserializing onto an existing object, while a member that isn't present is left untouched. An `XmlCData` element without a CDATA section is read as `null` too. A `null` value for a type that can't hold it, e.g. a nil element for an `int`, throws rather than becoming `0`.

### CDATA

One of the more unique features of XML is the ability to embed pieces of arbitrary data, that is to say, its contents are not altered/processed by the internal XML parser. This allows, for example, adding the binary data of an image to be inserted right in between the other, structured data. In the XML document, this is stored in a CDATA section, and it is also supported by this XML tool! Simply place the `XmlCData` attribute above a member of your object, and its binary representation will be included!

```cs
[XmlObject]
public class Actor
{
	[XmlAttribute("Name"), XmlRequired(NullCheck = true)]
	private string name = string.Empty;
	[XmlElement("Biography")]
	private string bio = string.Empty;
	[XmlElement("DateOfBirth")]
	private DateTime dateOfBirth = DateTime.MinValue;
	[XmlCData("ProfileCapture")]
	private byte[] profileCapture = null;
}
```

```xml
<Actor Name="Bob Odenkirk">
  <Biography>Robert John Odenkirk was born in Berwyn...</Biography>
  <DateOfBirth>1962-10-22T00:00:00.0000000</DateOfBirth>
  <ProfileCapture><![CDATA[AABJkiRJkiRlKUUp/////wAASZIkSZIkZSlFKf////]]></ProfileCapture>
</Actor>
```

However, it is important to know what the gotchas are for using this:

* A `string` value is placed in the CDATA section as is.
* A `byte[]` value is converted to a Base64 encoded string, since the CDATA section in the XML document expects a string value.
* Any other value is first processed to a `byte[]` using a `BinaryFormatter`, and then converted to a Base64 encoded string. This implies that the data being sent through here adheres to the requirements of the `BinaryFormatter` class. Check out [this link][BinaryFormatterInfo] for more information. The use of the `BinaryFormatter` is discouraged for security reasons, so preferably convert your data to a `byte[]` or `string` yourself, e.g. in a [serialization callback](#callbacks).

### Type Information

When working with complex structured data, it's important to keep track of which types you're dealing with. Including type information in the document is vital, and also easy. This ensures that, when transforming the XML document back to data to work with in your project, you'll know you have the properly constructed instance.

On your base class or interface, apply one or multiple `XmlType` attributes, and state which types can inherit from it, or implement it.

```cs
[XmlType(typeof(Movie)),
XmlType(typeof(Series))]
public abstract class Production
{
	// Details omitted...
}
```

```cs
[XmlObject]
public class Movie : Production
{
	// Details omitted...
}
```

```cs
[XmlObject]
public class Series : Production
{
	// Details omitted...
}
```

When adding these to the movie database example from earlier, the output looks something like this:

```xml
<?xml version="1.0" encoding="utf-8"?>
<IMDB xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
  <Productions>
    <Production Name="Better Call Saul" xsi:type="Series" />
    <Production Name="The Dark Knight" xsi:type="Movie" />
  </Productions>
</IMDB>
```

When the base type can't know about its sub-types, e.g. because they are defined in another assembly, the `XmlType` attribute can also be placed on the sub-type itself, referring back to its base type:

```cs
[XmlObject, XmlType(typeof(Production), Value = "Documentary")]
public class Documentary : Production
{
	// Details omitted...
}
```

A sub-type that has no type information of its own is saved with the type information of its closest ancestor that does. For example, a sub-type of `Movie` without an `XmlType` attribute of its own is saved, and restored, as a `Movie`.

Adding type information to the XML document can also be fully customized. The following properties are available to override on the `XmlType` attribute:

* The `Value` property defines a custom value that associates a value with a type. For example, you can fill in a string value to provide an alias for the type, or provide an enum value from which you can infer the type. When left empty, the name of the type is used.
* By default, the type information is set as an attribute of the XML element. However, by setting the `SetAsElement` property to `true`, you can have it be set as a child element instead.
* The `KeyOverride` property allows you to override the key under which the type data is saved. By default this is put under the default XML `xsi:type` name.

With the previous example adapted, it could look something like this:

```cs
[XmlEnumString]
public enum ProductionType
{
	MOVIE,
	SERIES
}
```

```cs
[XmlType(typeof(Movie), KeyOverride = "ProductionType", Value = ProductionType.MOVIE, SetAsElement = true),
XmlType(typeof(Series))]
public abstract class Production
{
	// Details omitted...
}
```

```xml
<?xml version="1.0" encoding="utf-8"?>
<IMDB xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
  <Productions>
    <Production Name="Better Call Saul" xsi:type="Series" />
    <Production Name="The Dark Knight">
      <ProductionType>MOVIE</ProductionType>
    </Production>
  </Productions>
</IMDB>
```

### Enum String Values & Aliases

Enum value names in code often have a more readable meaning than just an integer value to distinguish between enabled features or modes. However, depending on which coding conventions you follow, enum names might still look harsh when put in a readable document such as XML. Enter enum aliases!

By denoting that your enum prefers to be serialized as a string (rather than its underlying value) using the `XmlEnumString` attribute, along with a `XmlEnumAlias` on each enum field that requires an alias, you have great control over how your data is displayed in the document. Even when your enum represents a combination of flagged values, they will get displayed properly.

```cs
[Flags, XmlEnumString]
public enum Genre
{
	[XmlEnumAlias("Undefined")]
	UNKNOWN = 0,
	[XmlEnumAlias("Action")]
	ACTION = 1 << 0,
	[XmlEnumAlias("Adventure")]
	ADVENTURE = 1 << 1,
	[XmlEnumAlias("Horror")]
	HORROR = 1 << 2,
	[XmlEnumAlias("Comedy")]
	COMEDY = 1 << 3,
	[XmlEnumAlias("Science Fiction")]
	SCI_FI = 1 << 4,
	[XmlEnumAlias("Drama")]
	DRAMA = 1 << 5,
	[XmlEnumAlias("Thriller")]
	THRILLER = 1 << 6,
	[XmlEnumAlias("Animation")]
	ANIMATION = 1 << 7,
}
```

When a movie production gets labeled with a mixture of genres, it will get displayed as follows:

```xml
<Production Name="Green Book" xsi:type="Movie">
  <Genre>Comedy, Drama</Genre>
</Production>
```

**Note**: the `,` character is used to separate flag values. Do not include this character in your custom value names, which may throw off the internal enum parser.

### Required Values

In some cases, you might want to enforce that certain values are present in the XML document. This is nothing compared to full blown XML Schema processing and verification, but it's a small step towards guaranteeing certain data is present in the XML document.

This can be enforced by placing the `XmlRequired` attribute on the members that need this.

```cs
[XmlObject]
public class Actor
{
	[XmlAttribute("Name"), XmlRequired]
	private string name = string.Empty;
	[XmlElement("Biography")]
	private string bio = string.Empty;
	[XmlElement("DateOfBirth")]
	private DateTime dateOfBirth = DateTime.MinValue;
	[XmlCData("ProfileCapture")]
	private byte[] profileCapture = null;
}
```

When this data is not present, the serialization system will halt and throw a `SerializationException` upwards to let you know the data is faulty. By default, this makes the processor check whether an element or attribute is present in the XML data, not whether this value is `null` or not. If the data is also required not to be `null`, e.g. an element marked with `xsi:nil`, then the `NullCheck` property can be enabled.

```cs
[XmlObject]
public class Actor
{
	[XmlAttribute("Name"), XmlRequired(NullCheck = true)]
	private string name = string.Empty;
	[XmlElement("Biography")]
	private string bio = string.Empty;
	[XmlElement("DateOfBirth")]
	private DateTime dateOfBirth = DateTime.MinValue;
	[XmlCData("ProfileCapture")]
	private byte[] profileCapture = null;
}
```

## Serialization

When all of the objects that need to be picked up for serialization have been properly decorated with the right XML attributes, it's time to actually transform the data to an XML representation. This is done using a single call to one of the many `Serialize` methods on the static `XmlProcessor` class:

```cs
[XmlObject(RootName = "IMDB")]
public class MovieDatabase
{
	public static void Save(MovieDatabase movieDB, string path)
	{
		using (StreamWriter writer = File.CreateText(path))
		{
			XmlProcessor.Serialize(movieDB, writer);
		}
	}
}
```

The `XmlProcessor` offers several overloads of the `Serialize` method to return the result as a string, or to write it more memory efficiently to a `StringBuilder` or `TextWriter`, e.g. to append to an earlier result.

**Note**: the `Serialize(object, XmlOptions, StringBuilder)` and `Serialize(object, XmlOptions, TextWriter)` overloads are obsolete. Use the overloads that take the result store before the options instead.

### Formatting

To steer the serializer somewhat in terms of formatting and encoding, you can use the `XmlOptions` class in each of the overloads of the `Serialize` method.

```cs
[XmlObject(RootName = "IMDB")]
public class MovieDatabase
{
	public static void Save(MovieDatabase movieDB, string path)
	{
		XmlOptions xmlOptions = new XmlOptions();
		xmlOptions.CompactOutput = false;	// For pretty printing.
		xmlOptions.Encoding = Encoding.UTF8;	// Encoding. Might still be overridden by the writer.
		xmlOptions.HideHeader = true;	// To hide the XML header in the document.

		using (StreamWriter writer = File.CreateText(path))
		{
			XmlProcessor.Serialize(movieDB, writer, xmlOptions);
		}
	}
}
```

By default, the output is compact, i.e. without any indentation or new lines.

#### Advanced

The `XmlOptions` also has a `SerializationDefinition` property to provide a custom XML serialization definition, an object that defines _how_ data should be transformed to/from the XML format. You can set and change several settings to customize the serialization behaviour, such as how several built-in Unity types should be handled (values as child elements or attributes), or update the way CDATA sections should be handled when transforming data to a binary format, etc.

```cs
XmlSerializationDefinition customDefinition = new XmlSerializationDefinition();
customDefinition.UpdateUnityPrimitiveRepresentation(XmlPrimitiveProcessingMethod.Attributes);

XmlOptions xmlOptions = new XmlOptions();
xmlOptions.SerializationDefinition = customDefinition;
```

Unity types such as `Vector3`, `Quaternion` and `Color` are saved with their components as child elements by default, e.g. `<Position><x>1</x><y>2</y><z>3</z></Position>`, or as attributes, e.g. `<Position x="1" y="2" z="3" />`, when using the `XmlPrimitiveProcessingMethod.Attributes` method shown above. The default for your whole project can be changed in the Impossible Odds project settings window.

The `XmlOptions` also has a `ReaderSettings` property, which takes an `XmlReaderSettings` instance that is used when reading XML data.

Please check out the [Serialization][AdvancedSerialization] documentation for more information about custom serialization definitions.

#### Parallel Processing

Large lists, dictionaries and objects can be (de)serialized in parallel. This is disabled by default and can be enabled on the serialization definition, either through its constructor or its `ParallelProcessingEnabled` property:

```cs
XmlOptions xmlOptions = new XmlOptions();
xmlOptions.SerializationDefinition = new XmlSerializationDefinition(true);
```

Only collections and objects with at least 64 entries or members are processed in parallel, and the order of the entries is always kept. Keep in mind that serialization callbacks may then be invoked on other threads than the main thread, so they shouldn't use the Unity API. Also, allocation-heavy work doesn't always scale well across threads: in the Unity Editor, parallel processing can even be slower than processing sequentially. Measure whether it helps for your data before enabling it.

## Deserialization

Deserializing an XML document is done at the same place where serialization takes place: the `XmlProcessor`. It has several different overloads for its `Deserialize` method, depending on how much you know beforehand the XML data will contain.

When you don't know what's in the XML document, you can simply provide the raw string or a text reader to the `Deserialize` method and it will produce an `XDocument` instance. This allows you to inspect, query and search through the data of the document.

```cs
[XmlObject(RootName = "IMDB")]
public class MovieDatabase
{
	public static XDocument Load(string path)
	{
		using (StreamReader reader = File.OpenText(path))
		{
			return XmlProcessor.Deserialize(reader);
		}
	}

	// Other details omitted...
}
```

If you do know what you're deserializing, or figured it out by querying the XML document, you can provide the expected type to the `XmlProcessor` and it will attempt to unwrap the XML data to a new instance of that type.

```cs
[XmlObject(RootName = "IMDB")]
public class MovieDatabase
{
	public static MovieDatabase Load(string path)
	{
		using (StreamReader reader = File.OpenText(path))
		{
			return XmlProcessor.Deserialize<MovieDatabase>(reader);
		}
	}

	// Other details omitted...
}
```

Infinite `float` and `double` values are written as `INF` and `-INF`, the notation of XML Schema, and `NaN` as `NaN`. All three are read back, as is .NET's own `Infinity` notation. A number that is too large for its type, e.g. `1e40` for a `float`, throws a `SerializationException` rather than becoming infinite.

When reading from a string or text reader, only the elements and attributes that your types can consume are kept while reading the XML data. Everything else is skipped, which keeps the cost of reading large documents down.

The XML data can also be applied onto an existing instance. Members that are not present in the XML data are left untouched, so they keep their current value, unless they are marked as required. A list or dictionary that the data is applied to has its contents replaced by the data, rather than merged with it. An array keeps its size: its remaining entries are reset to their default value, and data with more entries than the array can hold throws a `SerializationException`.

```cs
MovieDatabase movieDB = new MovieDatabase();
XmlProcessor.Deserialize(movieDB, xmlStr);
```

**Note**: when the XML processor creates a new instance of a class itself, it uses the class's parameterless constructor, public or not, so members that are not present in the XML data keep the value of their field initializer. See [Creating Instances][CreatingInstances] for classes without a parameterless constructor.

## Errors

While serializing or deserializing, only two types of exceptions can come out of the XML processor:

* An `XmlException`: the data isn't valid XML, or contains something that XML can't represent. For example, a character that XML can't hold, a `null` value for a required member that is written as an attribute, a dictionary key that is empty once serialized, CDATA that isn't valid Base64, or an XML attribute used where it can't be, e.g. `XmlListElement` on a member that isn't a list. This is always the `XmlException` of this toolkit (`ImpossibleOdds.Xml`), never the one of `System.Xml`, which is kept as its `InnerException` instead.
* A `SerializationException`: the data doesn't fit your objects, or one of your objects can't be processed. For example, a missing [required value](#required-values), a number with a fraction for an integer member, an object without the `XmlObject` attribute, or a root element whose name doesn't match the target type. When one of your own methods fails, e.g. a [callback](#callbacks) or a property's getter or setter, its exception is kept as the `InnerException`.

Apart from these, a `null` argument throws an `ArgumentNullException` before anything is processed, and a cancelled operation throws an `OperationCanceledException`. See the [errors section][AdvancedSerializationErrors] of the advanced serialization documentation for the full overview.

## Asynchronous Processing

Each of the `Serialize` and `Deserialize` methods also has an asynchronous counterpart, `SerializeAsync` and `DeserializeAsync`, which perform the work on a background thread. These accept an optional `CancellationToken` to stop the (de)serialization early. When cancelled, the returned task is cancelled as well, and awaiting it throws an `OperationCanceledException`.

```cs
[XmlObject(RootName = "IMDB")]
public class MovieDatabase
{
	public static async Task<MovieDatabase> LoadAsync(string path, CancellationToken cancellationToken)
	{
		using (StreamReader reader = File.OpenText(path))
		{
			return await XmlProcessor.DeserializeAsync<MovieDatabase>(reader, null, cancellationToken);
		}
	}

	// Other details omitted...
}
```

**Note**: since the work is done on a background thread, your serialization callbacks will be invoked on that thread as well. Don't use the Unity API in them when processing asynchronously.

## Callbacks

When your data is being processed by the `XmlProcessor` during (de)serialization, objects can request to be notified before/after when they're being handled. This might be helpful when you have some specific data that needs to be processed before ending up in the result. There are four types of callbacks you can request using several attributes:

* `OnXmlSerializing` when the object is about to get serialized.
* `OnXmlSerialized` when the object is done being serialized.
* `OnXmlDeserializing` when the object is about to be deserialized.
* `OnXmlDeserialized` when the object is done being deserialized.

```cs
[XmlObject(RootName = "IMDB")]
public class MovieDatabase
{
	[OnXmlSerializing]
	private void OnSerializing()
	{
		SerializationLog.AppendLine("Serializing the movie database.");
	}

	[OnXmlSerialized]
	private void OnSerialized()
	{
		SerializationLog.AppendLine("Serialized the movie database.");
	}

	[OnXmlDeserializing]
	private void OnDeserializing()
	{
		SerializationLog.AppendLine("Deserializing the movie database.");
	}

	[OnXmlDeserialized]
	private void OnDeserialized()
	{
		SerializationLog.AppendLine("Deserialized the movie database.");
	}

	// Other details omitted...
}
```

Each of these callbacks may accept parameters of the following types:

* `XElement`, which is the XML element the object is being serialized into, or deserialized from.
* `IProcessor` (see the [Advanced Serialization][AdvancedSerialization] topic for more information), which is the processor that is currently processing your data. In the context of XML, this processor will be of type `XmlCustomObjectProcessor`.

A parameter of type `object` receives the XML element. Any other parameter receives its default value.

```cs
[OnXmlSerialized]
private void OnSerialized(XElement element)
{
	SerializationLog.AppendLine($"Serialized the movie database into an element with {element.Elements().Count()} child elements.");
}
```

## Example

```cs
[Flags, XmlEnumString]
public enum Genre
{
	[XmlEnumAlias("Undefined")]
	UNKNOWN = 0,
	[XmlEnumAlias("Action")]
	ACTION = 1 << 0,
	[XmlEnumAlias("Adventure")]
	ADVENTURE = 1 << 1,
	[XmlEnumAlias("Horror")]
	HORROR = 1 << 2,
	[XmlEnumAlias("Comedy")]
	COMEDY = 1 << 3,
	[XmlEnumAlias("Science Fiction")]
	SCI_FI = 1 << 4,
	[XmlEnumAlias("Drama")]
	DRAMA = 1 << 5,
	[XmlEnumAlias("Thriller")]
	THRILLER = 1 << 6,
	[XmlEnumAlias("Animation")]
	ANIMATION = 1 << 7,
}
```

```cs
[XmlObject]
public class Actor
{
	[XmlAttribute("Name"), XmlRequired(NullCheck = true)]
	private string name = string.Empty;
	[XmlElement("Biography")]
	private string bio = string.Empty;
	[XmlElement("DateOfBirth")]
	private DateTime dateOfBirth = DateTime.MinValue;
	[XmlCData("ProfileCapture")]
	private byte[] profileCapture = null;
}
```

```cs
[XmlType(typeof(Movie), Value = "Movie"),
XmlType(typeof(Series), Value = "Series")]
public abstract class Production
{
	[XmlAttribute, XmlRequired]
	private string name = string.Empty;
	[XmlElement]
	private float score = 0f;
	[XmlElement]
	private Genre genre = Genre.UNKNOWN;
	[XmlElement]
	private string director = string.Empty;
	[XmlListElement(EntryName = "Actor")]
	private string[] actors = null;
}
```

```cs
[XmlObject]
public class Movie : Production
{
	[XmlElement]
	private int releaseYear = 0;
	[XmlCData("Poster")]
	private byte[] poster = null;
}
```

```cs
[XmlObject]
public class Series : Production
{
	[XmlElement]
	private int nrOfEpisodes = 0;
	[XmlElement]
	private int nrOfSeasons = 0;
	[XmlElement]
	private DateTime runningSince = DateTime.MinValue;
	[XmlElement]
	private DateTime endedOn = DateTime.MinValue;
	[XmlElement("Awards")]
	private Dictionary<string, int> awards = new Dictionary<string, int>();
}
```

```cs
[XmlObject(RootName = "IMDB")]
public class MovieDatabase
{
	public static StringBuilder SerializationLog
	{
		get;
		set;
	} = new StringBuilder();

	public static MovieDatabase Load(string path)
	{
		using (StreamReader reader = File.OpenText(path))
		{
			return XmlProcessor.Deserialize<MovieDatabase>(reader);
		}
	}

	public static void Save(MovieDatabase movieDB, string path)
	{
		XmlOptions xmlOptions = new XmlOptions();
		xmlOptions.CompactOutput = false;

		using (StreamWriter writer = File.CreateText(path))
		{
			XmlProcessor.Serialize(movieDB, writer, xmlOptions);
		}
	}

	[XmlListElement("Actors", EntryName = "Actor")]
	private List<Actor> actors = new List<Actor>();
	[XmlListElement("Productions", EntryName = "Production")]
	private List<Production> productions = new List<Production>();

	[OnXmlSerializing]
	private void OnSerializing()
	{
		SerializationLog.AppendLine("Serializing the movie database.");
	}

	[OnXmlSerialized]
	private void OnSerialized()
	{
		SerializationLog.AppendLine("Serialized the movie database.");
	}

	[OnXmlDeserializing]
	private void OnDeserializing()
	{
		SerializationLog.AppendLine("Deserializing the movie database.");
	}

	[OnXmlDeserialized]
	private void OnDeserialized()
	{
		SerializationLog.AppendLine("Deserialized the movie database.");
	}
}
```

The [Arena Demo][ArenaDemo] that ships with the toolkit saves its settings as XML attributes and its high scores as a list of XML elements, and recovers from a damaged file.


[Logo]: ./Images/ImpossibleOddsLogo.png
[ArenaDemo]: ./ArenaDemo.md
[BinaryFormatterInfo]: https://docs.microsoft.com/en-us/dotnet/standard/serialization/binary-serialization
[AdvancedSerialization]: ./Serialization.md
[AdvancedSerializationErrors]: ./Serialization.md#errors
[CreatingInstances]: ./Serialization.md#creating-instances
