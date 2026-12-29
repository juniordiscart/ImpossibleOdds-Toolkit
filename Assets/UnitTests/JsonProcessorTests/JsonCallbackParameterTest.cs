using System.Collections;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Callback parameters receive the data or the processor based on their type.
	/// </summary>
	public class JsonCallbackParameterTest
	{
		[JsonObject]
		public class ObjectParameterLookup
		{
			[JsonField]
			public int Value;

			public object SerializedData;
			public object DeserializedData;

			[OnJsonSerialized]
			private void OnSerialized(object data)
			{
				SerializedData = data;
			}

			[OnJsonDeserialized]
			private void OnDeserialized(object data)
			{
				DeserializedData = data;
			}
		}

		[JsonArray]
		public class ObjectParameterSequence
		{
			[JsonIndex(0)]
			public int Value;

			public object DeserializedData;

			[OnJsonDeserialized]
			private void OnDeserialized(object data)
			{
				DeserializedData = data;
			}
		}

		[JsonObject]
		public class MixedParameters
		{
			[JsonField]
			public int Value;

			public object First;
			public object Second;
			public object Third;
			public string Unrelated = "set";

			[OnJsonDeserialized]
			private void OnDeserialized(IProcessor processor, object data, IDictionary lookup, string unrelated)
			{
				First = processor;
				Second = data;
				Third = lookup;
				Unrelated = unrelated;
			}
		}

		[Test]
		public void ObjectParameterReceivesTheLookupData()
		{
			ObjectParameterLookup value = new ObjectParameterLookup { Value = 3 };
			JsonProcessor.Serialize(value);
			ObjectParameterLookup result = JsonProcessor.Deserialize<ObjectParameterLookup>("{\"Value\":3}");

			Assert.IsInstanceOf<IDictionary>(value.SerializedData);
			Assert.AreEqual(3, ((IDictionary)value.SerializedData)["Value"]);
			Assert.IsInstanceOf<IDictionary>(result.DeserializedData);
			Assert.AreEqual(3, ((IDictionary)result.DeserializedData)["Value"]);
		}

		[Test]
		public void ObjectParameterReceivesTheSequenceData()
		{
			ObjectParameterSequence result = JsonProcessor.Deserialize<ObjectParameterSequence>("[4]");

			Assert.IsInstanceOf<IList>(result.DeserializedData);
			Assert.AreEqual(4, ((IList)result.DeserializedData)[0]);
		}

		[Test]
		public void EachParameterReceivesWhatItsTypeAsksFor()
		{
			MixedParameters result = JsonProcessor.Deserialize<MixedParameters>("{\"Value\":5}");

			Assert.IsInstanceOf<CustomObjectLookupProcessor>(result.First);
			Assert.IsInstanceOf<IDictionary>(result.Second);
			Assert.AreSame(result.Second, result.Third);
			Assert.IsNull(result.Unrelated, "A parameter that can hold neither receives its default value.");
		}
	}
}
