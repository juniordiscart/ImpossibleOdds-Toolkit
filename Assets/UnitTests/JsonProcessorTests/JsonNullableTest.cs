using System.Collections.Generic;
using ImpossibleOdds.Json;
using NUnit.Framework;

namespace Tests
{
	public class JsonNullableTest
	{
		[JsonObject]
		public class NullableOwner
		{
			[JsonField]
			public int? WithValue;

			[JsonField]
			public int? WithoutValue;

			[JsonField]
			public List<float?> Values;
		}

		[Test]
		public void NullableMembersRoundTrip()
		{
			NullableOwner source = new NullableOwner
			{
				WithValue = 5,
				WithoutValue = null,
				Values = new List<float?> { 1.5f, null, -2f }
			};

			NullableOwner result = JsonProcessor.Deserialize<NullableOwner>(JsonProcessor.Serialize(source));

			Assert.AreEqual(5, result.WithValue);
			Assert.IsNull(result.WithoutValue);
			CollectionAssert.AreEqual(new float?[] { 1.5f, null, -2f }, result.Values);
		}
	}
}
