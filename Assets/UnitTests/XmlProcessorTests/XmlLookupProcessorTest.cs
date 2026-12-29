using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Dictionary entries are written as child elements named after their key. Keys that are valid XML names are kept as they are,
	/// others are encoded with XmlConvert.EncodeLocalName and decoded again when read.
	/// Applying data onto an existing dictionary is covered by <see cref="XmlCollectionTargetTest"/>, parallel processing by <see cref="XmlParallelProcessingTest"/>.
	/// </summary>
	public class XmlLookupProcessorTest
	{
		// Serialized by name, so its keys are valid names.
		[XmlEnumString]
		public enum NamedKey
		{
			First,
			Second
		}

		// Serialized by value, so its keys are numbers.
		public enum NumericKey
		{
			Zero,
			One
		}

		[XmlObject]
		public class LookupEntry
		{
			[XmlAttribute]
			public int Id;

			[XmlElement]
			public string Label;
		}

		[XmlObject]
		public class LookupOwner
		{
			[XmlElement]
			public Dictionary<string, int> Scores;

			[XmlElement]
			public Dictionary<string, LookupEntry> Entries;

			[XmlElement]
			public Dictionary<string, int> Empty;

			[XmlElement]
			public string After;
		}

		private static XElement Serialize(object value)
		{
			return Serializer.Serialize<XElement>(value, new SerializationContext(new XmlSerializationDefinition()));
		}

		private static T Deserialize<T>(XElement data)
		{
			return (T)Serializer.Deserialize(typeof(T), data, new SerializationContext(new XmlSerializationDefinition()));
		}

		[Test]
		public void KeysThatAreValidNamesAreWrittenAsTheyAre()
		{
			Dictionary<string, int> stringKeys = new Dictionary<string, int> { { "a", 1 }, { "Some_Key-1.0", 2 } };
			XElement serialized = Serialize(stringKeys);
			CollectionAssert.AreEqual(new[] { "a", "Some_Key-1.0" }, serialized.Elements().Select(e => e.Name.LocalName));
			CollectionAssert.AreEquivalent(stringKeys, Deserialize<Dictionary<string, int>>(serialized));

			Dictionary<NamedKey, float> enumKeys = new Dictionary<NamedKey, float> { { NamedKey.First, 1.5f }, { NamedKey.Second, -2f } };
			serialized = Serialize(enumKeys);
			CollectionAssert.AreEqual(new[] { "First", "Second" }, serialized.Elements().Select(e => e.Name.LocalName));
			CollectionAssert.AreEquivalent(enumKeys, Deserialize<Dictionary<NamedKey, float>>(serialized));
		}

		[TestCase("with space")]
		[TestCase("1st")]
		[TestCase("a:b")]
		[TestCase("caf\u00e9 \u65e5\u672c")]
		[TestCase("_x0030_", TestName = "KeysThatAreNoValidNamesAreEncoded(looks encoded already)")]
		[TestCase("<&>")]
		public void KeysThatAreNoValidNamesAreEncoded(string key)
		{
			Dictionary<string, int> source = new Dictionary<string, int> { { key, 1 } };

			XElement serialized = Serialize(source);
			Assert.AreEqual(System.Xml.XmlConvert.EncodeLocalName(key), serialized.Elements().Single().Name.LocalName);
			CollectionAssert.AreEquivalent(source, Deserialize<Dictionary<string, int>>(serialized));
		}

		[Test]
		public void NumericKeysAreEncoded()
		{
			Dictionary<int, string> intKeys = new Dictionary<int, string> { { 0, "zero" }, { 42, "answer" }, { -5, "negative" } };
			XElement serialized = Serialize(intKeys);
			Assert.AreEqual("_x0030_", serialized.Elements().First().Name.LocalName);
			CollectionAssert.AreEquivalent(intKeys, Deserialize<Dictionary<int, string>>(serialized));

			Dictionary<NumericKey, int> enumKeys = new Dictionary<NumericKey, int> { { NumericKey.Zero, 0 }, { NumericKey.One, 1 } };
			serialized = Serialize(enumKeys);
			Assert.AreEqual("_x0030_", serialized.Elements().First().Name.LocalName);
			CollectionAssert.AreEquivalent(enumKeys, Deserialize<Dictionary<NumericKey, int>>(serialized));
		}

		[Test]
		public void EmptyKeyThrowsAnXmlException()
		{
			XmlException exception = Assert.Throws<XmlException>(() => Serialize(new Dictionary<string, int> { { "", 1 } }));
			StringAssert.Contains("empty", exception.Message);
		}

		[Test]
		public void DictionaryMembersRoundTripThroughADocument()
		{
			LookupOwner source = new LookupOwner
			{
				Scores = new Dictionary<string, int> { { "with space", 1 }, { "2nd", 2 }, { "plain", 3 } },
				Entries = new Dictionary<string, LookupEntry> { { "x", new LookupEntry { Id = 7, Label = "seven" } } },
				Empty = new Dictionary<string, int>(),
				After = "end"
			};

			LookupOwner result = XmlProcessor.Deserialize<LookupOwner>(XmlProcessor.Serialize(source));

			CollectionAssert.AreEquivalent(source.Scores, result.Scores);
			Assert.AreEqual(1, result.Entries.Count);
			Assert.AreEqual(7, result.Entries["x"].Id);
			Assert.AreEqual("seven", result.Entries["x"].Label);
			Assert.IsNotNull(result.Empty, "An empty dictionary is not read as null.");
			Assert.IsEmpty(result.Empty);
			Assert.AreEqual("end", result.After);
		}

		[Test]
		public void DictionaryMemberKeepsEntriesWithUnknownNames()
		{
			// Every child of a dictionary element is an entry, so the filter must not skip any of them.
			string xml = "<LookupOwner><Scores><alpha>1</alpha><beta>2</beta></Scores><Ignored>x</Ignored><After>end</After></LookupOwner>";
			LookupOwner result = XmlProcessor.Deserialize<LookupOwner>(xml);

			CollectionAssert.AreEquivalent(new Dictionary<string, int> { { "alpha", 1 }, { "beta", 2 } }, result.Scores);
			Assert.AreEqual("end", result.After);
		}
	}
}
