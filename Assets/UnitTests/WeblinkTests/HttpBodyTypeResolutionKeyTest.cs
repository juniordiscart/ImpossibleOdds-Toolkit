using System.Collections;
using ImpossibleOdds.Http;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;

namespace Tests.Weblink
{
	/// <summary>
	/// Tests for changing the key under which type information is saved on the HTTP body serialization definition.
	/// </summary>
	public class HttpBodyTypeResolutionKeyTest
	{
		private const string CustomKey = "$kind";

		[HttpType(typeof(TkCat), Value = "cat")]
		[HttpBodyObject]
		public class TkAnimal
		{
			[HttpBodyField]
			public string Name;
		}

		[HttpBodyObject]
		public class TkCat : TkAnimal
		{ }

		[Test]
		public void DefaultKeyIsJsiType()
		{
			Assert.AreEqual(JsonSerializationDefinition.JsonDefaultTypeKey, new HttpBodySerializationDefinition().TypeResolutionKey);
		}

		[Test]
		public void CustomKeyRoundTrips()
		{
			SerializationContext context = new SerializationContext(new HttpBodySerializationDefinition() { TypeResolutionKey = CustomKey });

			IDictionary serialized = (IDictionary)Serializer.Serialize(new TkCat { Name = "Tom" }, context);
			Assert.AreEqual("cat", serialized[CustomKey]);
			Assert.IsFalse(serialized.Contains(JsonSerializationDefinition.JsonDefaultTypeKey));

			TkAnimal result = Serializer.Deserialize<TkAnimal>(serialized, context);
			Assert.IsInstanceOf<TkCat>(result);
			Assert.AreEqual("Tom", result.Name);
		}
	}
}
