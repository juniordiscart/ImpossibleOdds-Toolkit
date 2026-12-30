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
	/// Tests the custom object sequence processor directly, with the features set up one by one.
	/// The context uses the JSON definition, so that the members are processed further.
	/// Parallel processing of members is covered by <see cref="JsonParallelProcessingTest"/>.
	/// </summary>
	public class CustomObjectSequenceProcessorTest
	{
		[JsonArray]
		public class Pair
		{
			[JsonIndex(0)]
			public string Label;

			[JsonIndex(1)]
			public int Amount;

			public int NotSerialized;
		}

		[JsonArray]
		public class Gapped
		{
			[JsonIndex(2)]
			public int Value;
		}

		[JsonArray]
		public class Empty
		{ }

		public class Unmarked
		{
			[JsonIndex(0)]
			public int Value;
		}

		// The type information is stored at index 0, so the members start at 1.
		[JsonArray,
		JsonTypeIndex(typeof(Circle), Value = "circle"),
		JsonTypeIndex(typeof(Square))]
		public class Shape
		{
			[JsonIndex(1)]
			public string Name;
		}

		public class Circle : Shape
		{
			[JsonIndex(2)]
			public float Radius;
		}

		public class Square : Shape
		{ }

		// The type information is stored at an index past the last member.
		[JsonArray,
		JsonTypeIndex(typeof(FarSub), Value = "far", IndexOverride = 3)]
		public class FarBase
		{
			[JsonIndex(0)]
			public int Value;
		}

		public class FarSub : FarBase
		{ }

		[JsonArray]
		public class WithCallbacks
		{
			[JsonIndex(0)]
			public int Value;

			public List<string> Calls;

			[OnJsonSerializing]
			private void OnSerializing(IList data)
			{
				Log($"serializing:{data.Count}");
			}

			[OnJsonSerialized]
			private void OnSerialized(IList data)
			{
				Log($"serialized:{data[0]}");
			}

			[OnJsonDeserializing]
			private void OnDeserializing()
			{
				Log($"deserializing:{Value}");
			}

			[OnJsonDeserialized]
			private void OnDeserialized(IList data, CustomObjectSequenceProcessor processor)
			{
				Log($"deserialized:{Value}:{data.Count}:{processor != null}");
			}

			private void Log(string call)
			{
				// Kept lazy, so that it also works for instances created without a constructor.
				Calls ??= new List<string>();
				Calls.Add(call);
			}
		}

		private static SerializationContext JsonContext => new SerializationContext(new JsonSerializationDefinition());

		private static CustomObjectSequenceProcessor CreateProcessor(ISequenceSerializationConfiguration configuration = null, bool requiresMarking = true)
		{
			return new CustomObjectSequenceProcessor(configuration ?? new JsonSequenceConfiguration(), requiresMarking)
			{
				ParallelProcessingFeature = new ParallelProcessingFeature(),
				TypeResolutionFeature = new SequenceTypeResolutionFeature<JsonTypeIndexAttribute>(0),
				CallbackFeature = new CallBackFeature<OnJsonSerializingAttribute, OnJsonSerializedAttribute, OnJsonDeserializingAttribute, OnJsonDeserializedAttribute>()
			};
		}

		private static ISequenceSerializationConfiguration FixedSizeConfiguration => new SequenceSerializationConfiguration<JsonArrayAttribute, JsonIndexAttribute>(capacity => new object[capacity]);

		private static IList Serialize(CustomObjectSequenceProcessor processor, object value)
		{
			return (IList)processor.SerializeValue(new JsonSerializationDefinition(), value);
		}

		private static T Deserialize<T>(CustomObjectSequenceProcessor processor, object data)
		{
			return (T)processor.DeserializeValue(new JsonSerializationDefinition(), typeof(T), data);
		}

		[Test]
		public void ConstructorRejectsNullConfiguration()
		{
			Assert.Throws<ArgumentNullException>(() => new CustomObjectSequenceProcessor(null));
		}

		[Test]
		public void ChecksRequireADefinitionAndATargetType()
		{
			CustomObjectSequenceProcessor processor = CreateProcessor();

			Assert.Throws<ArgumentNullException>(() => processor.CanSerialize(new Pair(), null));
			Assert.Throws<ArgumentNullException>(() => ((AbstractCustomObjectProcessor)processor).CanDeserialize(typeof(Pair), new List<object>(), null));
			Assert.Throws<ArgumentNullException>(() => ((AbstractCustomObjectProcessor)processor).CanDeserialize(null, new List<object>(), new JsonSerializationDefinition()));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize(new Pair(), new List<object>(), null));
		}

		[Test]
		public void OnlyMarkedObjectsAreAcceptedWhenMarkingIsRequired()
		{
			CustomObjectSequenceProcessor processor = CreateProcessor();
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			AbstractCustomObjectProcessor baseProcessor = processor;

			Assert.IsTrue(processor.CanSerialize(new Pair(), definition));
			Assert.IsTrue(processor.CanSerialize(null, definition));
			Assert.IsFalse(processor.CanSerialize(new Unmarked(), definition));

			Assert.IsTrue(baseProcessor.CanDeserialize(typeof(Pair), new List<object>(), definition));
			Assert.IsFalse(baseProcessor.CanDeserialize(typeof(Unmarked), new List<object>(), definition));
			Assert.IsFalse(baseProcessor.CanDeserialize(typeof(Pair), new Dictionary<string, object>(), definition), "The data must be a sequence.");
		}

		[Test]
		public void UnmarkedObjectsAreAcceptedWhenMarkingIsNotRequired()
		{
			CustomObjectSequenceProcessor processor = CreateProcessor(requiresMarking: false);
			Assert.IsFalse(processor.RequiresMarking);

			IList serialized = Serialize(processor, new Unmarked { Value = 4 });
			CollectionAssert.AreEqual(new object[] { 4 }, serialized);
			Assert.AreEqual(4, Deserialize<Unmarked>(processor, serialized).Value);
		}

		[Test]
		public void NullDataIsAcceptedForNullableTargets()
		{
			Assert.IsTrue(CreateProcessor().TryDeserialize(typeof(Pair), null, JsonContext, out object result));
			Assert.IsNull(result);
		}

		[Test]
		public void MembersAreWrittenAtTheirIndex()
		{
			IList serialized = Serialize(CreateProcessor(), new Pair { Label = "gold", Amount = 10, NotSerialized = 9 });

			CollectionAssert.AreEqual(new object[] { "gold", 10 }, serialized);
		}

		[Test]
		public void GapsBeforeAMemberAreFilledWithNull()
		{
			CustomObjectSequenceProcessor processor = CreateProcessor();

			IList serialized = Serialize(processor, new Gapped { Value = 3 });
			CollectionAssert.AreEqual(new object[] { null, null, 3 }, serialized);
			Assert.AreEqual(3, Deserialize<Gapped>(processor, serialized).Value);
		}

		[Test]
		public void MembersRoundTrip()
		{
			CustomObjectSequenceProcessor processor = CreateProcessor();

			Pair result = Deserialize<Pair>(processor, Serialize(processor, new Pair { Label = "gold", Amount = 10, NotSerialized = 9 }));

			Assert.AreEqual("gold", result.Label);
			Assert.AreEqual(10, result.Amount);
			Assert.AreEqual(0, result.NotSerialized);
		}

		[Test]
		public void MembersPastTheEndOfTheDataAreLeftUntouched()
		{
			Pair target = new Pair { Label = "old", Amount = 1 };

			Assert.IsTrue(CreateProcessor().TryDeserialize(target, new List<object> { "new" }, JsonContext));

			Assert.AreEqual("new", target.Label);
			Assert.AreEqual(1, target.Amount);
		}

		[Test]
		public void NullIntoValueTypeMemberThrows()
		{
			SerializationException exception = Assert.Throws<SerializationException>(() => Deserialize<Pair>(CreateProcessor(), new List<object> { "gold", null }));
			StringAssert.Contains(nameof(Pair.Amount), exception.Message, "The error names the member.");
		}

		[Test]
		public void EmptyObjectIsAnEmptySequence()
		{
			CollectionAssert.IsEmpty(Serialize(CreateProcessor(), new Empty()));
		}

		[Test]
		public void EmptyObjectIsAnEmptyFixedSizeSequence()
		{
			// The sequence is sized for the type resolution index, even when there's no type resolution.
			CustomObjectSequenceProcessor processor = CreateProcessor(FixedSizeConfiguration);
			processor.TypeResolutionFeature = null;

			CollectionAssert.IsEmpty(Serialize(processor, new Empty()));
		}

		[Test]
		public void FixedSizeSequenceHoldsTheMembers()
		{
			// E.g. the Photon WebRPC body definition, which creates arrays because Photon can't send lists.
			CustomObjectSequenceProcessor processor = CreateProcessor(FixedSizeConfiguration);

			IList serialized = Serialize(processor, new Pair { Label = "gold", Amount = 10 });
			Assert.IsInstanceOf<object[]>(serialized);
			CollectionAssert.AreEqual(new object[] { "gold", 10 }, serialized);

			Pair result = Deserialize<Pair>(processor, serialized);
			Assert.AreEqual("gold", result.Label);
			Assert.AreEqual(10, result.Amount);
		}

		[Test]
		public void FixedSizeSequenceHasRoomForTheTypeInformation()
		{
			CustomObjectSequenceProcessor processor = CreateProcessor(FixedSizeConfiguration);

			IList serialized = Serialize(processor, new Square { Name = "box" });
			Assert.IsInstanceOf<object[]>(serialized);
			CollectionAssert.AreEqual(new object[] { nameof(Square), "box" }, serialized);

			// Type information at an index past the last member.
			IList far = Serialize(processor, new FarSub { Value = 1 });
			Assert.IsInstanceOf<object[]>(far);
			CollectionAssert.AreEqual(new object[] { 1, null, null, "far" }, far);
			Assert.IsInstanceOf<FarSub>(Deserialize<FarBase>(processor, far));
		}

		[Test]
		public void TypeInformationIsWrittenAndResolved()
		{
			CustomObjectSequenceProcessor processor = CreateProcessor();

			IList serialized = Serialize(processor, new Circle { Name = "round", Radius = 2f });
			Assert.AreEqual("circle", serialized[0]);

			Shape result = Deserialize<Shape>(processor, serialized);
			Assert.IsInstanceOf<Circle>(result);
			Assert.AreEqual("round", result.Name);
			Assert.AreEqual(2f, ((Circle)result).Radius);
		}

		[Test]
		public void TypeNameIsUsedWithoutAValue()
		{
			CustomObjectSequenceProcessor processor = CreateProcessor();

			IList serialized = Serialize(processor, new Square());
			Assert.AreEqual(nameof(Square), serialized[0]);
			Assert.IsInstanceOf<Square>(Deserialize<Shape>(processor, serialized));
		}

		[Test]
		public void BaseTypeIsCreatedWithoutTypeInformation()
		{
			Shape result = Deserialize<Shape>(CreateProcessor(), new List<object> { null, "plain" });

			Assert.AreEqual(typeof(Shape), result.GetType());
			Assert.AreEqual("plain", result.Name);
		}

		[Test]
		public void TypeInformationAtAnIndexPastTheMembersRoundTrips()
		{
			CustomObjectSequenceProcessor processor = CreateProcessor();

			IList serialized = Serialize(processor, new FarSub { Value = 1 });
			CollectionAssert.AreEqual(new object[] { 1, null, null, "far" }, serialized);
			Assert.IsInstanceOf<FarSub>(Deserialize<FarBase>(processor, serialized));
		}

		[Test]
		public void CallbacksAreInvokedInOrderWithTheirParameters()
		{
			CustomObjectSequenceProcessor processor = CreateProcessor();
			WithCallbacks source = new WithCallbacks { Value = 5 };

			IList serialized = Serialize(processor, source);
			CollectionAssert.AreEqual(new[] { "serializing:0", "serialized:5" }, source.Calls);

			WithCallbacks result = Deserialize<WithCallbacks>(processor, serialized);
			CollectionAssert.AreEqual(new[] { "deserializing:0", "deserialized:5:1:True" }, result.Calls, "The data and the processor are both passed, whatever their order.");
		}
	}
}
