using System.Collections.Generic;
using ImpossibleOdds.Json;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Deserializing onto an existing object only reads the members that object defines, and skips the rest of the data.
	/// The skipped data must still be parsed correctly, or the members after it are misread.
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

		[Test]
		public void ReadsKnownMembers()
		{
			AssertTarget(Read("{\"Id\":5,\"Name\":\"ok\",\"custom key\":[1,2]}"));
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
		public void FilteredReadMatchesFullRead()
		{
			string json = "{\"a\":\"x\\\"}\",\"Id\":5,\"b\":[\"\\\\\",{}],\"Name\":\"ok\",\"custom key\":[1,2]}";
			Target full = JsonProcessor.Deserialize<Target>(json);
			AssertTarget(full);
			AssertTarget(Read(json));
		}

		[Test]
		public void SkipsExtraSequenceElements()
		{
			SequenceTarget target = new SequenceTarget();
			JsonProcessor.Deserialize(target, "[7,\"x\",\"skipped \\\" ]\",[1,[2]],{\"a\":1}]");
			Assert.AreEqual(7, target.First);
			Assert.AreEqual("x", target.Second);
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
	}
}
