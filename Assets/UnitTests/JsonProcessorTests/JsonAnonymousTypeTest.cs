using System.Collections.Generic;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Instances of anonymous types are written as JSON objects, which read back like any other JSON object.
	/// How the properties are found is tested in AnonymousTypeObjectProcessorTest.
	/// </summary>
	public class JsonAnonymousTypeTest
	{
		[Test]
		public void AnonymousObjectIsSerializedAsObject()
		{
			string json = JsonProcessor.Serialize(new { id = 5, name = "Foo", tags = new[] { "a", "b" }, nested = new { flag = true }, missing = (string)null });
			Assert.AreEqual("{\"id\":5,\"name\":\"Foo\",\"tags\":[\"a\",\"b\"],\"nested\":{\"flag\":true},\"missing\":null}", json);
		}

		[Test]
		public void AnonymousObjectCanBeReadBackAsDictionary()
		{
			string json = JsonProcessor.Serialize(new { id = 5, name = "Foo" });
			Dictionary<string, object> result = JsonProcessor.Deserialize<Dictionary<string, object>>(json);

			CollectionAssert.AreEquivalent(new Dictionary<string, object> { { "id", 5 }, { "name", "Foo" } }, result);
		}

		[JsonObject]
		public class Product
		{
			[JsonField("id")]
			public int Id;

			[JsonField("name")]
			public string Name;

			[JsonField("nested")]
			public Flags Nested;
		}

		[JsonObject]
		public class Flags
		{
			[JsonField("flag")]
			public bool Flag;
		}

		[Test]
		public void AnonymousObjectCanBeReadBackAsMatchingType()
		{
			string json = JsonProcessor.Serialize(new { id = 5, name = "Foo", nested = new { flag = true } });
			Product result = JsonProcessor.Deserialize<Product>(json);

			Assert.AreEqual(5, result.Id);
			Assert.AreEqual("Foo", result.Name);
			Assert.IsTrue(result.Nested.Flag);
		}

		[Test]
		public void AnonymousTypeIsNotADeserializationTarget()
		{
			var template = new { id = 0 };
			Assert.That(() => JsonProcessor.Deserialize(template.GetType(), "{\"id\":5}"), Throws.TypeOf<SerializationException>());
		}
	}
}
