using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Null list entries and dictionary values are always written, as an element marked with xsi:nil, and read back as null.
	/// Null members are covered by <see cref="XmlNullMemberTest"/>.
	/// </summary>
	public class XmlNilTest
	{
		private static readonly XName NilKey = XNamespace.Get("http://www.w3.org/2001/XMLSchema-instance") + "nil";

		[XmlObject]
		public class NilEntry
		{
			[XmlAttribute, XmlRequired]
			public int Id;
		}

		[XmlObject]
		public class NilOwner
		{
			[XmlElement]
			public List<NilEntry> Entries;

			[XmlListElement(EntryName = "Name")]
			public List<string> Names;

			[XmlElement]
			public Dictionary<string, NilEntry> Lookup;

			[XmlElement]
			public List<int> Numbers;

			[XmlElement]
			public Dictionary<string, int> Counts;
		}

		private static T RoundTrip<T>(T source, out XElement serialized)
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			serialized = Serializer.Serialize<XElement>(source, new SerializationContext(definition));
			return (T)Serializer.Deserialize(typeof(T), serialized, new SerializationContext(definition));
		}

		private static bool IsNil(XElement element)
		{
			return (string)element.Attribute(NilKey) == "true";
		}

		[Test]
		public void NullListEntryIsWrittenAsNilAndAnEmptyOneIsNot()
		{
			List<string> result = RoundTrip(new List<string> { "a", null, "" }, out XElement serialized);

			Assert.IsTrue(IsNil(serialized.Elements().ElementAt(1)));
			Assert.IsFalse(IsNil(serialized.Elements().ElementAt(2)));
			CollectionAssert.AreEqual(new[] { "a", null, "" }, result);
		}

		[Test]
		public void NullNullableListEntryRoundTripsAsNull()
		{
			List<int?> result = RoundTrip(new List<int?> { 1, null, 3 }, out _);
			CollectionAssert.AreEqual(new int?[] { 1, null, 3 }, result);
		}

		[Test]
		public void NullObjectListEntryRoundTripsAsNull()
		{
			// The entry type has a required member: a nil entry must not be checked against it.
			List<NilEntry> result = RoundTrip(new List<NilEntry> { new NilEntry { Id = 1 }, null, new NilEntry { Id = 3 } }, out _);

			Assert.AreEqual(3, result.Count);
			Assert.AreEqual(1, result[0].Id);
			Assert.IsNull(result[1]);
			Assert.AreEqual(3, result[2].Id);
		}

		[Test]
		public void NullDictionaryValueIsWrittenAsNilAndAnEmptyOneIsNot()
		{
			Dictionary<string, string> result = RoundTrip(new Dictionary<string, string> { { "a", null }, { "b", "" }, { "c", "x" } }, out XElement serialized);

			Assert.IsTrue(IsNil(serialized.Element("a")));
			Assert.IsFalse(IsNil(serialized.Element("b")));
			Assert.IsNull(result["a"]);
			Assert.AreEqual("", result["b"]);
			Assert.AreEqual("x", result["c"]);
		}

		[Test]
		public void NilEntriesAreKeptWhenReadingADocument()
		{
			// Reading text only keeps what the target type consumes: the nil markers must survive that.
			NilOwner source = new NilOwner
			{
				Entries = new List<NilEntry> { new NilEntry { Id = 1 }, null, new NilEntry { Id = 3 } },
				Names = new List<string> { "x", null },
				Lookup = new Dictionary<string, NilEntry> { { "a", null }, { "b", new NilEntry { Id = 2 } } }
			};

			NilOwner result = XmlProcessor.Deserialize<NilOwner>(XmlProcessor.Serialize(source));

			Assert.AreEqual(3, result.Entries.Count);
			Assert.IsNull(result.Entries[1]);
			Assert.AreEqual(3, result.Entries[2].Id);
			CollectionAssert.AreEqual(new[] { "x", null }, result.Names);
			Assert.IsNull(result.Lookup["a"]);
			Assert.AreEqual(2, result.Lookup["b"].Id);
		}

		[TestCase("<Numbers><Entry>1</Entry><Entry xsi:nil=\"true\" /></Numbers>", TestName = "NilIntoValueTypeEntryThrows(list entry)")]
		[TestCase("<Counts><a>1</a><b xsi:nil=\"true\" /></Counts>", TestName = "NilIntoValueTypeEntryThrows(dictionary value)")]
		public void NilIntoValueTypeEntryThrows(string content)
		{
			const string Xsi = "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"";
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<NilOwner>($"<NilOwner {Xsi}>{content}</NilOwner>"));
		}
	}
}
