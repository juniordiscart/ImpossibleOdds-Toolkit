using System;
using System.Collections;
using System.Collections.Generic;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Tests the custom object lookup processor directly, with the features set up one by one.
	/// The context uses the JSON definition, so that the members are processed further.
	/// Parallel processing of members is covered by <see cref="JsonParallelProcessingTest"/>.
	/// </summary>
	public class CustomObjectLookupProcessorTest
	{
		[JsonObject]
		public class Person
		{
			[JsonField]
			public string Name;

			[JsonField("years")]
			public int Age;

			public int NotSerialized;
		}

		public class Unmarked
		{
			[JsonField]
			public int Value;
		}

		[JsonObject]
		public class Strict
		{
			[JsonField, JsonRequired]
			public string Present;

			[JsonField, JsonRequired(NullCheck = true)]
			public string NotNull;
		}

		[JsonObject,
		JsonType(typeof(Cat), Value = "cat"),
		JsonType(typeof(Dog))]
		public class Animal
		{
			[JsonField]
			public string Name;
		}

		public class Cat : Animal
		{
			[JsonField]
			public bool Purrs;
		}

		public class Dog : Animal
		{ }

		[JsonObject]
		public class WithCallbacks
		{
			[JsonField]
			public int Value;

			public List<string> Calls;

			[OnJsonSerializing]
			private void OnSerializing(IDictionary data)
			{
				Log($"serializing:{data.Count}");
			}

			[OnJsonSerialized]
			private void OnSerialized(IDictionary data)
			{
				Log($"serialized:{data.Count}");
			}

			[OnJsonDeserializing]
			private void OnDeserializing(CustomObjectLookupProcessor processor)
			{
				// The value isn't set yet.
				Log($"deserializing:{Value}:{processor != null}");
			}

			[OnJsonDeserialized]
			private void OnDeserialized()
			{
				Log($"deserialized:{Value}");
			}

			private void Log(string call)
			{
				// Kept lazy, so that it also works for instances created without a constructor.
				Calls ??= new List<string>();
				Calls.Add(call);
			}
		}

		private static SerializationContext JsonContext => new SerializationContext(new JsonSerializationDefinition());

		private static CustomObjectLookupProcessor CreateProcessor(bool requiresMarking = true)
		{
			return new CustomObjectLookupProcessor(new JsonLookupConfiguration(), requiresMarking)
			{
				ParallelProcessingFeature = new ParallelProcessingFeature(),
				RequiredValueFeature = new RequiredValueFeature<JsonRequiredAttribute>(),
				TypeResolutionFeature = new LookupTypeResolutionFeature<JsonTypeAttribute>("type"),
				CallbackFeature = new CallBackFeature<OnJsonSerializingAttribute, OnJsonSerializedAttribute, OnJsonDeserializingAttribute, OnJsonDeserializedAttribute>()
			};
		}

		private static Dictionary<string, object> Serialize(CustomObjectLookupProcessor processor, object value)
		{
			return (Dictionary<string, object>)processor.SerializeValue(new JsonSerializationDefinition(), value);
		}

		private static T Deserialize<T>(CustomObjectLookupProcessor processor, object data)
		{
			return (T)processor.DeserializeValue(new JsonSerializationDefinition(), typeof(T), data);
		}

		[Test]
		public void ConstructorRejectsNullConfiguration()
		{
			Assert.Throws<ArgumentNullException>(() => new CustomObjectLookupProcessor(null));
		}

		[Test]
		public void ChecksRequireADefinitionAndATargetType()
		{
			CustomObjectLookupProcessor processor = CreateProcessor();
			JsonSerializationDefinition definition = new JsonSerializationDefinition();

			Assert.Throws<ArgumentNullException>(() => processor.CanSerialize(new Person(), null));
			Assert.Throws<ArgumentNullException>(() => ((AbstractCustomObjectProcessor)processor).CanDeserialize(typeof(Person), new Dictionary<string, object>(), null));
			Assert.Throws<ArgumentNullException>(() => ((AbstractCustomObjectProcessor)processor).CanDeserialize(null, new Dictionary<string, object>(), definition));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize(new Person(), new Dictionary<string, object>(), null));
		}

		[Test]
		public void OnlyMarkedObjectsAreAcceptedWhenMarkingIsRequired()
		{
			CustomObjectLookupProcessor processor = CreateProcessor();
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			AbstractCustomObjectProcessor baseProcessor = processor;

			Assert.IsTrue(processor.CanSerialize(new Person(), definition));
			Assert.IsTrue(processor.CanSerialize(null, definition));
			Assert.IsFalse(processor.CanSerialize(new Unmarked(), definition));

			Assert.IsTrue(baseProcessor.CanDeserialize(typeof(Person), new Dictionary<string, object>(), definition));
			Assert.IsFalse(baseProcessor.CanDeserialize(typeof(Unmarked), new Dictionary<string, object>(), definition));
			Assert.IsFalse(baseProcessor.CanDeserialize(typeof(Person), new List<object>(), definition), "The data must be a lookup.");
			Assert.IsFalse(baseProcessor.CanDeserialize(typeof(Person), "text", definition));
		}

		[Test]
		public void UnmarkedObjectsAreAcceptedWhenMarkingIsNotRequired()
		{
			CustomObjectLookupProcessor processor = CreateProcessor(false);
			Assert.IsFalse(processor.RequiresMarking);

			Dictionary<string, object> serialized = Serialize(processor, new Unmarked { Value = 4 });
			Assert.AreEqual(4, serialized["Value"]);
			Assert.AreEqual(4, Deserialize<Unmarked>(processor, serialized).Value);
		}

		[Test]
		public void NullDataIsAcceptedOnlyForNullableTargets()
		{
			CustomObjectLookupProcessor processor = CreateProcessor();
			JsonSerializationDefinition definition = new JsonSerializationDefinition();

			Assert.IsTrue(((AbstractCustomObjectProcessor)processor).CanDeserialize(typeof(Person), null, definition));
			Assert.IsTrue(processor.TryDeserialize(typeof(Person), null, JsonContext, out object result));
			Assert.IsNull(result);
		}

		[Test]
		public void MembersAreWrittenUnderTheirKey()
		{
			Dictionary<string, object> serialized = Serialize(CreateProcessor(), new Person { Name = "Ada", Age = 36, NotSerialized = 9 });

			Assert.AreEqual(2, serialized.Count, "Only the marked members are written, and no type information for a type without markers.");
			Assert.AreEqual("Ada", serialized["Name"]);
			Assert.AreEqual(36, serialized["years"], "The key override is used.");
		}

		[Test]
		public void MembersRoundTrip()
		{
			CustomObjectLookupProcessor processor = CreateProcessor();

			Person result = Deserialize<Person>(processor, Serialize(processor, new Person { Name = "Ada", Age = 36, NotSerialized = 9 }));

			Assert.AreEqual("Ada", result.Name);
			Assert.AreEqual(36, result.Age);
			Assert.AreEqual(0, result.NotSerialized);
		}

		[Test]
		public void MissingMembersAreLeftUntouched()
		{
			Person target = new Person { Name = "old", Age = 1 };

			Assert.IsTrue(CreateProcessor().TryDeserialize(target, new Dictionary<string, object> { { "years", 2L } }, JsonContext));

			Assert.AreEqual("old", target.Name);
			Assert.AreEqual(2, target.Age);
		}

		[Test]
		public void UnknownKeysAreIgnored()
		{
			Person result = Deserialize<Person>(CreateProcessor(), new Dictionary<string, object> { { "Name", "Ada" }, { "unknown", 1L } });

			Assert.AreEqual("Ada", result.Name);
		}

		[Test]
		public void NullIntoValueTypeMemberThrows()
		{
			SerializationException exception = Assert.Throws<SerializationException>(() => Deserialize<Person>(CreateProcessor(), new Dictionary<string, object> { { "years", null } }));
			StringAssert.Contains(nameof(Person.Age), exception.Message, "The error names the member.");
		}

		[Test]
		public void MissingRequiredMemberThrows()
		{
			SerializationException exception = Assert.Throws<SerializationException>(() => Deserialize<Strict>(CreateProcessor(), new Dictionary<string, object> { { "NotNull", "x" } }));
			StringAssert.Contains(nameof(Strict.Present), exception.Message);
		}

		[Test]
		public void RequiredMemberWithoutNullCheckMayBeNull()
		{
			Strict result = Deserialize<Strict>(CreateProcessor(), new Dictionary<string, object> { { "Present", null }, { "NotNull", "x" } });

			Assert.IsNull(result.Present);
			Assert.AreEqual("x", result.NotNull);
		}

		[Test]
		public void NullForRequiredMemberWithNullCheckThrows()
		{
			Assert.Throws<SerializationException>(() => Deserialize<Strict>(CreateProcessor(), new Dictionary<string, object> { { "Present", "x" }, { "NotNull", null } }));
		}

		[Test]
		public void NullRequiredMemberIsWrittenOrThrows()
		{
			CustomObjectLookupProcessor processor = CreateProcessor();

			Dictionary<string, object> serialized = Serialize(processor, new Strict { Present = null, NotNull = "x" });
			Assert.IsTrue(serialized.ContainsKey("Present"), "A required member is always written.");
			Assert.IsNull(serialized["Present"]);

			Assert.Throws<SerializationException>(() => Serialize(processor, new Strict { Present = "x", NotNull = null }), "A required member with a null check can't be written as null.");
		}

		[Test]
		public void TypeInformationIsWrittenAndResolved()
		{
			CustomObjectLookupProcessor processor = CreateProcessor();

			Dictionary<string, object> serialized = Serialize(processor, new Cat { Name = "Tom", Purrs = true });
			Assert.AreEqual("cat", serialized["type"]);

			Animal result = Deserialize<Animal>(processor, serialized);
			Assert.IsInstanceOf<Cat>(result);
			Assert.AreEqual("Tom", result.Name);
			Assert.IsTrue(((Cat)result).Purrs);
		}

		[Test]
		public void TypeNameIsUsedWithoutAValue()
		{
			CustomObjectLookupProcessor processor = CreateProcessor();

			Dictionary<string, object> serialized = Serialize(processor, new Dog());
			Assert.AreEqual(nameof(Dog), serialized["type"]);
			Assert.IsInstanceOf<Dog>(Deserialize<Animal>(processor, serialized));
		}

		[Test]
		public void BaseTypeIsCreatedWithoutTypeInformation()
		{
			Animal result = Deserialize<Animal>(CreateProcessor(), new Dictionary<string, object> { { "Name", "Generic" } });

			Assert.AreEqual(typeof(Animal), result.GetType());
		}

		[Test]
		public void TypeInformationIsIgnoredWithoutTheFeature()
		{
			CustomObjectLookupProcessor processor = CreateProcessor();
			processor.TypeResolutionFeature = null;
			Assert.IsFalse(processor.SupportsTypeResolution);

			Dictionary<string, object> serialized = Serialize(processor, new Cat { Name = "Tom" });
			Assert.IsFalse(serialized.ContainsKey("type"));
			Assert.AreEqual(typeof(Animal), Deserialize<Animal>(processor, new Dictionary<string, object> { { "type", "cat" } }).GetType());
		}

		[Test]
		public void CallbacksAreInvokedInOrderWithTheirParameters()
		{
			CustomObjectLookupProcessor processor = CreateProcessor();
			WithCallbacks source = new WithCallbacks { Value = 5 };

			Dictionary<string, object> serialized = Serialize(processor, source);
			CollectionAssert.AreEqual(new[] { "serializing:0", "serialized:1" }, source.Calls, "The data is passed before and after the members are written.");

			WithCallbacks result = Deserialize<WithCallbacks>(processor, serialized);
			CollectionAssert.AreEqual(new[] { "deserializing:0:True", "deserialized:5" }, result.Calls, "The processor is passed for a parameter of its type.");
		}

		[Test]
		public void CallbacksAreSkippedWithoutTheFeature()
		{
			CustomObjectLookupProcessor processor = CreateProcessor();
			processor.CallbackFeature = null;
			Assert.IsFalse(processor.SupportsSerializationCallbacks);
			WithCallbacks source = new WithCallbacks { Value = 5 };

			Serialize(processor, source);

			Assert.IsNull(source.Calls);
		}
	}
}
