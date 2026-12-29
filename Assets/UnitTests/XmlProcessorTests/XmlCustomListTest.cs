using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	public class XmlCustomListTest
	{
		[XmlList(EntryName = "Track")]
		public class Playlist : List<string>
		{
			[XmlAttribute]
			public string Name;

			[XmlAttribute("count")]
			public int Plays;

			[XmlAttribute, XmlRequired]
			public int Id;
		}

		[XmlList, XmlType(typeof(SmartPlaylist), Value = "smart")]
		public class BasePlaylist : List<int>
		{
			[XmlAttribute]
			public string Name;
		}

		public class SmartPlaylist : BasePlaylist
		{
			[XmlAttribute]
			public string Rule;
		}

		[XmlList]
		public class InvalidPlaylist : List<int>
		{
			[XmlElement]
			public string Name;
		}

		[XmlList]
		public class CallbackPlaylist : List<int>
		{
			public XElement serializingData;
			public XElement serializedData;
			public bool deserialized;

			[OnXmlSerializing]
			private void OnSerializing(XElement data)
			{
				serializingData = data;
			}

			[OnXmlSerialized]
			private void OnSerialized(XElement data)
			{
				serializedData = data;
			}

			[OnXmlDeserialized]
			private void OnDeserialized()
			{
				deserialized = true;
			}
		}

		[XmlList]
		public class NullCheckedPlaylist : List<int>
		{
			[XmlAttribute, XmlRequired(NullCheck = true)]
			public string Name;
		}

		[XmlList, XmlType(typeof(ElementTypedPlaylist), SetAsElement = true)]
		public class ElementTypedBase : List<int>
		{ }

		public class ElementTypedPlaylist : ElementTypedBase
		{ }

		[XmlList, XmlType(typeof(KeyedSmartPlaylist), Value = "keyed", KeyOverride = "kind")]
		public class KeyedPlaylist : List<string>
		{ }

		public class KeyedSmartPlaylist : KeyedPlaylist
		{
			[XmlAttribute]
			public int Limit;
		}

		[XmlList(EntryName = "")]
		public class UnnamedEntryPlaylist : List<int>
		{ }

		[XmlList]
		public class Untyped : System.Collections.ArrayList
		{ }

		[XmlObject]
		public class Collection
		{
			[XmlElement]
			public List<Playlist> Playlists;

			[XmlElement]
			public KeyedPlaylist Keyed;

			[XmlElement]
			public UnnamedEntryPlaylist Unnamed;
		}

		[XmlObject]
		public class ArrayGrid
		{
			[XmlListElement("Cells", "Row", null)]
			public int[][] Cells;

			[XmlListElement("Missing", "Row", "Cell")]
			public List<List<int>> Missing;
		}

		[XmlObject]
		public class InvalidNestedList
		{
			[XmlListElement(NestedEntryNames = new[] { "Row" })]
			public string NotAList;
		}

		[XmlList(EntryName = "Row")]
		public class Matrix : List<List<int>>
		{ }

		[XmlObject]
		public class NamingLevels
		{
			// The middle level has no name.
			[XmlListElement("Cube", "Layer", null, "Cell")]
			public List<List<List<int>>> Cube;

			// The custom list names its own entries on the level the member doesn't name.
			[XmlListElement("Matrices", "Matrix", null, "Cell")]
			public List<Matrix> Matrices;

			// Entries that only hold a list at runtime.
			[XmlListElement("Mixed", "Item", "Part")]
			public List<object> Mixed;

			// Without an entry name, the entries keep the names they are serialized with.
			[XmlListElement(EntryName = null)]
			public List<int> Anonymous;
		}

		[XmlObject]
		public class Library
		{
			[XmlElement]
			public Playlist Favorites;

			[XmlListElement(EntryName = "Song")]
			public Playlist Renamed;

			[XmlElement]
			public BasePlaylist Polymorphic;
		}

		[XmlObject]
		public class Grid
		{
			[XmlListElement("Cells", "Row", "Cell")]
			public List<List<int>> Cells;

			[XmlListElement]
			public List<List<int>> Unnamed;

			[XmlListElement(EntryName = "Row", NestedEntryNames = new[] { "Cell" })]
			public List<GridEntry> Objects;
		}

		[XmlObject]
		public class GridEntry
		{
			[XmlElement]
			public int Value;
		}

		private static bool IsNil(XElement element)
		{
			return (element != null) && ((string)element.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance")) == "true");
		}

		private static T RoundTrip<T>(T source, out XElement serialized)
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			serialized = Serializer.Serialize<XElement>(source, new SerializationContext(definition));
			return (T)Serializer.Deserialize(typeof(T), serialized, new SerializationContext(definition));
		}

		[Test]
		public void CustomListRoundTripsEntriesAndAttributes()
		{
			Playlist source = new Playlist { Name = "Mix", Plays = 3, Id = 1 };
			source.AddRange(new[] { "a", "b" });

			Playlist result = RoundTrip(source, out XElement serialized);

			Assert.AreEqual("Mix", (string)serialized.Attribute("Name"));
			Assert.AreEqual("3", (string)serialized.Attribute("count"));
			Assert.IsTrue(serialized.Elements().All(e => e.Name == "Track"));
			CollectionAssert.AreEqual(new[] { "a", "b" }, result);
			Assert.AreEqual("Mix", result.Name);
			Assert.AreEqual(3, result.Plays);
			Assert.AreEqual(1, result.Id);
		}

		[Test]
		public void NullAttributeIsLeftOut()
		{
			Playlist source = new Playlist { Name = null, Id = 1 };
			RoundTrip(source, out XElement serialized);

			Assert.IsNull(serialized.Attribute("Name"));
		}

		[Test]
		public void MissingRequiredAttributeThrows()
		{
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<Library>("<Library><Favorites Name=\"x\"><Track>a</Track></Favorites></Library>"));
		}

		[Test]
		public void CustomListMemberRoundTripsThroughDocument()
		{
			Library source = new Library
			{
				Favorites = new Playlist { Name = "Fav", Id = 1 },
				Renamed = new Playlist { Name = "Other", Id = 2 },
				Polymorphic = new SmartPlaylist { Name = "Smart", Rule = "recent" }
			};
			source.Favorites.AddRange(new[] { "a", "b" });
			source.Renamed.Add("c");
			source.Polymorphic.AddRange(new[] { 1, 2, 3 });

			string xml = XmlProcessor.Serialize(source);
			StringAssert.Contains("<Track>a</Track>", xml);
			StringAssert.Contains("<Song>c</Song>", xml, "The entry name of the member takes precedence over the one of the list.");

			Library result = XmlProcessor.Deserialize<Library>(xml);

			CollectionAssert.AreEqual(new[] { "a", "b" }, result.Favorites);
			Assert.AreEqual("Fav", result.Favorites.Name);
			CollectionAssert.AreEqual(new[] { "c" }, result.Renamed);
			Assert.AreEqual("Other", result.Renamed.Name);
			Assert.IsInstanceOf<SmartPlaylist>(result.Polymorphic);
			Assert.AreEqual("recent", ((SmartPlaylist)result.Polymorphic).Rule);
			Assert.AreEqual("Smart", result.Polymorphic.Name);
			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, result.Polymorphic);
		}

		[Test]
		public void UnknownContentOfCustomListIsSkippedWhenReading()
		{
			const string xml =
				"<Library>" +
					"<Favorites Name=\"Fav\" Id=\"1\" Unknown=\"x\"><Track>a</Track><Other>skip</Other><Track>b</Track></Favorites>" +
				"</Library>";

			Library result = XmlProcessor.Deserialize<Library>(xml);

			CollectionAssert.AreEqual(new[] { "a", "b" }, result.Favorites);
			Assert.AreEqual("Fav", result.Favorites.Name);
		}

		[Test]
		public void UnsupportedMemberAttributeThrows()
		{
			InvalidPlaylist source = new InvalidPlaylist { Name = "x" };
			Assert.Throws<XmlException>(() => RoundTrip(source, out _));
		}

		[Test]
		public void CallbacksReceiveTheListElement()
		{
			CallbackPlaylist source = new CallbackPlaylist { 1, 2 };
			CallbackPlaylist result = RoundTrip(source, out XElement serialized);

			Assert.AreSame(serialized, source.serializingData);
			Assert.AreSame(serialized, source.serializedData);
			Assert.IsTrue(result.deserialized);
		}

		[Test]
		public void NestedListEntriesAreNamedPerLevel()
		{
			Grid source = new Grid
			{
				Cells = new List<List<int>> { new List<int> { 1, 2 }, new List<int> { 3 } },
				Unnamed = new List<List<int>> { new List<int> { 4 } },
				Objects = new List<GridEntry> { new GridEntry { Value = 5 } }
			};

			string xml = XmlProcessor.Serialize(source);
			XElement root = XDocument.Parse(xml).Root;

			XElement cells = root.Element("Cells");
			Assert.IsTrue(cells.Elements().All(e => e.Name == "Row"));
			Assert.IsTrue(cells.Elements().SelectMany(e => e.Elements()).All(e => e.Name == "Cell"));

			// By default, the entries of the outer list are named with the default entry name.
			Assert.IsTrue(root.Element("Unnamed").Elements().All(e => e.Name == XmlListElementAttribute.DefaultListEntryName));

			// The members of objects inside the list keep their names.
			XElement entry = root.Element("Objects").Elements().Single();
			Assert.AreEqual("Row", entry.Name.LocalName);
			Assert.IsNotNull(entry.Element("Value"));

			Grid result = XmlProcessor.Deserialize<Grid>(xml);
			Assert.AreEqual(2, result.Cells.Count);
			CollectionAssert.AreEqual(new[] { 1, 2 }, result.Cells[0]);
			CollectionAssert.AreEqual(new[] { 3 }, result.Cells[1]);
			CollectionAssert.AreEqual(new[] { 4 }, result.Unnamed[0]);
			Assert.AreEqual(5, result.Objects[0].Value);
		}

		[Test]
		public void NestedListEntriesWithOtherNamesAreSkippedWhenReading()
		{
			const string xml = "<Grid><Cells><Row><Cell>1</Cell><Other>9</Other></Row><Skipped><Cell>8</Cell></Skipped><Row><Cell>2</Cell></Row></Cells></Grid>";

			Grid result = XmlProcessor.Deserialize<Grid>(xml);

			Assert.AreEqual(2, result.Cells.Count);
			CollectionAssert.AreEqual(new[] { 1 }, result.Cells[0]);
			CollectionAssert.AreEqual(new[] { 2 }, result.Cells[1]);
		}

		[Test]
		public void DeserializingOntoAnExistingListReplacesEntriesAndLeavesMissingAttributesUntouched()
		{
			// Applied onto the list itself: a member of an object is replaced by a new list instead.
			Playlist target = new Playlist { Name = "Old", Plays = 5, Id = 9 };
			target.Add("old");

			Serializer.Deserialize(target, XElement.Parse("<Playlist Name=\"New\" Id=\"1\"><Track>a</Track></Playlist>"), new SerializationContext(new XmlSerializationDefinition()));

			Assert.AreEqual("New", target.Name);
			Assert.AreEqual(1, target.Id);
			Assert.AreEqual(5, target.Plays, "An attribute that isn't present leaves its member untouched.");
			CollectionAssert.AreEqual(new[] { "a" }, target);
		}

		[Test]
		public void NullRequiredAttributeThrowsWhenWritten()
		{
			// An attribute can't represent null, and leaving it out would fail the required check when read.
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			Assert.Throws<XmlException>(() => Serializer.Serialize<XElement>(new NullCheckedPlaylist { 1 }, new SerializationContext(definition)));
		}

		[Test]
		public void TypeInformationAsElementIsRejected()
		{
			ElementTypedPlaylist source = new ElementTypedPlaylist { 1 };
			Assert.Throws<XmlException>(() => RoundTrip<ElementTypedBase>(source, out _));
		}

		[Test]
		public void TypeInformationWithKeyOverrideIsWrittenAndRead()
		{
			Collection source = new Collection { Keyed = new KeyedSmartPlaylist { Limit = 3 } };
			source.Keyed.Add("x");

			string xml = XmlProcessor.Serialize(source);
			XElement keyed = XDocument.Parse(xml).Root.Element("Keyed");
			Assert.AreEqual("keyed", (string)keyed.Attribute("kind"));

			Collection result = XmlProcessor.Deserialize<Collection>(xml);
			Assert.IsInstanceOf<KeyedSmartPlaylist>(result.Keyed);
			Assert.AreEqual(3, ((KeyedSmartPlaylist)result.Keyed).Limit);
			CollectionAssert.AreEqual(new[] { "x" }, result.Keyed);
		}

		[Test]
		public void CustomListsInsideARegularListRoundTrip()
		{
			Collection source = new Collection
			{
				Playlists = new List<Playlist>
				{
					new Playlist { Name = "A", Id = 1 },
					new Playlist { Name = "B", Id = 2 }
				}
			};
			source.Playlists[0].Add("a1");
			source.Playlists[1].AddRange(new[] { "b1", "b2" });

			Collection result = XmlProcessor.Deserialize<Collection>(XmlProcessor.Serialize(source));

			Assert.AreEqual(2, result.Playlists.Count);
			Assert.AreEqual("A", result.Playlists[0].Name);
			CollectionAssert.AreEqual(new[] { "a1" }, result.Playlists[0]);
			Assert.AreEqual("B", result.Playlists[1].Name);
			CollectionAssert.AreEqual(new[] { "b1", "b2" }, result.Playlists[1]);
		}

		[Test]
		public void EmptyEntryNameFallsBackToDefaultAndAcceptsAnyNameWhenRead()
		{
			Collection source = new Collection { Unnamed = new UnnamedEntryPlaylist { 1 } };
			string xml = XmlProcessor.Serialize(source);
			StringAssert.Contains("<Entry>1</Entry>", xml);

			Collection result = XmlProcessor.Deserialize<Collection>("<Collection><Unnamed><A>1</A><B>2</B></Unnamed></Collection>");
			CollectionAssert.AreEqual(new[] { 1, 2 }, result.Unnamed);
		}

		[Test]
		public void EntryNameOfTheMemberIsUsedWhenReading()
		{
			// The member's entry name takes precedence, so entries named after the list's own entry name are skipped.
			Library result = XmlProcessor.Deserialize<Library>("<Library><Renamed Id=\"1\"><Song>a</Song><Track>skipped</Track></Renamed></Library>");
			CollectionAssert.AreEqual(new[] { "a" }, result.Renamed);
		}

		[Test]
		public void EmptyCustomListRoundTrips()
		{
			Playlist result = RoundTrip(new Playlist { Name = "Empty", Id = 1 }, out XElement serialized);

			Assert.IsFalse(serialized.HasElements);
			Assert.IsEmpty(result);
			Assert.AreEqual("Empty", result.Name);
		}

		[Test]
		public void UntypedCustomListRoundTrips()
		{
			Untyped result = RoundTrip(new Untyped { "a", "b" }, out _);
			CollectionAssert.AreEqual(new[] { "a", "b" }, result);
		}

		[Test]
		public void NestedArraysAreNamedAndRoundTrip()
		{
			ArrayGrid source = new ArrayGrid { Cells = new[] { new[] { 1, 2 }, new[] { 3 } } };

			string xml = XmlProcessor.Serialize(source);
			XElement cells = XDocument.Parse(xml).Root.Element("Cells");
			Assert.IsTrue(cells.Elements().All(e => e.Name == "Row"));
			Assert.IsTrue(cells.Elements().SelectMany(e => e.Elements()).All(e => e.Name == XmlListElementAttribute.DefaultListEntryName), "An unnamed level keeps the names its entries are serialized with.");

			ArrayGrid result = XmlProcessor.Deserialize<ArrayGrid>(xml);
			Assert.AreEqual(2, result.Cells.Length);
			CollectionAssert.AreEqual(new[] { 1, 2 }, result.Cells[0]);
			CollectionAssert.AreEqual(new[] { 3 }, result.Cells[1]);
		}

		[Test]
		public void NullNestedListFollowsTheNullValueHandling()
		{
			// Included by default: the nil element sets the member to null.
			string xml = XmlProcessor.Serialize(new ArrayGrid());
			Assert.IsTrue(IsNil(XDocument.Parse(xml).Root.Element("Missing")));

			ArrayGrid target = new ArrayGrid { Missing = new List<List<int>> { new List<int> { 1 } } };
			XmlProcessor.Deserialize(target, xml);
			Assert.IsNull(target.Missing);

			// Ignored: the element is left out, and the member is left untouched.
			XmlOptions options = new XmlOptions { SerializationDefinition = new XmlSerializationDefinition { NullValueHandling = NullValueHandling.Ignore } };
			xml = XmlProcessor.Serialize(new ArrayGrid(), options);
			Assert.IsNull(XDocument.Parse(xml).Root.Element("Missing"));

			target = new ArrayGrid { Missing = new List<List<int>> { new List<int> { 1 } } };
			XmlProcessor.Deserialize(target, xml, options);
			Assert.AreEqual(1, target.Missing.Count);
		}

		[Test]
		public void NestedListElementOnNonListThrows()
		{
			Assert.Throws<XmlException>(() => XmlProcessor.Serialize(new InvalidNestedList { NotAList = "x" }));
			Assert.Throws<XmlException>(() => XmlProcessor.Deserialize<InvalidNestedList>("<InvalidNestedList><NotAList>x</NotAList></InvalidNestedList>"));
		}

		[Test]
		public void UnnamedLevelKeepsItsNamesAndDeeperLevelsAreStillNamed()
		{
			NamingLevels source = new NamingLevels
			{
				Cube = new List<List<List<int>>> { new List<List<int>> { new List<int> { 1, 2 }, new List<int> { 3 } } }
			};

			XElement cube = XDocument.Parse(XmlProcessor.Serialize(source)).Root.Element("Cube");
			XElement layer = cube.Elements().Single();
			Assert.AreEqual("Layer", layer.Name.LocalName);
			Assert.IsTrue(layer.Elements().SelectMany(e => e.Elements()).All(e => e.Name == "Cell"));

			NamingLevels result = XmlProcessor.Deserialize<NamingLevels>(cube.Document.ToString());
			CollectionAssert.AreEqual(new[] { 1, 2 }, result.Cube[0][0]);
			CollectionAssert.AreEqual(new[] { 3 }, result.Cube[0][1]);
		}

		[Test]
		public void UnnamedLevelAcceptsAnyNameWhenReadingAndDeeperLevelsAreChecked()
		{
			const string xml = "<NamingLevels><Cube><Layer><Any><Cell>1</Cell><Skipped>9</Skipped></Any><Other><Cell>2</Cell></Other></Layer><Skipped /></Cube></NamingLevels>";

			NamingLevels result = XmlProcessor.Deserialize<NamingLevels>(xml);
			Assert.AreEqual(1, result.Cube.Count);
			Assert.AreEqual(2, result.Cube[0].Count);
			CollectionAssert.AreEqual(new[] { 1 }, result.Cube[0][0]);
			CollectionAssert.AreEqual(new[] { 2 }, result.Cube[0][1]);
		}

		[Test]
		public void CustomListNamesTheLevelTheMemberDoesNotName()
		{
			NamingLevels source = new NamingLevels { Matrices = new List<Matrix> { new Matrix { new List<int> { 1, 2 } } } };

			XElement matrix = XDocument.Parse(XmlProcessor.Serialize(source)).Root.Element("Matrices").Elements().Single();
			Assert.AreEqual("Matrix", matrix.Name.LocalName);
			XElement row = matrix.Elements().Single();
			Assert.AreEqual("Row", row.Name.LocalName);
			Assert.IsTrue(row.Elements().All(e => e.Name == "Cell"));

			// When reading, the custom list's entry name is checked, and so are the names of the levels below it.
			const string xml = "<NamingLevels><Matrices><Matrix><Row><Cell>1</Cell><Skipped>9</Skipped></Row><Skipped><Cell>8</Cell></Skipped></Matrix></Matrices></NamingLevels>";
			NamingLevels result = XmlProcessor.Deserialize<NamingLevels>(xml);
			Assert.AreEqual(1, result.Matrices[0].Count);
			CollectionAssert.AreEqual(new[] { 1 }, result.Matrices[0][0]);
		}

		[Test]
		public void EntriesHoldingAListAtRuntimeAreNamedFurther()
		{
			NamingLevels source = new NamingLevels { Mixed = new List<object> { new List<int> { 1, 2 }, "text" } };

			XElement[] items = XDocument.Parse(XmlProcessor.Serialize(source)).Root.Element("Mixed").Elements().ToArray();
			Assert.AreEqual(2, items.Length);
			Assert.IsTrue(items.All(e => e.Name == "Item"));
			Assert.IsTrue(items[0].Elements().All(e => e.Name == "Part"));
			Assert.AreEqual(2, items[0].Elements().Count());
			Assert.AreEqual("text", items[1].Value);
		}

		[Test]
		public void ListWithoutEntryNameKeepsItsNamesAndReadsAnyName()
		{
			NamingLevels source = new NamingLevels { Anonymous = new List<int> { 1, 2 } };

			XElement list = XDocument.Parse(XmlProcessor.Serialize(source)).Root.Element("Anonymous");
			Assert.IsTrue(list.Elements().All(e => e.Name == XmlListElementAttribute.DefaultListEntryName));

			NamingLevels result = XmlProcessor.Deserialize<NamingLevels>("<NamingLevels><Anonymous><A>1</A><B>2</B></Anonymous></NamingLevels>");
			CollectionAssert.AreEqual(new[] { 1, 2 }, result.Anonymous);
		}
	}
}
