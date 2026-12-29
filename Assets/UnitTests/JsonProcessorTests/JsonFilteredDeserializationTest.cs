using System;
using System.Collections.Generic;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Deserializing onto an existing object only reads the members that object defines, and skips the rest of the data.
	/// The skipped data must still be parsed correctly and strictly, or the members after it are misread.
	/// That skipped data is really not read is guarded by <see cref="JsonAllocationTest.SkippedMembersAreNotRead"/>.
	/// </summary>
	public class JsonFilteredDeserializationTest
	{
		[JsonObject]
		public class Target
		{
			[JsonField]
			public int Id;

			[JsonField]
			public string Name;

			[JsonField("custom key")]
			public List<int> Values;
		}

		[JsonArray]
		public class SequenceTarget
		{
			[JsonIndex(0)]
			public int First;

			[JsonIndex(1)]
			public string Second;
		}

		private static Target Read(string json)
		{
			Target target = new Target();
			JsonProcessor.Deserialize(target, json);
			return target;
		}

		private static void AssertTarget(Target target)
		{
			Assert.AreEqual(5, target.Id);
			Assert.AreEqual("ok", target.Name);
			CollectionAssert.AreEqual(new[] { 1, 2 }, target.Values);
		}

		[TestCase("\"plain\"", TestName = "SkipsUnknownMember(string)")]
		[TestCase("\"a\\\"b\"", TestName = "SkipsUnknownMember(string with escaped quote)")]
		[TestCase("\"a\\\", \\\"Id\\\": 99, \\\"x\"", TestName = "SkipsUnknownMember(string that looks like members)")]
		[TestCase("\"\\\\\"", TestName = "SkipsUnknownMember(string with escaped backslash)")]
		[TestCase("\"}],{[:\"", TestName = "SkipsUnknownMember(string with structural characters)")]
		[TestCase("-1.5e3", TestName = "SkipsUnknownMember(number)")]
		[TestCase("true", TestName = "SkipsUnknownMember(true)")]
		[TestCase("null", TestName = "SkipsUnknownMember(null)")]
		[TestCase("{\"Id\":99,\"Name\":\"wrong\",\"x\":{\"y\":[1,\"]\"]}}", TestName = "SkipsUnknownMember(nested object)")]
		[TestCase("[{\"Id\":99},\"]\",[[]]]", TestName = "SkipsUnknownMember(nested array)")]
		public void SkipsUnknownMembers(string unknownValue)
		{
			AssertTarget(Read("{\"Unknown\":" + unknownValue + ",\"Id\":5,\"Other\":" + unknownValue + ",\"Name\":\"ok\",\"custom key\":[1,2],\"Last\":" + unknownValue + "}"));
		}

		[Test]
		public void SkipsExtraSequenceElements()
		{
			SequenceTarget target = new SequenceTarget();
			JsonProcessor.Deserialize(target, "[7,\"x\",\"skipped \\\" ]\",[1,[2]],{\"a\":1}]");
			Assert.AreEqual(7, target.First);
			Assert.AreEqual("x", target.Second);
		}

		/// <summary>
		/// Skipped data isn't kept, but it's read just as strictly as the rest of the data: invalid JSON is never accepted.
		/// </summary>
		[TestCase("[1,]", TestName = "RejectsMalformedSkippedData(trailing comma in array)")]
		[TestCase("{\"a\":1,}", TestName = "RejectsMalformedSkippedData(trailing comma in object)")]
		[TestCase("{\"a\" 1}", TestName = "RejectsMalformedSkippedData(missing colon)")]
		[TestCase("{a:1}", TestName = "RejectsMalformedSkippedData(key without quotes)")]
		[TestCase("[1 2]", TestName = "RejectsMalformedSkippedData(missing comma)")]
		[TestCase("\"a\u0001b\"", TestName = "RejectsMalformedSkippedData(raw control character in string)")]
		[TestCase("\"\\x41\"", TestName = "RejectsMalformedSkippedData(invalid escape)")]
		[TestCase("\"\\u00G0\"", TestName = "RejectsMalformedSkippedData(invalid unicode escape)")]
		[TestCase("01", TestName = "RejectsMalformedSkippedData(leading zero)")]
		[TestCase("1.", TestName = "RejectsMalformedSkippedData(no fraction digits)")]
		[TestCase("-", TestName = "RejectsMalformedSkippedData(lone minus)")]
		[TestCase("nul", TestName = "RejectsMalformedSkippedData(truncated literal)")]
		[TestCase("NaN", TestName = "RejectsMalformedSkippedData(NaN)")]
		[TestCase("'a'", TestName = "RejectsMalformedSkippedData(single-quoted string)")]
		public void RejectsMalformedSkippedData(string unknownValue)
		{
			Assert.Throws<JsonException>(() => Read("{\"Unknown\":" + unknownValue + ",\"Id\":5}"));

			SequenceTarget target = new SequenceTarget();
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(target, "[7,\"x\"," + unknownValue + "]"));
		}

		[Test]
		public void SkippedDataIsLimitedByTheMaximumDepth()
		{
			// The object itself is the first level.
			JsonOptions options = new JsonOptions { MaxDepth = 3 };
			Target target = new Target();
			JsonProcessor.Deserialize(target, "{\"Unknown\":[[]],\"Id\":5}", options);
			Assert.AreEqual(5, target.Id);

			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(new Target(), "{\"Unknown\":[[[]]],\"Id\":5}", options));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(new SequenceTarget(), "[7,\"x\",[[[]]]]", options));
		}

		[Test]
		public void DeserializesOntoADictionary()
		{
			Dictionary<string, int> target = new Dictionary<string, int>();
			JsonProcessor.Deserialize(target, "{\"a\":1,\"b\":2}");
			CollectionAssert.AreEquivalent(new Dictionary<string, int> { { "a", 1 }, { "b", 2 } }, target);
		}

		[Test]
		public void DeserializesOntoAList()
		{
			List<int> target = new List<int>();
			JsonProcessor.Deserialize(target, "[1,2,3]");
			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, target);
		}

		[TestCase("{\"Unknown\":[1,{\"a\":2}],\"Id\":5,\"Name\":\"ok\",\"custom key\":[1,2],\"Last\":true}")]
		[TestCase("{\"Id\":5,\"Name\":\"ok\",\"custom key\":[1,2]}")]
		public void DefinitionWithoutConfigurationsReadsAllData(string json)
		{
			// Without configurations, the members the object consumes are unknown, so everything is read and the target is still filled.
			Target target = new Target();
			JsonProcessor.Deserialize(target, json, new JsonOptions { SerializationDefinition = new DefinitionWithoutConfigurations() });
			AssertTarget(target);
		}

		[Test]
		public void DefinitionWithoutConfigurationsReadsAllSequenceData()
		{
			SequenceTarget target = new SequenceTarget();
			JsonProcessor.Deserialize(target, "[7,\"x\",{\"a\":1}]", new JsonOptions { SerializationDefinition = new DefinitionWithoutConfigurations() });
			Assert.AreEqual(7, target.First);
			Assert.AreEqual("x", target.Second);
		}

		/// <summary>
		/// Processes data the same as the JSON definition, but doesn't provide its lookup and sequence configurations.
		/// </summary>
		private class DefinitionWithoutConfigurations : ISerializationDefinition
		{
			private readonly JsonSerializationDefinition inner = new JsonSerializationDefinition();

			public IReadOnlyList<ISerializationProcessor> SerializationProcessors => inner.SerializationProcessors;
			public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors => inner.DeserializationProcessors;
			public HashSet<Type> SupportedTypes => inner.SupportedTypes;
		}
	}
}
