using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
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
			public string Text;

			[XmlElement]
			public NilEntry Entry;

			[XmlElement]
			public List<NilEntry> Entries;

			[XmlListElement(EntryName = "Name")]
			public List<string> Names;

			[XmlElement]
			public Dictionary<string, NilEntry> Lookup;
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
		public void NullStringListEntryRoundTripsAsNull()
		{
			List<string> result = RoundTrip(new List<string> { "a", null, "c" }, out XElement serialized);

			Assert.IsTrue(IsNil(serialized.Elements().ElementAt(1)));
			CollectionAssert.AreEqual(new[] { "a", null, "c" }, result);
		}

		[Test]
		public void EmptyStringListEntryStaysEmpty()
		{
			List<string> result = RoundTrip(new List<string> { "a", "", "c" }, out XElement serialized);

			Assert.IsFalse(IsNil(serialized.Elements().ElementAt(1)));
			CollectionAssert.AreEqual(new[] { "a", "", "c" }, result);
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
		public void NullDictionaryValueRoundTripsAsNull()
		{
			Dictionary<string, string> result = RoundTrip(new Dictionary<string, string> { { "a", null }, { "b", "" }, { "c", "x" } }, out XElement serialized);

			Assert.IsTrue(IsNil(serialized.Element("a")));
			Assert.IsNull(result["a"]);
			Assert.AreEqual("", result["b"]);
			Assert.AreEqual("x", result["c"]);
		}

		[Test]
		public void NullElementMembersRoundTripAsNull()
		{
			NilOwner result = RoundTrip(new NilOwner(), out XElement serialized);

			Assert.IsTrue(IsNil(serialized.Element("Text")));
			Assert.IsTrue(IsNil(serialized.Element("Entry")));
			Assert.IsNull(result.Text);
			Assert.IsNull(result.Entry);
		}

		[Test]
		public void EmptyStringElementMemberStaysEmpty()
		{
			NilOwner result = RoundTrip(new NilOwner { Text = "" }, out XElement serialized);

			Assert.IsFalse(IsNil(serialized.Element("Text")));
			Assert.AreEqual("", result.Text);
		}

		[Test]
		public void NilElementOverwritesExistingValue()
		{
			// A nil element is present in the data: unlike a missing element, it sets the member to null.
			NilOwner target = new NilOwner { Text = "keep?", Entry = new NilEntry { Id = 5 } };
			XmlProcessor.Deserialize(target, "<NilOwner xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Text xsi:nil=\"true\" /><Entry xsi:nil=\"1\" /></NilOwner>");

			Assert.IsNull(target.Text);
			Assert.IsNull(target.Entry);
		}

		[Test]
		public void NullsRoundTripThroughDocument()
		{
			NilOwner source = new NilOwner
			{
				Entries = new List<NilEntry> { new NilEntry { Id = 1 }, null, new NilEntry { Id = 3 } },
				Names = new List<string> { "x", null },
				Lookup = new Dictionary<string, NilEntry> { { "a", null }, { "b", new NilEntry { Id = 2 } } }
			};

			string xml = XmlProcessor.Serialize(source);
			NilOwner result = XmlProcessor.Deserialize<NilOwner>(xml);

			StringAssert.Contains("xsi:nil=\"true\"", xml);
			Assert.IsNull(result.Text);
			Assert.IsNull(result.Entry);
			Assert.AreEqual(3, result.Entries.Count);
			Assert.IsNull(result.Entries[1]);
			Assert.AreEqual(3, result.Entries[2].Id);
			CollectionAssert.AreEqual(new[] { "x", null }, result.Names);
			Assert.IsNull(result.Lookup["a"]);
			Assert.AreEqual(2, result.Lookup["b"].Id);
		}
	}
}
