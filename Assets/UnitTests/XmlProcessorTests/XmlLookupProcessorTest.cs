using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	public class XmlLookupProcessorTest
	{
		// Keys become element names, so enum keys must be serialized by name instead of by value.
		[XmlEnumString]
		public enum LookupKey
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
			public string After;
		}

		private static IEnumerable<bool> ParallelModes => new[] { false, true };

		[Test]
		public void DeserializeStringKeys([ValueSource(nameof(ParallelModes))] bool parallel)
		{
			XElement data = XElement.Parse("<D><a>1</a><b>2</b><c>3</c></D>");
			object result = Serializer.Deserialize(typeof(Dictionary<string, int>), data, new SerializationContext(new XmlSerializationDefinition(parallel)));

			Assert.IsInstanceOf<Dictionary<string, int>>(result);
			CollectionAssert.AreEquivalent(new Dictionary<string, int> { { "a", 1 }, { "b", 2 }, { "c", 3 } }, (Dictionary<string, int>)result);
		}

		[Test]
		public void DeserializeIntoExistingDictionary([ValueSource(nameof(ParallelModes))] bool parallel)
		{
			Dictionary<string, int> target = new Dictionary<string, int>();
			Serializer.Deserialize(target, XElement.Parse("<D><a>1</a><b>2</b><c>3</c></D>"), new SerializationContext(new XmlSerializationDefinition(parallel)));

			CollectionAssert.AreEquivalent(new Dictionary<string, int> { { "a", 1 }, { "b", 2 }, { "c", 3 } }, target);
		}

		[Test]
		public void RoundTripStringKeys()
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			Dictionary<string, int> source = new Dictionary<string, int> { { "a", 1 }, { "b", 2 } };

			XElement serialized = Serializer.Serialize<XElement>(source, new SerializationContext(definition));
			object result = Serializer.Deserialize(typeof(Dictionary<string, int>), serialized, new SerializationContext(definition));

			CollectionAssert.AreEquivalent(source, (Dictionary<string, int>)result);
		}

		[Test]
		public void RoundTripEnumKeys()
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			Dictionary<LookupKey, float> source = new Dictionary<LookupKey, float> { { LookupKey.First, 1.5f }, { LookupKey.Second, -2f } };

			XElement serialized = Serializer.Serialize<XElement>(source, new SerializationContext(definition));
			object result = Serializer.Deserialize(typeof(Dictionary<LookupKey, float>), serialized, new SerializationContext(definition));

			CollectionAssert.AreEquivalent(source, (Dictionary<LookupKey, float>)result);
		}

		[Test]
		public void ValidKeysAreWrittenAsIs()
		{
			XElement serialized = Serializer.Serialize<XElement>(new Dictionary<string, int> { { "a", 1 }, { "Some_Key-1.0", 2 } }, new SerializationContext(new XmlSerializationDefinition()));
			CollectionAssert.AreEqual(new[] { "a", "Some_Key-1.0" }, serialized.Elements().Select(e => e.Name.LocalName));
		}

		[Test]
		public void InvalidKeysAreEncoded()
		{
			XElement serialized = Serializer.Serialize<XElement>(new Dictionary<int, int> { { 0, 1 } }, new SerializationContext(new XmlSerializationDefinition()));
			Assert.AreEqual("_x0030_", serialized.Elements().Single().Name.LocalName);
		}

		[Test]
		public void RoundTripIntegerKeys()
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			Dictionary<int, string> source = new Dictionary<int, string> { { 0, "zero" }, { 42, "answer" }, { -5, "negative" } };

			XElement serialized = Serializer.Serialize<XElement>(source, new SerializationContext(definition));
			object result = Serializer.Deserialize(typeof(Dictionary<int, string>), serialized, new SerializationContext(definition));

			CollectionAssert.AreEquivalent(source, (Dictionary<int, string>)result);
		}

		[Test]
		public void RoundTripNumericEnumKeys()
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			Dictionary<NumericKey, int> source = new Dictionary<NumericKey, int> { { NumericKey.Zero, 0 }, { NumericKey.One, 1 } };

			XElement serialized = Serializer.Serialize<XElement>(source, new SerializationContext(definition));
			object result = Serializer.Deserialize(typeof(Dictionary<NumericKey, int>), serialized, new SerializationContext(definition));

			CollectionAssert.AreEquivalent(source, (Dictionary<NumericKey, int>)result);
		}

		[Test]
		public void RoundTripStringKeysThatAreNoValidNames()
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			Dictionary<string, int> source = new Dictionary<string, int>
			{
				{ "with space", 1 },
				{ "1st", 2 },
				{ "a:b", 3 },
				{ "caf\u00e9 \u65e5\u672c", 4 },
				{ "_x0030_", 5 },   // Looks like an encoded name itself, so it must be escaped too.
				{ "<&>", 6 }
			};

			XElement serialized = Serializer.Serialize<XElement>(source, new SerializationContext(definition));
			object result = Serializer.Deserialize(typeof(Dictionary<string, int>), serialized, new SerializationContext(definition));

			CollectionAssert.AreEquivalent(source, (Dictionary<string, int>)result);
		}

		[Test]
		public void EncodedKeysRoundTripThroughDocument()
		{
			XmlOptions options = new XmlOptions();
			LookupOwner source = new LookupOwner
			{
				Scores = new Dictionary<string, int> { { "with space", 1 }, { "2nd", 2 } },
				Entries = new Dictionary<string, LookupEntry>(),
				After = "end"
			};

			LookupOwner result = XmlProcessor.Deserialize<LookupOwner>(XmlProcessor.Serialize(source, options), options);

			CollectionAssert.AreEquivalent(source.Scores, result.Scores);
			Assert.AreEqual("end", result.After);
		}

		[Test]
		public void EmptyKeyThrowsClearError()
		{
			XmlException exception = Assert.Throws<XmlException>(() => Serializer.Serialize<XElement>(new Dictionary<string, int> { { "", 1 } }, new SerializationContext(new XmlSerializationDefinition())));
			StringAssert.Contains("empty", exception.Message);
		}

		[Test]
		public void RoundTripCustomObjectValues()
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			Dictionary<string, LookupEntry> source = new Dictionary<string, LookupEntry>
			{
				{ "x", new LookupEntry { Id = 1, Label = "one" } },
				{ "y", new LookupEntry { Id = 2, Label = "two" } }
			};

			XElement serialized = Serializer.Serialize<XElement>(source, new SerializationContext(definition));
			Dictionary<string, LookupEntry> result = (Dictionary<string, LookupEntry>)Serializer.Deserialize(typeof(Dictionary<string, LookupEntry>), serialized, new SerializationContext(definition));

			Assert.AreEqual(2, result.Count);
			Assert.AreEqual(1, result["x"].Id);
			Assert.AreEqual("one", result["x"].Label);
			Assert.AreEqual(2, result["y"].Id);
			Assert.AreEqual("two", result["y"].Label);
		}

		[Test]
		public void EmptyDictionaryRoundTrip()
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();

			XElement serialized = Serializer.Serialize<XElement>(new Dictionary<string, int>(), new SerializationContext(definition));
			object result = Serializer.Deserialize(typeof(Dictionary<string, int>), serialized, new SerializationContext(definition));

			Assert.IsInstanceOf<Dictionary<string, int>>(result);
			Assert.IsEmpty((Dictionary<string, int>)result);
		}

		[Test]
		public void DictionaryMembersRoundTripThroughDocument([ValueSource(nameof(ParallelModes))] bool parallel)
		{
			XmlOptions options = new XmlOptions { SerializationDefinition = new XmlSerializationDefinition(parallel) };
			LookupOwner source = new LookupOwner
			{
				Scores = new Dictionary<string, int> { { "a", 1 }, { "b", 2 } },
				Entries = new Dictionary<string, LookupEntry> { { "x", new LookupEntry { Id = 7, Label = "seven" } } },
				After = "end"
			};

			string xml = XmlProcessor.Serialize(source, options);
			LookupOwner result = XmlProcessor.Deserialize<LookupOwner>(xml, options);

			CollectionAssert.AreEquivalent(source.Scores, result.Scores);
			Assert.AreEqual(1, result.Entries.Count);
			Assert.AreEqual(7, result.Entries["x"].Id);
			Assert.AreEqual("seven", result.Entries["x"].Label);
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
