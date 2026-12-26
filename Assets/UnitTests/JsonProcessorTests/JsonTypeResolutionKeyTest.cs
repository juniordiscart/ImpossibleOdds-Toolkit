using System;
using System.Collections;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Tests for changing the key under which type information is saved on the JSON serialization definition.
	/// </summary>
	public class JsonTypeResolutionKeyTest
	{
		private const string CustomKey = "$kind";

		[JsonType(typeof(TkCat), Value = "cat"),
		 JsonType(typeof(TkDog), Value = "dog", KeyOverride = "species")]
		[JsonObject]
		public class TkAnimal
		{
			[JsonField]
			public string Name;
		}

		[JsonObject]
		public class TkCat : TkAnimal
		{ }

		[JsonObject]
		public class TkDog : TkAnimal
		{ }

		[JsonObject]
		public class TkHolder
		{
			[JsonField]
			public TkAnimal Animal;
		}

		private static JsonOptions CreateOptions(string typeResolutionKey)
		{
			return new JsonOptions()
			{
				SerializationDefinition = new JsonSerializationDefinition()
				{
					TypeResolutionKey = typeResolutionKey
				}
			};
		}

		private static IDictionary SerializeAnimal(TkAnimal animal, JsonSerializationDefinition definition)
		{
			IDictionary serialized = (IDictionary)Serializer.Serialize(new TkHolder { Animal = animal }, new SerializationContext(definition));
			return (IDictionary)serialized["Animal"];
		}

		[Test]
		public void DefaultKeyIsJsiType()
		{
			Assert.AreEqual(JsonSerializationDefinition.JsonDefaultTypeKey, new JsonSerializationDefinition().TypeResolutionKey);
			Assert.AreEqual("jsi:type", JsonSerializationDefinition.JsonDefaultTypeKey);
		}

		[Test]
		public void CustomKeyIsWritten()
		{
			IDictionary animal = SerializeAnimal(new TkCat(), new JsonSerializationDefinition() { TypeResolutionKey = CustomKey });

			Assert.AreEqual("cat", animal[CustomKey]);
			Assert.IsFalse(animal.Contains(JsonSerializationDefinition.JsonDefaultTypeKey));
		}

		[Test]
		public void CustomKeyRoundTrips()
		{
			JsonOptions options = CreateOptions(CustomKey);
			string json = JsonProcessor.Serialize(new TkHolder { Animal = new TkCat { Name = "Tom" } }, options);

			StringAssert.Contains($"\"{CustomKey}\":\"cat\"", json);

			TkHolder result = JsonProcessor.Deserialize<TkHolder>(json, options);
			Assert.IsInstanceOf<TkCat>(result.Animal);
			Assert.AreEqual("Tom", result.Animal.Name);
		}

		[Test]
		public void DataWithAnotherKeyIsNotResolved()
		{
			string json = JsonProcessor.Serialize(new TkHolder { Animal = new TkCat() });

			TkHolder result = JsonProcessor.Deserialize<TkHolder>(json, CreateOptions(CustomKey));
			Assert.AreEqual(typeof(TkAnimal), result.Animal.GetType());
		}

		[Test]
		public void KeyOverrideTakesPrecedence()
		{
			IDictionary animal = SerializeAnimal(new TkDog(), new JsonSerializationDefinition() { TypeResolutionKey = CustomKey });

			Assert.AreEqual("dog", animal["species"]);
			Assert.IsFalse(animal.Contains(CustomKey));
		}

		[Test]
		public void ChangingTheKeyAppliesToLaterCalls()
		{
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			Assert.AreEqual("cat", SerializeAnimal(new TkCat(), definition)[JsonSerializationDefinition.JsonDefaultTypeKey]);

			definition.TypeResolutionKey = CustomKey;
			Assert.AreEqual("cat", SerializeAnimal(new TkCat(), definition)[CustomKey]);
		}

		[TestCase(null)]
		[TestCase("")]
		public void NullOrEmptyKeyIsRejected(string key)
		{
			JsonSerializationDefinition definition = new JsonSerializationDefinition();

			Assert.Throws(Is.InstanceOf<ArgumentException>(), () => definition.TypeResolutionKey = key);
			Assert.AreEqual(JsonSerializationDefinition.JsonDefaultTypeKey, definition.TypeResolutionKey);
		}
	}
}
